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
    BackgroundMusic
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
        public const float Ceiling = .89f;   // -1 dBFS
    }
    public Entry[] entries = new Entry[0];
    public const string ResourcePath = "Audio/ForestSoundLibrary";
}
