using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Main-mine cleanup sections (user request 2026-11-24): 8 m × 8 m columns split at the depth grades.
/// When 90% of a section's diggable soil is gone, the rest vanishes top-down, the space becomes a passage
/// with the auto-dig shape (roof, ramp, secret-room shell stay), and lanterns fade in. No reward.
/// Nothing is saved: on load, a section at 90%+ is simply cleared and lit again without the show.
/// </summary>
[RequireComponent(typeof(ForestContinuousMine))]
public sealed class ForestMineSections : MonoBehaviour
{
    public const float ClearShare = .9f, ColumnSize = 8f;
    private static readonly float[] Grades = { 3f, 7f, 13f, 20f };   // depth bands match the tool tiers
    private const int MinimumCells = 120;                               // smaller leftovers (edges, roof) are not sections
    private const string LightsRoot = "Cleared section lights";

    private sealed class Section { public Bounds bounds; public int[] keys; public bool cleared; public float share; public string label; }
    private ForestContinuousMine mine;
    private ForestVoxelWorld terrain => mine.terrain;
    private List<Section> sections;
    private ForestVoxelField builtFor;
    private Coroutine building;
    private AudioSource speaker; private AudioClip chime;

    private void Awake() { mine = GetComponent<ForestContinuousMine>(); }
    private void Update()
    {
        if (terrain == null || terrain.Field == null) return;
        if (builtFor != terrain.Field && building == null) building = StartCoroutine(Build(terrain.Field));
    }

    /// <summary>Called after a player/excavator dig removed soil.</summary>
    public void OnDug(Vector3 world, float radius)
    {
        if (sections == null || terrain.Excavated) return;
        var reach = new Bounds(world, Vector3.one * (radius * 2 + 1));
        foreach (var s in sections)
        {
            if (s.cleared || !s.bounds.Intersects(reach)) continue;
            s.share = Share(s);
            if (s.share >= ClearShare) StartCoroutine(Clear(s, true));
        }
    }
    /// <summary>The unfinished section around a point, for the HUD.</summary>
    public bool Progress(Vector3 world, out float share, out string label)
    {
        share = 0; label = null;
        if (sections == null || terrain.Excavated) return false;
        foreach (var s in sections)
            if (s.bounds.Contains(world)) { if (s.cleared) return false; share = s.share; label = s.label; return true; }
        return false;
    }

