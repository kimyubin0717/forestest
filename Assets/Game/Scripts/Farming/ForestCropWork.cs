using UnityEngine;

public sealed class ForestCropWork : ForestWorkBehaviour
{
    public ForestCropPlant plant;
    private ForestWorkTree target;
    private ForestResourceYield resourceYield;
    private ForestWorkTree Target => target != null ? target : target = GetComponent<ForestWorkTree>();
    private ForestResourceYield Yield => resourceYield != null ? resourceYield : resourceYield = GetComponent<ForestResourceYield>();
    public bool InSeason => SeasonAllows(Target.game);
    private bool ReadyToHarvest => plant==null||plant.Mature;
    public override ForestWorkTree.WorkKind Kind => ForestWorkTree.WorkKind.Soil;
    public override string ToolHint => !ReadyToHarvest ? plant.GrowthLabel : !InSeason ? "수확 계절: " + plant.SeasonLabel :
        !HasBagSpace(Target.game) ? "가방 공간이 부족합니다" : "3 괭이 · 작물 수확";
    public override string GetDisplayName(ForestWorkTree work)
    {
        string name = plant != null ? ForestResourceInventory.Name(plant.item) : "작물";
        return name + (!ReadyToHarvest ? " · "+plant.GrowthLabel : work.Completed ? " · 수확 완료" : InSeason ? " · 수확 가능" : " · 제철 아님");
    }
    public override bool CanUseTool(ForestGameSession game)
    {
        SyncYield();
        return HasSelectedTool(game, 2) && ReadyToHarvest && SeasonAllows(game) && HasBagSpace(game);
    }
    public override bool CanRenew(ForestWorkTree work) => false;
    private bool SeasonAllows(ForestGameSession game)
    {
        return plant == null || (game != null && game.clock != null && game.clock.seasons != null &&
            plant.AllowsSeason(game.clock.seasons.CurrentSeason));
    }
    private bool HasBagSpace(ForestGameSession game)
    {
        return Yield == null || !Yield.directToInventory ||
            (game != null && game.resources != null && game.resources.CanAdd(Yield.item, Yield.amount));
    }
    private void SyncYield()
    {
        if (plant == null || Yield == null) return;
        Yield.item = plant.item;
        Yield.directToInventory = true;
    }
    public void RefreshSeason()
    {
        if (plant == null || Target == null) return;
        SyncYield();
        bool available = ReadyToHarvest && InSeason && !Target.Completed;
        if (Target.visual != null && Target.visual.activeSelf != available) Target.visual.SetActive(available);
        if (Target.workCollider != null) Target.workCollider.enabled = InSeason; // Empty/growing plots still need an E interaction target.
    }
    private void LateUpdate() => RefreshSeason();
}
