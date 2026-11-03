using UnityEngine;

/// <summary>게임 중 금액, 작업 대상, 도구 안내, 현재 지역과 임시 알림을 표시합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestHUD : MonoBehaviour
{
    [Header("연결 · 드래그 앤 드롭")]
    [Tooltip("부모 Game Systems 또는 UI Root의 ForestGameUI를 넣으세요.")]
    public ForestGameUI ui;

    private void Reset() { ui = GetComponentInParent<ForestGameUI>(); }

    public void Render()
    {
        if (ui == null || ui.game == null) return;
        var game = ui.game;
        var hudMatrix = GUI.matrix;
        ui.ScaleAt(0, 0);
        ui.Card(new Rect(18, 16, 235, 119));
        ui.Text(34, 25, 202, 20, "FOREST WORK  /  숲의 일꾼", ui.Label(12, ui.Gold));
        ui.Text(34, 54, 100, 20, "보유 금액", ui.Small);
        ui.Text(138, 54, 100, 20, "남은 빚", ui.Small);
        ui.Text(34, 76, 101, 29, "$" + game.Money.ToString("N0"), ui.Label(22, ui.White));
        ui.Text(138, 76, 100, 29, "$" + game.Debt.ToString("N0"), ui.Label(22, ui.Gold));
        ui.Panel(new Rect(34, 115, 202, 4), ui.Edge);
        ui.Panel(new Rect(34, 115, 202 * Mathf.Clamp01(1f - (float)game.Debt / Mathf.Max(1, game.initialDebt)), 4), ui.Gold);
        GUI.matrix = hudMatrix;
        ui.ScaleAt(960, 0);
        ui.Card(new Rect(690, 16, 252, 87));
        ui.Text(706, 25, 220, 30, game.clock != null ? game.clock.DisplayTime : "숲의 하루", ui.Label(17, ui.Gold));
        ui.Text(706, 60, 220, 25, "I 가방 · E 상호작용 · Esc 휴식", ui.Label(12, ui.Muted));
        GUI.matrix = hudMatrix;
        ui.Panel(new Rect(475, 270, 3, 1), ui.White);
        ui.Panel(new Rect(482, 270, 3, 1), ui.White);
        ui.Panel(new Rect(480, 266, 1, 3), ui.White);
        ui.Panel(new Rect(480, 273, 1, 3), ui.White);
        DrawToolPrompt();
        var npc = ForestNpc.Focused(game);
        var merchant=ForestMerchant.Focused(game);
        if (npc != null) ui.Text(230, 410, 500, 30, "E · " + npc.displayName + "와 대화" + (npc.checkpoint ? " / 진행 저장" : ""), ui.Label(17, ui.Gold, TextAnchor.MiddleCenter));
        else if(merchant!=null)ui.Text(280,410,400,30,"E · "+merchant.merchantName+"와 거래",ui.Label(17,ui.Gold,TextAnchor.MiddleCenter));
        DrawFocusedWork();
        if (game.view != null && !game.view.CursorCaptured)
            ui.Text(260, 210, 440, 30, "화면을 클릭하면 조작을 다시 시작합니다", ui.Body);
        DrawLocation();
    }

    private void DrawToolPrompt()
    {
        var game = ui.game;
        if (game.tool == null) return;
        string prompt = game.tool.FocusedPickup != null ? "E · 도끼 챙기기" : game.tool.Equipped ?
            game.toolNames[game.SelectedSlot] + (game.SelectedSlot == 1 ? " · 마우스 위로 준비 / 아래로 찍기" : " · 마우스로 휘두르기") :
            game.HasTool(game.SelectedSlot) ? "E 장착 · 1~8 도구 선택" : game.tool.OwnsAxe ?
            "1~8 보유 도구 선택 · I 가방" : "도끼를 E로 챙기세요 · 도구 구매는 집 옆 상인";
        ui.Text(200, 450, 560, 22, prompt, ui.Label(12, ui.White, TextAnchor.MiddleCenter));
    }

    private void DrawFocusedWork()
    {
        var tool = ui.game.tool;
        if (tool == null || tool.viewCamera == null) return;
        var cameraTransform = tool.viewCamera.transform;
        if (!Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers)) return;
        var work = hit.collider.GetComponentInParent<ForestWorkTree>();
        if (work == null || work.Completed) return;
        var progressMatrix = GUI.matrix;
        ui.ScaleAt(480, 307);
        ui.Card(new Rect(304, 293, 352, 77));
        ui.Text(318, 299, 262, 24, work.DisplayName, ui.Label(15, ui.White));
        ui.Text(584, 299, 58, 24, work.Progress + " / " + work.requiredHits, ui.Label(13, ui.Gold, TextAnchor.MiddleRight));
        ui.Text(318, 324, 324, 22, work.RequiredTool, ui.Label(12, work.CanUseSelectedTool ? ui.Gold : ui.Muted));
        ui.Panel(new Rect(318, 353, 324, 4), ui.Edge); ui.Panel(new Rect(318, 353, 324 * work.Fraction, 4), ui.Gold);
        GUI.matrix = progressMatrix;
    }

    private void DrawLocation()
    {
        var game = ui.game;
        if (game.zones == null || game.player == null) return;
        ForestWorkZone current = null;
        float nearest = float.MaxValue;
        foreach (var zone in game.zones)
        {
            if (zone == null) continue;
            float distance = Vector3.Distance(game.player.transform.position, zone.transform.position);
            if (distance < zone.radius && distance < nearest) { current = zone; nearest = distance; }
        }
        string location = current != null ? current.displayName + " · " + current.toolHint : "흙길 · 갈림길 표지판을 따라 이동하세요";
        var locationMatrix = GUI.matrix;
        ui.ScaleAt(480, 24);
        ui.Card(new Rect(315, 16, 330, 32));
        ui.Text(327, 16, 306, 32, location, ui.Label(12, current != null ? current.color : ui.Muted, TextAnchor.MiddleCenter));
        GUI.matrix = locationMatrix;
    }

    public void RenderNotice()
    {
        if (ui == null || ui.game == null || string.IsNullOrEmpty(ui.game.Notice)) return;
        var noticeMatrix = GUI.matrix;
        float y = ui.game.State == ForestGameSession.ScreenState.Shop || ui.game.State == ForestGameSession.ScreenState.Dialogue ? 505 : 378;
        ui.ScaleAt(480, y + 17);
        ui.Card(new Rect(245, y, 470, 34));
        ui.Text(257, y, 446, 34, ui.game.Notice, ui.Label(14, ui.Gold, TextAnchor.MiddleCenter));
        GUI.matrix = noticeMatrix;
    }
}
