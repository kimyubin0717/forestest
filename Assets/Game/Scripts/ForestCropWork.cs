public sealed class ForestCropWork : ForestWorkBehaviour
{
    public override ForestWorkTree.WorkKind Kind=>ForestWorkTree.WorkKind.Soil;
    public override string ToolHint=>"3 괭이 · 작물 수확";
    public override string GetDisplayName(ForestWorkTree target)=>"작물 수확";
    public override bool CanUseTool(ForestGameSession game)=>HasSelectedTool(game,2);
    public override bool CanRenew(ForestWorkTree target)=>false;
}
