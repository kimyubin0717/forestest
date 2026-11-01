using UnityEngine;

/// <summary>벌목할 나무에 붙입니다. 껍질 충돌 범위를 넘는 타격 확대 효과를 사용하지 않습니다.</summary>
public sealed class ForestTreeWork : ForestWorkBehaviour
{
    [Header("나무 · 벌목 규칙")]
    public string workName = "나무 작업";
    [Tooltip("완료한 나무가 ForestWorkTree의 Renew Delay 후 다시 자라도록 합니다.")]
    public bool regrow = true;

    public override ForestWorkTree.WorkKind Kind => ForestWorkTree.WorkKind.Tree;
    public override string ToolHint => "1 도끼 / 6 개량 도끼";
    public override string GetDisplayName(ForestWorkTree target) => workName;

    public override bool CanUseTool(ForestGameSession game)
    {
        return HasSelectedTool(game, 0) || HasSelectedTool(game, 5);
    }

    public override bool CanRenew(ForestWorkTree target) => regrow && base.CanRenew(target);

    public override void UpdateHitVisual(ForestWorkTree target, Vector3 originalScale, float remainingFlash)
    {
        // 크기 효과는 보이는 껍질과 고정 Collider의 표면을 다르게 만들므로 사용하지 않습니다.
    }
}
