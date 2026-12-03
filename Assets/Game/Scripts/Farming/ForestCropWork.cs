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
        !HasBagSpace(Target.game) ? "가방 공간이 부족합니다" : "괭이 · 작물 수확";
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
    private BoxCollider cropCollider;
    private Vector3 matureSize, matureCenter;
    private bool? colliderMature;
    private void RefreshCollision(bool mature)
    {
        var box = Target.workCollider as BoxCollider;
        if (box == null) return;
        if (cropCollider != box)
        {
            cropCollider = box; matureSize = box.size; matureCenter = box.center; colliderMature = null;
        }
        if (colliderMature == mature) return;
        // Keep a raycast target for E, but let the capsule step over an empty/growing plot.
        box.size = mature ? matureSize : new Vector3(matureSize.x, .04f, matureSize.z);
        box.center = mature ? matureCenter : new Vector3(matureCenter.x, Mathf.Min(0, matureCenter.y - matureSize.y * .5f) + .02f, matureCenter.z);
        colliderMature = mature;
    }
    public bool ContainsGroundPoint(Vector3 point)
    {
        var box=Target.workCollider as BoxCollider;
        if(box==null)return false;
        var local=box.transform.InverseTransformPoint(point)-box.center;
        return Mathf.Abs(local.x)<=box.size.x*.5f+.01f && Mathf.Abs(local.z)<=box.size.z*.5f+.01f && Mathf.Abs(local.y)<=.5f;
    }
    private void OnDisable()
    {
        if (cropCollider != null) { cropCollider.size = matureSize; cropCollider.center = matureCenter; }
        cropCollider = null; colliderMature = null;
    }
    public void RefreshSeason()
    {
        if (plant == null || Target == null) return;
        SyncYield();
        bool available = ReadyToHarvest && InSeason && !Target.Completed;
        if (Target.visual != null && Target.visual.activeSelf != available) Target.visual.SetActive(available);
        RefreshCollision(available);
        if (Target.workCollider != null) Target.workCollider.enabled = InSeason; // Empty/growing plots still need an E interaction target.
    }
    private void LateUpdate() { plant?.TickGrowth(Time.deltaTime); RefreshSeason(); }
}
