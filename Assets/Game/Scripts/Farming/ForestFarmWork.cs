using UnityEngine;

/// <summary>밭에 붙입니다. 곡괭이으로 준비한 얕은 땅을 괭이로 경작하고 그 상태를 유지합니다.</summary>
public sealed class ForestFarmWork : ForestWorkBehaviour
{
    [Header("밭 · 경작 규칙")]
    public string workName = "평탄한 땅 · 괭이 작업";
    public string cultivatedName = "농경지";

    public override ForestWorkTree.WorkKind Kind => ForestWorkTree.WorkKind.Soil;
    public override string ToolHint => "3 괭이 · 농경지 만들기";
    public override string GetDisplayName(ForestWorkTree target) => target.Completed ? cultivatedName : workName;
    public override bool CanUseTool(ForestGameSession game) => HasSelectedTool(game, 2);

    public override void OnPrepared(ForestWorkTree target)
    {
        if (!target.preparationOnly) ResizeSoilCollider(target, true);
    }

    public override void OnReset(ForestWorkTree target)
    {
        if (target.needsShovelPreparation && !target.preparationOnly) ResizeSoilCollider(target, false);
    }

    public override string GetPreparationNextStep(ForestWorkTree target)
    {
        return target.preparationOnly ? "다음 작업을 시작할 수 있습니다" : "이제 3번 괭이로 농경지를 만드세요";
    }

    internal static void ResizeSoilCollider(ForestWorkTree target, bool prepared)
    {
        var box = target.workCollider as BoxCollider;
        if (box == null) return;
        box.center = prepared ? new Vector3(0f, .08f, 0f) : new Vector3(0f, .3f, 0f);
        box.size = prepared ? new Vector3(2f, .16f, 2f) : new Vector3(2f, .6f, 2f);
    }
}
