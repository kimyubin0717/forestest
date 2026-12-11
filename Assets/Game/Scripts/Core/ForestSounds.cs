using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One place that plays every game sound at the player's volume settings.
/// Play = one-shot; Loop = call every frame while the sound should continue (it fades out when calls stop).
/// Ambience (birds/insects/wind/cave) follows the 배경 음악 slider, everything else the 효과음 slider.
/// </summary>
public static class ForestSounds
{
    private static ForestSoundLibrary library;
    private static bool loaded;
    private static readonly Dictionary<ForestSoundId, ForestSoundLibrary.Entry> entries = new Dictionary<ForestSoundId, ForestSoundLibrary.Entry>();
    private static readonly Dictionary<ForestSoundId, AudioClip> ready = new Dictionary<ForestSoundId, AudioClip>();
    private static readonly Dictionary<ForestSoundId, float> lastPlayed = new Dictionary<ForestSoundId, float>();
    private static ForestSoundRunner runner;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { library = null; loaded = false; entries.Clear(); ready.Clear(); lastPlayed.Clear(); runner = null; }

    private static bool Load()
    {
        if (!loaded)
        {
            loaded = true; library = Resources.Load<ForestSoundLibrary>(ForestSoundLibrary.ResourcePath);
            if (library != null) foreach (var e in library.entries) if (e != null && e.clip != null) entries[e.id] = e;
        }
        return library != null;
    }
    public static bool Has(ForestSoundId id) => Application.isPlaying && Load() && entries.ContainsKey(id);
    internal static bool IsAmbience(ForestSoundId id) => entries.TryGetValue(id, out var e) && e.ambience;
    internal static float MusicGain(ForestSoundId id) => entries.TryGetValue(id, out var e) && e.music ? e.gain : 1f;

    /// <summary>The library clip with its loudness gain and leading-silence trim baked in (made once).</summary>
    internal static AudioClip Clip(ForestSoundId id)
    {
        if (!Has(id)) return null;
        if (ready.TryGetValue(id, out var done)) return done;
        var e = entries[id]; var src = e.clip; AudioClip result = src;
        if (e.music) return ready[id] = src;   // streamed; its gain is applied as volume (MusicGain)
        var data = new float[src.samples * src.channels];
        if (src.GetData(data, 0))
        {
            ForestSoundLibrary.Entry.Soften(data, src.channels, src.frequency, e.toneCutoff, e.loop);
            int skip = Mathf.Clamp(Mathf.RoundToInt(e.trim * src.frequency), 0, src.samples - 1);
            int frames = src.samples - skip; var output = new float[frames * src.channels];
            const float c = ForestSoundLibrary.Entry.Ceiling;
            for (int i = 0; i < output.Length; i++)
            {
                float v = data[i + skip * src.channels] * e.gain;
                output[i] = e.limit ? c * (float)System.Math.Tanh(v / c) : Mathf.Clamp(v, -1f, 1f);   // tanh is linear for quiet samples
            }
            result = AudioClip.Create(src.name + " (level)", frames, src.channels, src.frequency, false);
            result.SetData(output, 0);
        }
        return ready[id] = result;
    }
    /// <summary>Bakes every clip now (under the loading cover): baking on first play hitched 40 ms at the mine entrance (cave loop).</summary>
    public static void Warm()
    {
        if (!Application.isPlaying || !Load()) return;
        foreach (var id in new List<ForestSoundId>(entries.Keys)) Clip(id);
    }
    // The runner normally appears with the first sound; music must start on the title screen before any sound plays.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartMusic() { if (Has(ForestSoundId.BackgroundMusic)) Runner(); }
    private static ForestSoundRunner Runner()
    {
        if (runner == null) runner = Object.FindFirstObjectByType<ForestSoundRunner>();   // an editor script reload keeps the old runner alive
        if (runner == null)
        {
            var go = new GameObject("Forest Sounds"); Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<ForestSoundRunner>();
        }
        return runner;
    }

    /// <summary>One-shot. at = world position (null = at the listener, for the player's own sounds and UI).</summary>
    public static bool Play(ForestSoundId id, Vector3? at = null, float volume = 1f, float pitchJitter = .04f)
    {
        if (!Has(id)) return false;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(id, out float last) && now - last < .04f) return true;   // same sound twice in a frame stacks into one loud hit
        lastPlayed[id] = now;
        var entry = entries[id];
        float variation = Mathf.Clamp(pitchJitter, 0f, .025f);
        float pitch = (entry.pitch > 0f ? entry.pitch : 1f) * Random.Range(1f - variation, 1f + variation);
        Runner().OneShot(Clip(id), at, volume, pitch, entry.ambience);
        return true;
    }
    /// <summary>Keep a looping sound alive this frame. Each owner gets its own voice per sound.</summary>
    public static void Loop(object owner, ForestSoundId id, Vector3? at = null, float volume = 1f, float pitch = 1f)
    {
        if (owner == null || !Has(id)) return;
        float basePitch = entries[id].pitch;
        Runner().KeepLoop(owner, id, at, volume, (basePitch > 0f ? basePitch : 1f) * Mathf.Min(pitch, 1.025f));
    }
}

internal sealed class ForestSoundRunner : MonoBehaviour
{
    private sealed class Voice { public AudioSource source; public int frame; public float target, level, pitch = 1f; public float duck=1f; public bool ambience; }
    private readonly List<AudioSource> pool = new List<AudioSource>();
    private readonly Dictionary<(object, ForestSoundId), Voice> loops = new Dictionary<(object, ForestSoundId), Voice>();
    private readonly List<(object, ForestSoundId)> finished = new List<(object, ForestSoundId)>();
    private ForestGameSession game; private float nextFind, nextPlace; private bool underground;

