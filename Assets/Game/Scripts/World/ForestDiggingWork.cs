using UnityEngine;

/// <summary>일반 굴착 대상과 집터/광산 입구 준비에 붙입니다. 준비 전용 대상은 보상을 지급하지 않습니다.</summary>
public sealed class ForestDiggingWork : ForestWorkBehaviour
{
    [Header("굴착 · 곡괭이 규칙")]
    public string workName = "흙 파내기";
    [Tooltip("준비 전용 대상은 제외하고 일반 굴착 작업만 다시 생성합니다.")]
    public bool refill = true;

    public override ForestWorkTree.WorkKind Kind => ForestWorkTree.WorkKind.Digging;
    public override string ToolHint => "2 굴착장비 · 곡괭이";
    public override string GetDisplayName(ForestWorkTree target) => workName;
    public override bool CanUseTool(ForestGameSession game) => HasSelectedTool(game, 1);

    public override bool CanRenew(ForestWorkTree target)
    {
        return refill && !target.preparationOnly && base.CanRenew(target);
    }
}
