using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestSeasons : MonoBehaviour
{
    [Serializable] public sealed class Palette { public Material source; public Material[] seasons; }
    public ForestWorldClock clock;
    [Min(1)] public int daysPerSeason = 7;
    public Palette[] palettes = new Palette[0];
    public int CurrentSeason => ((Mathf.Max(1, clock.Day) - 1) / Mathf.Max(1, daysPerSeason)) % 4;
    public string DisplayName => Names[CurrentSeason];
    private static readonly string[] Names = { "봄", "여름", "가을", "겨울" };
    private readonly Dictionary<Renderer, Material[]> originals = new Dictionary<Renderer, Material[]>();
    private readonly Dictionary<Material, Material[]> replacements = new Dictionary<Material, Material[]>();
    private int applied = -1;

    public void Apply()
    {
        if (clock == null || applied == CurrentSeason) return;
        if (replacements.Count == 0)
        {
            foreach (var palette in palettes)
                if (palette.source != null && palette.seasons != null && palette.seasons.Length == 4)
                    replacements[palette.source] = palette.seasons;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    if (Array.Exists(materials, m => m != null && replacements.ContainsKey(m))) originals[renderer] = materials;
                }
        }
        foreach (var pair in originals)
        {
            if (pair.Key == null) continue;
            var materials = (Material[])pair.Value.Clone();
            for (int i = 0; i < materials.Length; i++)
                if (materials[i] != null && replacements.TryGetValue(materials[i], out var variants)) materials[i] = variants[CurrentSeason];
            pair.Key.sharedMaterials = materials;
        }
        applied = CurrentSeason;
    }
}
