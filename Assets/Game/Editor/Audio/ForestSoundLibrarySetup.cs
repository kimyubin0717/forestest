using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Measures Assets/Sound and writes Resources/Audio/ForestSoundLibrary with equal-loudness gains.</summary>
public static class ForestSoundLibrarySetup
{
    // Match short events by weighted RMS in their strongest 70 ms. Use gated RMS for sustained sounds.
    // Music sits well under the effects and just above the ambience beds (user 2026-11-25: "작게").
    public const float OneShotDb = -22f, LoopDb = -27f, AmbienceDb = -32f, MusicDb = -30f, PeakCeilingDb = -4f;
    private static readonly Dictionary<string, ForestSoundId> Files = new Dictionary<string, ForestSoundId>
    {
        {"Movement/Footstep_Dirt", ForestSoundId.FootstepDirt}, {"Movement/Footstep_Grass", ForestSoundId.FootstepGrass},
        {"Movement/Footstep_Stone", ForestSoundId.FootstepStone}, {"Movement/Footstep_Wood", ForestSoundId.FootstepWood},
        {"Movement/Jump", ForestSoundId.Jump}, {"Movement/Land", ForestSoundId.Land},
        {"Tools/Tool_Equip", ForestSoundId.ToolEquip}, {"Tools/Tool_Miss", ForestSoundId.ToolMiss}, {"Tools/Punch_Impact", ForestSoundId.PunchImpact},
        {"Tools/Axe_Hit", ForestSoundId.AxeHit}, {"Tools/Tree_Fall", ForestSoundId.TreeFall}, {"Tools/Pickaxe_Hit", ForestSoundId.PickaxeHit},
        {"Tools/Ore_Break", ForestSoundId.OreBreak}, {"Tools/Soil_Dig", ForestSoundId.SoilDig}, {"Tools/Drill_Loop", ForestSoundId.DrillLoop},
        {"Tools/Blast_Drill", ForestSoundId.BlastDrill}, {"Tools/Mine_Section_Clear", ForestSoundId.MineSectionClear},
        {"Farming/Till", ForestSoundId.Till}, {"Farming/Plant", ForestSoundId.Plant}, {"Farming/Water", ForestSoundId.Water}, {"Farming/Harvest", ForestSoundId.Harvest},
        {"Vehicles/Bicycle_Ride_Loop", ForestSoundId.BicycleRideLoop}, {"Vehicles/Excavator_Engine_Loop", ForestSoundId.ExcavatorEngineLoop},
        {"Vehicles/Excavator_Work_Loop", ForestSoundId.ExcavatorWorkLoop},
        {"Life/Door", ForestSoundId.Door}, {"Life/Item_Pickup", ForestSoundId.ItemPickup}, {"Life/Trade_Complete", ForestSoundId.TradeComplete},
        {"Life/Quest_Accept", ForestSoundId.QuestAccept}, {"Life/Quest_Complete", ForestSoundId.QuestComplete}, {"Life/Save_Sleep_Complete", ForestSoundId.SaveSleepComplete},
        {"UI/UI_Select", ForestSoundId.UISelect}, {"UI/UI_Cancel", ForestSoundId.UICancel}, {"UI/UI_Denied", ForestSoundId.UIDenied},
        {"Ambience/Wind_Leaves_Loop", ForestSoundId.AmbienceWind}, {"Ambience/Day_Birds_Loop", ForestSoundId.AmbienceDayBirds},
        {"Ambience/Night_Insects_Loop", ForestSoundId.AmbienceNightInsects}, {"Ambience/Water_Stream_Loop", ForestSoundId.AmbienceWater},
        {"Ambience/Cave_Drips_Loop", ForestSoundId.AmbienceCave},
        {"Production/Chainsaw_Run_Loop", ForestSoundId.ChainsawRunLoop},
        {"Production/Drone_Rotor_Loop", ForestSoundId.DroneRotorLoop},
        {"Production/Timber_Mill_Loop", ForestSoundId.TimberMillLoop},
        {"Production/Timber_Move", ForestSoundId.TimberMove},
        {"Production/Log_Settle", ForestSoundId.LogSettle},
        {"Music/Copper_Kettle_Afternoon_Loop.mp3", ForestSoundId.BackgroundMusic},
        {"Vehicles/Vehicle_Mount", ForestSoundId.VehicleMount}, {"Vehicles/Vehicle_Dismount", ForestSoundId.VehicleDismount},
        {"Life/Portal_Travel", ForestSoundId.PortalTravel}, {"Life/Book_Open", ForestSoundId.BookOpen},
        {"Production/Basket_Load", ForestSoundId.BasketLoad},
    };