    private AudioSource NewSource(string name)
    {
        var go = new GameObject(name); go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; s.minDistance = 1.5f; s.maxDistance = 20f; s.rolloffMode = AudioRolloffMode.Linear;
        s.dopplerLevel = 0f;
        return s;
    }
    public void OneShot(AudioClip clip, Vector3? at, float volume, float pitch, bool ambience)
    {
        AudioSource source = null;
        foreach (var s in pool) if (!s.isPlaying) { source = s; break; }
        if (source == null) { if (pool.Count >= 16) source = pool[0]; else { source = NewSource("One-shot"); pool.Add(source); } }
        source.Stop();
        Place(source, at);
        source.clip = clip; source.loop = false; source.pitch = pitch;
        source.volume = Mathf.Clamp01(volume) * (ambience ? ForestAudioSettings.Music : ForestAudioSettings.Effects);
        if (source.volume > 0) source.Play();
    }
    public void KeepLoop(object owner, ForestSoundId id, Vector3? at, float volume, float pitch)
    {
        if (!loops.TryGetValue((owner, id), out var v))
        {
            v = new Voice { source = NewSource("Loop " + id), ambience = ForestSounds.IsAmbience(id) };
            v.source.clip = ForestSounds.Clip(id); v.source.loop = true; v.source.volume = 0;
            v.source.pitch = pitch;
            if (ForestSounds.MusicGain(id) == 1f) v.source.time = Random.Range(0f, v.source.clip.length * .9f);   // two voices of one loop never start in phase; music starts at its beginning
            v.source.Play(); loops[(owner, id)] = v;
        }
        v.frame = Time.frameCount; v.target = Mathf.Clamp01(volume * ForestSounds.MusicGain(id));
        v.pitch = pitch; Place(v.source, at);
    }
    private static void Place(AudioSource source, Vector3? at)
    {
        source.spatialBlend = at.HasValue ? .8f : 0f;
        if (at.HasValue) source.transform.position = at.Value;
    }
    private void Update()
    {
        Ambience();
        float dt = Time.unscaledDeltaTime; finished.Clear();
        foreach (var pair in loops)
        {
            var v = pair.Value; bool alive = v.frame >= Time.frameCount - 1 && !(pair.Key.Item1 is Object o && o == null);
            float goal = alive ? v.target : 0f;
            float fadeRate = pair.Key.Item2 == ForestSoundId.BackgroundMusic
                ? v.target / 1.2f : 1f / (alive ? .15f : .3f);
            v.level = Mathf.MoveTowards(v.level, goal, dt * fadeRate);
            bool reading = game != null && (game.State == ForestGameSession.ScreenState.Dialogue || game.State == ForestGameSession.ScreenState.Narrative || game.State == ForestGameSession.ScreenState.Record || (game.opening != null && game.opening.IsFilm));
            float duck = v.ambience && reading ? .55f : 1f;
            v.duck = Mathf.MoveTowards(v.duck, duck, dt * 2f);
            v.source.pitch = Mathf.MoveTowards(v.source.pitch, v.pitch, dt * .55f);
            v.source.volume = v.level * (v.ambience ? ForestAudioSettings.Music : ForestAudioSettings.Effects) * v.duck;
            if (!alive && v.level <= 0) finished.Add(pair.Key);
        }
        foreach (var key in finished) { Destroy(loops[key].source.gameObject); loops.Remove(key); }
    }
    // Outdoors: insects by night (wind and day birds only when there is no BGM). Underground: cave drips.
    private void Ambience()
    {
        if (game == null && Time.unscaledTime >= nextFind) { game = FindFirstObjectByType<ForestGameSession>(); nextFind = Time.unscaledTime + 2f; }
        if (game == null || game.player == null) return;
        bool menu = game.State == ForestGameSession.ScreenState.Title || game.State == ForestGameSession.ScreenState.Worlds;
        if (menu || game.clock == null || !game.clock.IsNight) ForestSounds.Loop(this, ForestSoundId.BackgroundMusic);
        if (menu) return;
        if (Time.unscaledTime >= nextPlace)   // FindObjectsByType per frame is too costly; twice a second is plenty
        {
            nextPlace = Time.unscaledTime + .5f; var p = game.opening != null && game.opening.IsFilm ? game.tool.viewCamera.transform.position : game.player.transform.position; underground = p.y < -1f;
            if (!underground) foreach (var w in ForestVoxelWorld.For(game)) if (w.Contains(p)) { underground = true; break; }
        }
        if (underground) { ForestSounds.Loop(this, ForestSoundId.AmbienceCave, null, 1f); return; }
        // The BGM already carries birds and wind (user 2026-11-25), so the wind/day-bird beds play only without it.
        bool musicHasNature = ForestSounds.Has(ForestSoundId.BackgroundMusic);
        float hour = game.clock != null ? game.clock.Hour : 12f;
        bool day = hour >= 5.5f && hour < 19.5f;
        if (!musicHasNature) ForestSounds.Loop(this, ForestSoundId.AmbienceWind, null, .55f);
        if (!day) ForestSounds.Loop(this, ForestSoundId.AmbienceNightInsects, null, 1f);
        else if (!musicHasNature) ForestSounds.Loop(this, ForestSoundId.AmbienceDayBirds, null, 1f);
    }
}
