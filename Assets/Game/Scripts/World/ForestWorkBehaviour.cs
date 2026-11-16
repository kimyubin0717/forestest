using UnityEngine;

/// <summary>대상별 작업 규칙입니다. 진행도/보상은 ForestWorkTree가 공통 처리합니다.</summary>
[RequireComponent(typeof(ForestWorkTree))]
[DisallowMultipleComponent]
public abstract class ForestWorkBehaviour : MonoBehaviour
{
    public abstract ForestWorkTree.WorkKind Kind { get; }
    public abstract string ToolHint { get; }
    public abstract string GetDisplayName(ForestWorkTree target);
    public abstract bool CanUseTool(ForestGameSession game);

    public virtual bool CanRenew(ForestWorkTree target)
    {
        return !target.needsShovelPreparation && target.prerequisite == null;
    }

    public virtual void OnPrepared(ForestWorkTree target) { }
    public virtual void OnReset(ForestWorkTree target) { }

    public virtual string GetPreparationNextStep(ForestWorkTree target)
    {
        return "다음 작업을 시작할 수 있습니다";
    }

    public virtual void UpdateHitVisual(ForestWorkTree target, Vector3 originalScale, float remainingFlash)
    {
        if (!target.needsShovelPreparation && target.visual != null)
            PulseVisual(target.visual.transform, originalScale, remainingFlash);
    }

    protected static bool HasSelectedTool(ForestGameSession game, int slot)
    {
        return game != null && game.SelectedSlot == slot && game.HasTool(slot);
    }

    protected virtual void Reset()
    {
        var target = GetComponent<ForestWorkTree>();
        target.behaviour = this;
        target.kind = Kind;
    }

    internal static void PulseVisual(Transform visual, Vector3 originalScale, float remainingFlash)
    {
        visual.localScale = originalScale * (1f + Mathf.Sin(remainingFlash * 45f) * remainingFlash * .15f);
    }

    // 아직 마이그레이션하지 않은 기존 씬/생성 도구용 호환 규칙입니다.
    // 현재 씬의 실제 규칙은 대상별 컴포넌트에서 처리합니다.
    internal static string LegacyDisplayName(ForestWorkTree.WorkKind kind, bool completed)
    {
        switch (kind)
        {
            case ForestWorkTree.WorkKind.Ore: return "광석 채굴";
            case ForestWorkTree.WorkKind.Soil: return completed ? "농경지" : "평탄한 땅 · 괭이 작업";
            case ForestWorkTree.WorkKind.Carpentry: return "목재 조립";
            case ForestWorkTree.WorkKind.Digging: return "흙 파내기";
            default: return "나무 작업";
        }
    }

    internal static string LegacyToolHint(ForestWorkTree.WorkKind kind)
    {
        switch (kind)
        {
            case ForestWorkTree.WorkKind.Ore: return "2 곡괭이";
            case ForestWorkTree.WorkKind.Soil: return "3 괭이 · 농경지 만들기";
            case ForestWorkTree.WorkKind.Carpentry: return "3 작업도구 · 망치";
            case ForestWorkTree.WorkKind.Digging: return "2 굴착장비 · 곡괭이";
            default: return "1 도끼 / 개량 도끼";
        }
    }
}
