using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestHUD : MonoBehaviour
{
    public ForestGameUI ui;
    private string location;
    private string questNotice;
    private int questStep;
    private ForestSavePoint[] savePoints;
    private float locationUntil, questUntil;
    private void Reset() { ui = GetComponentInParent<ForestGameUI>(); }
    private void Awake() { savePoints = FindObjectsByType<ForestSavePoint>(FindObjectsSortMode.None); }
    public void ShowQuestComplete()
    {
        questUntil = Time.unscaledTime + 3; questNotice = ui.game.Notice;
        questStep = ui.game.story != null ? ui.game.story.Step : 0;
    }
    public void Render()
    {
        if (ui == null || ui.game == null) return;
        var game = ui.game;
        var matrix = GUI.matrix;
        ui.ScaleAt(942, 16);
        ui.Card(new Rect(722, 16, 220, 42), new Color(.96f, .973f, 1, .35f));
        ui.Text(734, 24, 196, 24, game.clock != null ? game.clock.DisplayTime : "숲의 하루", ui.Label(14, new Color(.212f, .267f, .412f)));
        GUI.matrix = matrix;
        ui.ScaleAt(942, 58);
        ui.Card(new Rect(722, 58, 220, 148), new Color(.96f, .973f, 1, .35f));
        ui.Text(734, 66, 196, 20, game.quests!=null?game.quests.TrackingTitle:game.story != null ? "봄 축제 · 주민들의 부탁" : "FOREST WORK / 숲의 일꾼", ui.Label(13, new Color(.212f, .267f, .412f)));
        ui.Text(734, 92, 196, 78, game.quests!=null?game.quests.Objective:game.story != null ? game.story.Objective : "보유 " + game.Money.ToString("N0") + "원\n남은 빚 " + game.Debt.ToString("N0") + "원", ui.Label(13, ui.White));
        ui.Text(734, 181, 196, 16, game.quests!=null?"J 기록 · M 지도":game.story != null ? "이야기 " + game.story.Step + "/" + game.story.chapters.Length : "M 지도 · I 가방 · E 대화", ui.Label(12, ui.White));
        GUI.matrix = matrix;
        if (game.expedition != null)
        {
            ui.WorldText(new Rect(16, 18, 430, 25), "보유 $" + game.Money.ToString("N0") + " · 빚 $" + game.Debt.ToString("N0"), 15);
            if (game.expedition.mine.Contains(game.player.transform.position)&&!System.Array.Exists(ForestVoxelWorld.For(game),w=>w.Contains(game.player.transform.position))) ui.WorldText(new Rect(16, 48, 430, 25), "깊이 " + game.expedition.mine.Depth.ToString("F1") + "m · Home 입구 귀환 · J 기록", 14);
            var camera = game.tool.viewCamera.transform;
            if (Physics.Raycast(camera.position, camera.forward, out var hit, 3.5f) && hit.collider.GetComponentInParent<ForestDigCell>() != null)
                ui.WorldText(new Rect(230, 320, 500, 25), hit.collider.GetComponentInParent<ForestDigCell>().Status, 16);
        }
        var portal=ForestMinePortal.Focused(game);if(portal!=null)ui.WorldText(new Rect(230,320,500,25),portal.Prompt,16);
        foreach(var world in ForestVoxelWorld.For(game))if(world.Contains(game.player.transform.position)){var p=world.transform.InverseTransformPoint(game.player.transform.position);ui.WorldText(new Rect(16,48,500,25),"깊이 "+world.DepthAt(game.player.transform.position).ToString("F1")+"m · Home 안전 귀환",14);}
        ui.Panel(new Rect(475, 270, 3, 1), Color.white); ui.Panel(new Rect(482, 270, 3, 1), Color.white);
        ui.Panel(new Rect(480, 266, 1, 3), Color.white); ui.Panel(new Rect(480, 273, 1, 3), Color.white);
        DrawToolPrompt();
        var npc = ForestNpc.Focused(game); var merchant = ForestMerchant.Focused(game);
        var point = ForestSavePoint.Focused(game); var door = ForestDoor.Focused(game);
        string prompt = point != null ? point.Prompt : door != null ? door.Prompt : npc != null ? "E · " + npc.displayName + "와 대화" : merchant != null ? "E · " + merchant.merchantName + "와 거래" : null;
        var mounted = ForestVehicle.Mounted(game); var vehicle = ForestVehicle.Focused(game); var record = ForestRecord.Focused(game);
        if (mounted != null) prompt = "E 하차 · WASD 주행 · " + mounted.Speed.ToString("F2") + "m/s";
        else if (prompt == null && record != null) prompt = record.Prompt;
        else if (prompt == null && vehicle != null) prompt = vehicle.Owned ? "E · " + vehicle.DisplayName + " 타기" : vehicle.DisplayName + " · 상점 구매 $" + vehicle.price.ToString("N0");
        if (prompt != null) ui.WorldText(new Rect(160, 410, 640, 30), prompt, 17);
        if (game.view != null && !game.view.CursorCaptured) ui.WorldText(new Rect(260, 210, 440, 30), "화면을 클릭하면 조작을 다시 시작합니다", 17);
        DrawLocation();
    }
    private void DrawToolPrompt()
    {
        var game = ui.game;
        if (ForestVehicle.Mounted(game) != null)
        {
            if (ForestVehicle.Mounted(game).kind == ForestVehicle.VehicleKind.Excavator) ui.WorldText(new Rect(160, 450, 640, 22), "좌클릭 버킷 굴착 · R/F 붐 · T/G 스틱 · Q/Z 회전대", 12);
            return;
        }
        if (game.tool == null || ForestSavePoint.Focused(game) != null || ForestDoor.Focused(game) != null) return;
        string prompt = game.tool.FocusedPickup != null ? "E · 도끼 챙기기" : game.tool.Equipped ?
            game.toolNames[game.SelectedSlot] + (game.SelectedSlot >= 6 ? " · 좌클릭 연속 굴착" : game.SelectedSlot == 1 ? " · 마우스 위로 준비 / 아래로 찍기" : " · 마우스로 휘두르기") :
            "좌클릭 왼손 펀치 · 우클릭 오른손 펀치" + (game.HasTool(game.SelectedSlot) ? " · E 도구 장착" : "");
        ui.WorldText(new Rect(200, 450, 560, 22), prompt, 12);
    }
    private void DrawLocation()
    {
        var game = ui.game;
        if (game.zones == null || game.player == null) return;
        string current = null;
        // 집 내부는 별도 작업 구역이 없어 기존 침대 위치로만 판별합니다.
        if (savePoints != null) foreach (var point in savePoints)
            if (point != null && point.kind == ForestSavePoint.SaveKind.Bed && Vector3.Distance(game.player.transform.position, point.transform.position) < 10) { current = "집"; break; }
        float nearest = float.MaxValue;
        if (current == null) foreach (var zone in game.zones)
        {
            if (zone == null) continue;
            float distance = Vector3.Distance(game.player.transform.position, zone.transform.position);
            if (distance < zone.radius && distance < nearest)
            {
                nearest = distance;
                current = zone.displayName.Contains("숲") ? "숲" : zone.displayName.Contains("광산") ? "광산" : zone.displayName.Contains("농장") ? "농장" : "마을 광장";
            }
        }
        if (current != location) { location = current; locationUntil = Time.unscaledTime + 10; }
        if (location == null || Time.unscaledTime >= locationUntil) return;
        var matrix = GUI.matrix; ui.ScaleAt(480, 16);
        ui.Card(new Rect(315, 16, 330, 32));
        ui.Text(327, 16, 306, 32, location, ui.Label(12, ui.Muted, TextAnchor.MiddleCenter));
        GUI.matrix = matrix;
    }
    public void RenderNotice()
    {
        if (ui == null || ui.game == null) return;
        if (ui.game.story != null && ui.game.story.Step < questStep) { questUntil = 0; questNotice = null; }
        if (Time.unscaledTime < questUntil)
        {
            var style = ui.Label(48, new Color(1, .945f, .788f), TextAnchor.MiddleCenter);
            style.font = ui.Serif; style.fontStyle = FontStyle.Bold;
            ui.Text(100, 224, 760, 92, "퀘스트 완료", style);
        }
        string notice = ui.game.Notice;
        if (ui.game.State == ForestGameSession.ScreenState.Success) return;
        if (string.IsNullOrEmpty(notice) || notice == questNotice || notice.Contains("선택") || notice.Contains("장착") || notice.Contains("획득") || notice.Contains("챙겼") || notice.Contains("퀘스트 수락") || notice.Contains("완료 · 아이템") || notice.StartsWith("유효 타격") || notice.Contains(" +")) return;
        var matrix = GUI.matrix;
        float y = ui.game.State == ForestGameSession.ScreenState.Shop || ui.game.State == ForestGameSession.ScreenState.Dialogue ? 505 : 378;
        ui.ScaleAt(480, y + 17);
        ui.Card(new Rect(245, y, 470, 34));
        ui.Text(257, y, 446, 34, notice, ui.Label(14, ui.Gold, TextAnchor.MiddleCenter));
        GUI.matrix = matrix;
    }
}
