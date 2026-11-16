using UnityEngine;

public sealed class ForestDigCell : MonoBehaviour
{
    public ForestGameSession game;
    public string cellId;
    [Range(1, 5)] public int requiredTier = 1;
    public int requiredHits = 6, rewardAmount = 3;
    public ForestResource resource;
    public GameObject face;
    public int Hits { get; private set; }
    public bool Completed => Hits >= requiredHits;
    public string Status => "지층 T" + requiredTier + " · 내구도 " + Mathf.Max(0, requiredHits - Hits) + "/" + requiredHits;
    public static int HeldTier(ForestGameSession g)
    {
        if (g == null || g.inventory == null || !g.tool.Equipped || !g.HasTool(g.SelectedSlot)) return 0;
        return g.SelectedSlot == 1 ? 2 : g.SelectedSlot == 6 ? 3 : g.SelectedSlot == 7 ? 4 : 0;
    }
    public bool TryWork(int tier, int strength)
    {
        if (game == null || !game.CanControl || Completed || strength <= 0 || tier < requiredTier) return false;
        Hits = Mathf.Min(requiredHits, Hits + strength);
        if (Completed)
        {
            face.SetActive(false);
            game.tool.contactLimiter?.ResetContact();
            ForestResourcePickup.Spawn(game, resource, rewardAmount, transform.position - transform.forward * .8f + Vector3.up * .25f);
            game.wallet.RecordCompletedJob();
        }
        return true;
    }
    public void Restore(int hits) { Hits = hits;var mine=GetComponentInParent<ForestSlopedMine>(); if (face != null) face.SetActive(!Completed&&(mine==null||mine.continuousTerrain==null)); }
}
