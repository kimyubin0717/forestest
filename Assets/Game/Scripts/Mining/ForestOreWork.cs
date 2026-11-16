using UnityEngine;

/// <summary>채굴할 광석에 붙입니다. 광산 입구는 ForestWorkTree의 Prerequisite으로 연결합니다.</summary>
public sealed class ForestOreWork : ForestWorkBehaviour
{
    [Header("광석 · 채굴 규칙")]
    public string workName = "광석 채굴";
    [Tooltip("선행 작업이 없는 광석만 재생성할 수 있습니다. 광산 안의 광석은 재시작할 때 초기화됩니다.")]
    public bool replenish = true;

    public override ForestWorkTree.WorkKind Kind => ForestWorkTree.WorkKind.Ore;
    public override string ToolHint => "2 곡괭이";
    public override string GetDisplayName(ForestWorkTree target) => workName;
    public override bool CanUseTool(ForestGameSession game) => HasSelectedTool(game, 1);
    public override bool CanRenew(ForestWorkTree target) => replenish && base.CanRenew(target);
}