    [MenuItem("Forest/Audio/Rebuild sound library")]
    public static string Rebuild()
    {
        const string folder = "Assets/Game/Resources/Audio", path = folder + "/ForestSoundLibrary.asset";
        Directory.CreateDirectory(folder);
        var library = AssetDatabase.LoadAssetAtPath<ForestSoundLibrary>(path);
        if (library == null) { library = ScriptableObject.CreateInstance<ForestSoundLibrary>(); AssetDatabase.CreateAsset(library, path); }
        var list = new List<ForestSoundLibrary.Entry>(); var report = new System.Text.StringBuilder(); int missing = 0;
        foreach (var pair in Files)
        {
            bool music = pair.Key.StartsWith("Music/");
            string asset = "Assets/Sound/" + pair.Key + (music ? "" : ".wav");
            if (music) SetLoad(asset, AudioClipLoadType.DecompressOnLoad);   // samples are only readable decoded
            else Preload(asset);   // first play used to load the file on the spot: the 28 s cave loop hitched 110 ms at the mine entrance
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(asset);
            if (clip == null) { report.AppendLine("missing " + pair.Key); missing++; continue; }
            bool loop = music || pair.Key.EndsWith("_Loop"), ambience = music || pair.Key.StartsWith("Ambience/");
            var (pitch, cutoff) = Tone(pair.Value);
            Measure(clip, !loop, cutoff, out float rms, out float peak, out float lead);
            if (music) { SetLoad(asset, AudioClipLoadType.Streaming); clip = AssetDatabase.LoadAssetAtPath<AudioClip>(asset); }
            float target = music ? MusicDb : ambience ? AmbienceDb : pair.Value switch
            {
                ForestSoundId.FootstepDirt or ForestSoundId.FootstepGrass or ForestSoundId.FootstepStone or ForestSoundId.FootstepWood => -21f,
                ForestSoundId.UISelect or ForestSoundId.UICancel or ForestSoundId.UIDenied => -26f,
                ForestSoundId.BlastDrill => -23f,
                ForestSoundId.DrillLoop or ForestSoundId.ChainsawRunLoop => -30f,
                ForestSoundId.DroneRotorLoop or ForestSoundId.TimberMillLoop => -32f,
                _ => loop ? LoopDb : OneShotDb
            };
            // The runtime limiter rounds off transients above the peak target.
            // Music is never boosted: its gain becomes AudioSource volume, which stops at 1.
            float gainDb = music ? Mathf.Min(target - rms, 0f) : Mathf.Min(target - rms, 12f);
            var e = new ForestSoundLibrary.Entry { id = pair.Value, clip = clip, gain = Mathf.Pow(10f, gainDb / 20f), loop = loop, ambience = ambience, music = music,
                trim = !loop && lead > .03f ? lead - .005f : 0f, limit = !music && peak + gainDb > PeakCeilingDb,
                pitch = pitch, toneCutoff = cutoff };
            list.Add(e);
            report.AppendLine(string.Format("{0,-30} rms {1,6:F1} peak {2,5:F1} -> gain {3,5:F1} dB{4}{5}", pair.Key, rms, peak, gainDb, e.limit ? " +limiter" : "", e.trim > 0 ? " trim " + e.trim.ToString("F3") + "s" : ""));
        }
        library.entries = list.ToArray(); EditorUtility.SetDirty(library); AssetDatabase.SaveAssets();
        return "entries=" + list.Count + " missing=" + missing + "\n" + report;
    }
    // Effects load with the scene (behind the title/loading screen) instead of on first play.
    private static void Preload(string asset)
    {
        var importer = AssetImporter.GetAtPath(asset) as AudioImporter; if (importer == null) return;
        var s = importer.defaultSampleSettings; if (s.preloadAudioData) return;
        s.preloadAudioData = true; importer.defaultSampleSettings = s; importer.SaveAndReimport();
    }
    private static void SetLoad(string asset, AudioClipLoadType type)
    {
        var importer = AssetImporter.GetAtPath(asset) as AudioImporter; if (importer == null) return;
        var s = importer.defaultSampleSettings; if (s.loadType == type) return;
        s.loadType = type; importer.defaultSampleSettings = s; importer.SaveAndReimport();
    }
    private static (float pitch, float cutoff) Tone(ForestSoundId id) => id switch
    {
        ForestSoundId.PickaxeHit => (.90f, 1500f),
        ForestSoundId.DrillLoop => (.90f, 1450f),
        ForestSoundId.ChainsawRunLoop => (.94f, 1900f),
        ForestSoundId.OreBreak or ForestSoundId.AxeHit => (.95f, 2600f),
        ForestSoundId.BicycleRideLoop => (.95f, 2050f),
        ForestSoundId.ItemPickup or ForestSoundId.TradeComplete => (.84f, 0f),
        ForestSoundId.QuestAccept or ForestSoundId.QuestComplete or ForestSoundId.MineSectionClear => (.91f, 0f),
        ForestSoundId.AmbienceCave or ForestSoundId.AmbienceNightInsects => (1f, 3100f),
        _ => (1f, 0f)
    };

