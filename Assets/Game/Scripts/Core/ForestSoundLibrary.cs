using System;
using UnityEngine;

public enum ForestSoundId
{
    FootstepDirt, FootstepGrass, FootstepStone, FootstepWood, Jump, Land,
    ToolEquip, ToolMiss, PunchImpact, AxeHit, TreeFall, PickaxeHit, OreBreak, SoilDig, DrillLoop, BlastDrill, MineSectionClear,
    Till, Plant, Water, Harvest,
    BicycleRideLoop, ExcavatorEngineLoop, ExcavatorWorkLoop,
    Door, ItemPickup, TradeComplete, QuestAccept, QuestComplete, SaveSleepComplete,
    UISelect, UICancel, UIDenied,
    AmbienceWind, AmbienceDayBirds, AmbienceNightInsects, AmbienceWater, AmbienceCave,
    BackgroundMusic,
    ChainsawRunLoop, DroneRotorLoop, TimberMillLoop, TimberMove, LogSettle,
    VehicleMount, VehicleDismount, PortalTravel, BookOpen, BasketLoad
}

/// <summary>
/// Every game sound with its loudness correction. Built from Assets/Sound by
/// Forest/Audio/Rebuild sound library (ForestSoundLibrarySetup); the WAV files themselves stay untouched.
/// </summary>
[CreateAssetMenu(menuName = "Forest/Sound library")]
public sealed class ForestSoundLibrary : ScriptableObject
{
    [Serializable] public sealed class Entry
    {
        public ForestSoundId id;
        public AudioClip clip;
        [Tooltip("Linear gain that brings the audible part to the shared target loudness.")] public float gain = 1f;
        [Tooltip("Leading silence removed at load (s), so the attack lands on the action frame.")] public float trim;
        public bool loop, ambience;
        [Tooltip("Long streamed track: played as is, the gain goes on the AudioSource volume (no decoded copy).")] public bool music;
        [Tooltip("Gain pushes transients past -1 dBFS: round them off with a soft limiter instead of clipping.")] public bool limit;
        public float pitch = 1f;
        public float toneCutoff;
        public const float Ceiling = .63f;   // -4 dBFS leaves room for overlapping sounds.

        public static void Soften(float[] data, int channels, int rate, float cutoff, bool loop)
        {
            if (cutoff <= 0f) return;
            float alpha = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / rate);
            for (int channel = 0; channel < channels; channel++)
            {
                float low = loop ? data[data.Length - channels + channel] : 0f;
                if (loop)
                    for (int i = Mathf.Max(channel, data.Length - channels * 64 + channel); i < data.Length; i += channels)
                        low += alpha * (data[i] - low);
                for (int i = channel; i < data.Length; i += channels)
                {
                    float sample = data[i];
                    low += alpha * (sample - low);
                    data[i] = .88f * low + .12f * sample;
                }
            }
        }
    }
    public Entry[] entries = new Entry[0];
    public const string ResourcePath = "Audio/ForestSoundLibrary";
}