    private IEnumerator Build(ForestVoxelField f)
    {
        sections = null; RemoveLights();
        var list = new Dictionary<Vector3Int, List<int>>(); var origin = terrain.transform.position;
        // 8-cell blocks; blocks away from the dig tube are skipped whole, and the work stops at 4 ms a frame
        // (user 2026-11-26: the old full-volume pass ran up to 140 ms per frame for 4 s after starting).
        const int B = 8; var budget = System.Diagnostics.Stopwatch.StartNew(); float reach = B * f.Spacing * .87f + 1f;
        for (int bz = 0; bz * B < f.Size.z; bz++) for (int by = 0; by * B < f.Size.y; by++) for (int bx = 0; bx * B < f.Size.x; bx++)
        {
            var centre = (new Vector3(bx, by, bz) * B + Vector3.one * (B * .5f)) * f.Spacing;
            if (f.ZoneDistance != null && f.ZoneDistance(centre) > reach) continue;
            for (int z = Mathf.Max(2, bz * B); z < Mathf.Min(f.Size.z - 1, bz * B + B); z++)
            for (int y = Mathf.Max(1, by * B); y < Mathf.Min(f.Size.y, by * B + B); y++)
            for (int x = Mathf.Max(2, bx * B); x < Mathf.Min(f.Size.x - 1, bx * B + B); x++)
            {
                var p = new Vector3Int(x, y, z);
                if (f.Original(p) <= 0 || f.IsExteriorTrim(p) || mine.ExcavatedDensity(p) > 0) continue;   // only soil the auto-dig would remove
                Vector3 w = origin + (Vector3)p * f.Spacing; float depth = terrain.surfaceY - w.y;
                int band = 0; while (band < Grades.Length && depth >= Grades[band]) band++;
                var id = new Vector3Int(Mathf.FloorToInt((w.x - origin.x) / ColumnSize), band, Mathf.FloorToInt((w.z - origin.z) / ColumnSize));
                if (!list.TryGetValue(id, out var keys)) list[id] = keys = new List<int>();
                keys.Add(f.Key(p));
            }
            if (budget.Elapsed.TotalMilliseconds > 4) { yield return null; budget.Restart(); if (terrain.Field != f) { building = null; yield break; } }
        }
        var result = new List<Section>();
        // The section pass walks every collected cell again; it shares the 4 ms budget
        // (2026-12-03: done in one frame it was a 33 ms hitch ~5.7 s after a new run).
        foreach (var pair in list)
        {
            if (pair.Value.Count < MinimumCells) continue;
            var b = new Bounds(origin + (Vector3)f.Point(pair.Value[0]) * f.Spacing, Vector3.zero);
            foreach (int key in pair.Value) b.Encapsulate(origin + (Vector3)f.Point(key) * f.Spacing);
            b.Expand(f.Spacing);
            var s = new Section { bounds = b, keys = pair.Value.ToArray(), label = (char)('A' + pair.Key.y) + "-" + (pair.Key.x + 1) + "-" + (pair.Key.z + 1) };
            s.share = Share(s); result.Add(s);
            if (budget.Elapsed.TotalMilliseconds > 4) { yield return null; budget.Restart(); if (terrain.Field != f) { building = null; yield break; } }
        }
        sections = result; builtFor = f; building = null;
        // A reload (or the excavator's full dig) brings back finished sections quietly.
        foreach (var s in sections) if (terrain.Excavated) s.cleared = true; else if (s.share >= ClearShare) StartCoroutine(Clear(s, false));
    }
    private float Share(Section s)
    {
        var f = terrain.Field; int air = 0;
        foreach (int key in s.keys) if (f.At(f.Point(key)) <= 0) air++;
        return (float)air / s.keys.Length;
    }

    private IEnumerator Clear(Section s, bool show)
    {
        if (s.cleared) yield break;
        s.cleared = true; s.share = 1;
        var f = terrain.Field; int cs = terrain.chunkSize; var origin = terrain.transform.position;
        while (terrain.Field == f && terrain.PendingGeometryCount != 0) yield return null;
        if (terrain.Field != f) yield break;
        var order = new List<int>(s.keys); order.Sort((a, b) => f.Point(b).y.CompareTo(f.Point(a).y));   // top layer first
        var queue = new HashSet<Vector3Int>(); int lastY = int.MinValue; var rng = new System.Random(s.keys[0]);
        if (show && !ForestSounds.Play(ForestSoundId.MineSectionClear)) ForestAudioSettings.PlayEffect(Speaker(), Chime(), .5f);
        foreach (int key in order)
        {
            var p = f.Point(key);
            if (show && p.y != lastY && lastY != int.MinValue)
            {
                Rebuild(queue);
                var dust = new Vector3(Mathf.Lerp(s.bounds.min.x, s.bounds.max.x, (float)rng.NextDouble()), origin.y + lastY * f.Spacing, Mathf.Lerp(s.bounds.min.z, s.bounds.max.z, (float)rng.NextDouble()));
                ForestWorkEffects.Play(ForestWorkEffects.Effect.Soil, dust, Vector3.up, 2f);
                do { yield return null; }
                while (terrain.Field == f && terrain.PendingGeometryCount != 0);
                if (terrain.Field != f || terrain.Excavated || terrain.HoldStreaming) yield break;
            }
            lastY = p.y;
            float target = mine.ExcavatedDensity(p);
            if (target < f.At(p)) f.Changes[key] = target;
            // Neighbour chunks too: the newly exposed walls just outside the section belong to them.
            var a = Vector3Int.Max(Vector3Int.zero, Vector3Int.FloorToInt(((Vector3)p - Vector3.one * 3) / cs));
            var b = Vector3Int.Min((f.Size - Vector3Int.one) / cs, Vector3Int.FloorToInt(((Vector3)p + Vector3.one * 3) / cs));
            for (int cz = a.z; cz <= b.z; cz++) for (int cy = a.y; cy <= b.y; cy++) for (int cx = a.x; cx <= b.x; cx++) queue.Add(new Vector3Int(cx, cy, cz));
        }
        Rebuild(queue); Physics.SyncTransforms();
        if (show) mine.mine.game?.NotifyImportant("구역 " + s.label + " 정리 완료 · 통로가 밝아졌습니다");
        StartCoroutine(Light(s, show));
    }
    private void Rebuild(HashSet<Vector3Int> queue)
    {
        foreach (var c in queue) if (terrain.HasChunk(c)) terrain.RebuildChunk(c); else terrain.Invalidate(c);   // never-built chunks stream in with the new shape
        queue.Clear();
    }

