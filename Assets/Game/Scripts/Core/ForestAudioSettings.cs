using System;
using UnityEngine;

/// <summary>
/// Player volume settings (0-1), kept per device in PlayerPrefs, not in the save file.
/// Every sound goes through here: effects with PlayEffect, music by multiplying its volume by Music
/// and listening to Changed.
/// </summary>
public static class ForestAudioSettings
{
    private const string MusicKey = "forest.volume.music", EffectsKey = "forest.volume.effects";
    public static event Action Changed;
    public static float Music { get => PlayerPrefs.GetFloat(MusicKey, .8f); set => Store(MusicKey, value); }
    public static float Effects { get => PlayerPrefs.GetFloat(EffectsKey, .8f); set => Store(EffectsKey, value); }
    private static void Store(string key, float value)
    {
        value = Mathf.Clamp01(float.IsFinite(value) ? value : 0);
        if (Mathf.Approximately(PlayerPrefs.GetFloat(key, -1), value)) return;
        PlayerPrefs.SetFloat(key, value); PlayerPrefs.Save(); Changed?.Invoke();
    }
    /// <summary>One-shot effect at the player's effects volume.</summary>
    public static void PlayEffect(AudioSource source, AudioClip clip, float volume = 1f)
    {
        if (source != null && clip != null && Effects > 0) source.PlayOneShot(clip, volume * Effects);
    }
}
