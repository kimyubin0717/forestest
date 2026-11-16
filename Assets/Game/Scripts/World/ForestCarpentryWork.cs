using UnityEngine;

/// <summary>목공 작업물에 붙입니다. 준비된 집터는 ForestWorkTree의 Prerequisite에 연결합니다.</summary>
public sealed class ForestCarpentryWork : ForestWorkBehaviour
{
    [Header("목공 · 조립 규칙")]
    public string workName = "목재 조립";
    [Tooltip("선행 준비가 없는 독립 작업물을 완료 후 다시 사용할지 선택합니다.")]
    public bool repeatable = true;

    public override ForestWorkTree.WorkKind Kind => ForestWorkTree.WorkKind.Carpentry;
    public override string ToolHint => "3 작업도구 · 망치";
    public override string GetDisplayName(ForestWorkTree target) => workName;
    public override bool CanUseTool(ForestGameSession game) => HasSelectedTool(game, 3);
    public override bool CanRenew(ForestWorkTree target) => repeatable && base.CanRenew(target);
}