    // One warm light in the middle of the new passage and a lantern on up to two nearby walls; they fade in.
    private IEnumerator Light(Section s, bool show)
    {
        var root = transform.Find(LightsRoot);
        if (root == null) { root = new GameObject(LightsRoot).transform; root.SetParent(transform, false); }
        var lights = new List<(Light light, float intensity)>();
        Vector3 top = new Vector3(s.bounds.center.x, s.bounds.max.y, s.bounds.center.z);
        while (root != null)   // a far section's floor chunk streams in only when the player comes near

        {
            if (Physics.Raycast(top, Vector3.down, out var floor, s.bounds.size.y + 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Vector3 eye = floor.point + Vector3.up * 2f; int walls = 0;
                lights.Add((PointLight(root, floor.point + Vector3.up * 3f, 12, 10), 10));
                foreach (var dir in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    if (walls >= 2) break;
                    if (!Physics.Raycast(eye, dir, out var hit, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                        hit.collider.GetComponent<ForestVoxelChunk>() == null || Mathf.Abs(hit.normal.y) > .5f || mine.wallLantern == null) continue;
                    var normal = new Vector3(hit.normal.x, 0, hit.normal.z).normalized;
                    var lantern = Instantiate(mine.wallLantern, hit.point + normal * .22f + Vector3.down * .3f, Quaternion.LookRotation(normal), root);
                    lantern.name = "Section lantern " + s.label;
                    foreach (var c in lantern.GetComponentsInChildren<Collider>()) Destroy(c);
                    lights.Add((PointLight(lantern.transform, lantern.transform.position + normal * .5f + Vector3.up * .35f, 10, 8), 8)); walls++;
                }
                break;
            }
            yield return new WaitForSeconds(1f);
        }
        if (!show) yield break;
        for (float t = 0; t < 1.2f; t += Time.deltaTime)   // brighten instead of popping on
        {
            foreach (var (light, intensity) in lights) if (light != null) light.intensity = intensity * Mathf.SmoothStep(0, 1, t / 1.2f);
            yield return null;
        }
        foreach (var (light, intensity) in lights) if (light != null) light.intensity = intensity;
    }
    private static Light PointLight(Transform parent, Vector3 at, float range, float intensity)
    {
        var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(parent, true); l.transform.position = at;
        l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = new Color(1f, .78f, .5f); l.shadows = LightShadows.None;
        return l;
    }
    private void RemoveLights() { var old = transform.Find(LightsRoot); if (old != null) { old.SetParent(null); Destroy(old.gameObject); } }

    private AudioSource Speaker()
    {
        if (speaker == null) { speaker = gameObject.AddComponent<AudioSource>(); speaker.spatialBlend = 0; speaker.playOnAwake = false; }
        return speaker;
    }
    // Three rising bell notes: a short "all clean" sparkle.
    private AudioClip Chime()
    {
        if (chime != null) return chime;
        const int rate = 22050; float length = .9f; var data = new float[(int)(rate * length)];
        float[] notes = { 784f, 988f, 1319f };
        for (int n = 0; n < notes.Length; n++)
        {
            int start = (int)(rate * n * .12f);
            for (int i = start; i < data.Length; i++)
            {
                float t = (float)(i - start) / rate;
                data[i] += Mathf.Sin(2 * Mathf.PI * notes[n] * t) * Mathf.Exp(-t * 5f) * .28f;
            }
        }
        chime = AudioClip.Create("Section clear chime", data.Length, 1, rate, false); chime.SetData(data, 0);
        return chime;
    }
    private void OnDestroy() { if (chime != null) Destroy(chime); }
}
