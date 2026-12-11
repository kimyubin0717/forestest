using System;
using UnityEngine;

/// <summary>매일 자정에 갱신되는 품목별 시세. 저장한 난수 상태로 다음 시세도 이어집니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestMarket : MonoBehaviour
{
    public const int ItemCount = (int)ForestResource.Diamond + 1;
    private const int LegacyItemCount = (int)ForestResource.Soil + 1;
    [Serializable] public sealed class Snapshot
    {
        public int[] percentages, previous;
        public int randomState;
    }
    public const int Minimum = 60, Maximum = 160;
    public const int CropMinimum = 40, CropMaximum = 200;
    public static int MinimumFor(ForestResource item) => ForestFarmProgress.IsCrop(item) ? CropMinimum : Minimum;
    public static int MaximumFor(ForestResource item) => ForestFarmProgress.IsCrop(item) ? CropMaximum : Maximum;
    private int[] percentages = new int[ItemCount];
    private int[] previous = new int[ItemCount];
    private uint randomState;
    public int DailySeed => unchecked((int)randomState);

    public void ResetMarket(int seed)
    {
        randomState = seed == 0 ? 1u : unchecked((uint)seed);
        for (int i = 0; i < ItemCount; i++) { previous[i] = 100; percentages[i] = 80 + Next(41); }
    }
    private int Next(int max)
    {
        randomState ^= randomState << 13; randomState ^= randomState >> 17; randomState ^= randomState << 5;
        return (int)(randomState % (uint)max);
    }
    public void AdvanceDay()
    {
        for (int i = 0; i < ItemCount; i++)
        {
            previous[i] = Percentage((ForestResource)i);
            var item = (ForestResource)i;
            int min = MinimumFor(item), max = MaximumFor(item);
            int shift = Next(ForestFarmProgress.IsCrop(item) ? 40 : 25) + 1;
            int direction = Next(2) == 0 ? -1 : 1;
            int next = previous[i] + shift * direction;
            if (next < min || next > max) next = previous[i] - shift * direction;
            percentages[i] = Mathf.Clamp(next, min, max);
        }
    }
    public int Percentage(ForestResource item)
    {
        int i = (int)item;
        return i >= 0 && i < ItemCount && percentages[i] > 0 ? percentages[i] : 100;
    }
    public int Price(ForestResource item, int basePrice) => basePrice <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(basePrice * Percentage(item) / 100f));
    public string Trend(ForestResource item)
    {
        int i = (int)item;
        if (i < 0 || i >= ItemCount) return "—";
        int change = Percentage(item) - (previous[i] > 0 ? previous[i] : 100);
        return (change > 0 ? "▲ +" : change < 0 ? "▼ " : "─ ") + change + "%";
    }
    public Snapshot Capture() => new Snapshot { percentages = (int[])percentages.Clone(), previous = (int[])previous.Clone(), randomState = unchecked((int)randomState) };
    public static bool IsValid(Snapshot data) => data != null && data.percentages != null && data.previous != null &&
        (data.percentages.Length == ItemCount || data.percentages.Length == LegacyItemCount || data.percentages.Length == 13) &&
        data.previous.Length == data.percentages.Length && data.randomState != 0 &&
        ValidPercentages(data.percentages) && ValidPercentages(data.previous);
    private static bool ValidPercentages(int[] values)
    { for (int i = 0; i < values.Length; i++) if (values[i] < MinimumFor((ForestResource)i) || values[i] > MaximumFor((ForestResource)i)) return false; return true; }
    public void Restore(Snapshot data)
    {
        if (!IsValid(data)) throw new ArgumentException("Invalid market save");
        percentages = new int[ItemCount]; previous = new int[ItemCount];
        for (int i = 0; i < ItemCount; i++) { percentages[i] = 100; previous[i] = 100; }
        Array.Copy(data.percentages, percentages, data.percentages.Length);
        Array.Copy(data.previous, previous, data.previous.Length);
        randomState = unchecked((uint)data.randomState);
    }
}