    private static void Measure(AudioClip clip, bool oneShot, float cutoff, out float rmsDb, out float peakDb, out float lead)
    {
        var data = new float[clip.samples * clip.channels]; clip.GetData(data, 0);
        ForestSoundLibrary.Entry.Soften(data, clip.channels, clip.frequency, cutoff, !oneShot);
        float peak = 0, gate = Mathf.Pow(10, -36f / 20f), wgate = Mathf.Pow(10, -45f / 20f); int first = -1;
        for (int i = 0; i < data.Length; i++) { float a = Mathf.Abs(data[i]); if (a > peak) peak = a; if (first < 0 && a > gate) first = i / clip.channels; }
        int win = clip.frequency / 20 * clip.channels; double sum = 0; long n = 0;
        for (int w = 0; w + win <= data.Length; w += win)
        { double ws = 0; for (int i = w; i < w + win; i++) ws += data[i] * data[i]; if (System.Math.Sqrt(ws / win) > wgate) { sum += ws; n += win; } }
        double power = oneShot ? TransientPower(data, clip.frequency, clip.channels) : n > 0 ? sum / n : 0;
        rmsDb = 20f * Mathf.Log10(Mathf.Max(1e-6f, (float)System.Math.Sqrt(power)));
        peakDb = 20f * Mathf.Log10(Mathf.Max(1e-6f, peak)); lead = Mathf.Max(0, first) / (float)clip.frequency;
    }

    private static double TransientPower(float[] data, int rate, int channels)
    {
        int halfWindow = Mathf.Max(1, Mathf.RoundToInt(rate * .035f)) * channels;
        float bassAlpha = 1f - Mathf.Exp(-2f * Mathf.PI * 55f / rate);
        float shelfAlpha = 1f - Mathf.Exp(-2f * Mathf.PI * 1450f / rate);
        var bass = new float[channels];
        var mid = new float[channels];
        double previous = 0, current = 0, strongest = 0;
        for (int i = 0; i < data.Length; i++)
        {
            int channel = i % channels;
            bass[channel] += bassAlpha * (data[i] - bass[channel]);
            float signal = data[i] - bass[channel];
            mid[channel] += shelfAlpha * (signal - mid[channel]);
            float weighted = signal + .4f * (signal - mid[channel]);
            current += weighted * weighted;
            if ((i + 1) % halfWindow != 0) continue;
            strongest = System.Math.Max(strongest, previous + current);
            previous = current;
            current = 0;
        }
        return System.Math.Max(strongest, previous + current) / (2 * halfWindow);
    }
}
