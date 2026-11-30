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
        ForestSounds.Play(ForestSoundId.QuestComplete);
        questUntil = Time.unscaledTime + 3; questNotice = ui.game.Notice;
        questStep = ui.game.story != null ? ui.game.story.Step : 0;
    }
    public void Render()
    {
        if (ui == null || ui.game == null) return;
        var game = ui.game;
        var matrix = GUI.matrix;
        ui.ScaleAt(942, 16);
        ui.Card(new Rect(722, 16, 220, 42), ui.HudCard);
        ui.Text(734, 24, 196, 24, game.clock != null ? game.clock.DisplayTime : "숲의 하루", ui.Label(14, ui.White));
        GUI.matrix = matrix;
        ui.ScaleAt(942, 58);
        ui.Card(new Rect(722, 58, 220, 124), ui.HudCard);
        ui.Text(734, 66, 196, 20, game.quests!=null?game.quests.TrackingTitle:game.story != null ? "봄 축제 · 주민들의 부탁" : "FOREST WORK / 숲의 일꾼", ui.Label(13, ui.Gold));
        ui.Text(734, 92, 196, 78, game.quests!=null?game.quests.Objective.Replace("E ",""):game.story != null ? game.story.Objective : "보유 " + game.Money.ToString("N0") + "원\n남은 빚 " + game.Debt.ToString("N0") + "원", ui.Label(13, ui.White));
        GUI.matrix = matrix;
        if (game.expedition != null)
        {
            ui.WorldText(new Rect(16, 18, 430, 25), "보유 $" + game.Money.ToString("N0") + " · 빚 $" + game.Debt.ToString("N0"), 15);
            if (game.expedition.mine.Contains(game.player.transform.position)&&!System.Array.Exists(ForestVoxelWorld.For(game),w=>w.Contains(game.player.transform.position))) ui.WorldText(new Rect(16, 48, 430, 25), "깊이 " + game.expedition.mine.Depth.ToString("F1") + "m", 14);
            var camera = game.tool.viewCamera.transform;
            if (Physics.Raycast(camera.position, camera.forward, out var hit, 3.5f) && hit.collider.GetComponentInParent<ForestDigCell>() != null)
                ui.WorldText(new Rect(230, 320, 500, 25), hit.collider.GetComponentInParent<ForestDigCell>().Status, 16);
        }
        var portal=ForestMinePortal.Focused(game);if(portal!=null)ui.WorldText(new Rect(230,320,500,25),portal.Prompt.Replace("E · ",""),16);
        foreach(var world in ForestVoxelWorld.For(game))if(world.Contains(game.player.transform.position)){var p=world.transform.InverseTransformPoint(game.player.transform.position);var sections=world.GetComponent<ForestMineSections>();string tidy=sections!=null&&sections.Progress(game.player.transform.position,out float share,out string label)?" · 구역 "+label+" 정리 "+Mathf.FloorToInt(Mathf.Min(1,share/ForestMineSections.ClearShare)*100)+"%":"";
            ui.WorldText(new Rect(16,48,640,25),"깊이 "+world.DepthAt(game.player.transform.position).ToString("F1")+"m"+tidy,14);}
        if (game.expedition != null && game.expedition.mine.Contains(game.player.transform.position))
        {
            int next = !game.HasTool(6) ? 6 : !game.HasTool(7) ? 7 : -1;
            string upgrade = next >= 0 ? "다음 · " + game.toolNames[next] + " $" + game.prices[next].ToString("N0") + " · 보유 $" + game.Money.ToString("N0") : "다음 · 굴착기 준비 · 단과 탐사 이야기";
            ui.WorldText(new Rect(16,76,660,24),upgrade,12);
        }
        ui.Panel(new Rect(475, 270, 3, 1), Color.white); ui.Panel(new Rect(482, 270, 3, 1), Color.white);
        ui.Panel(new Rect(480, 266, 1, 3), Color.white); ui.Panel(new Rect(480, 273, 1, 3), Color.white);
        if (game.tool != null && game.tool.viewCamera != null && ForestVehicle.Mounted(game) == null &&
            Physics.Raycast(game.tool.viewCamera.transform.position, game.tool.viewCamera.transform.forward, out var oreHit, 2.7f))
        {
            var ore = oreHit.collider.GetComponentInParent<ForestVoxelOre>();
            if (ore != null && ore.world != null && ore.world.game == game)
                ui.WorldText(new Rect(160, 320, 640, 25), ore.world.OreStatus(ore.id, ForestDigCell.HeldTier(game)), 15);
        }
        var npc = ForestNpc.Focused(game); var merchant = ForestMerchant.Focused(game);
        var point = ForestSavePoint.Focused(game); var door = ForestDoor.Focused(game);
        string prompt = point != null ? point.Prompt : door != null ? door.Prompt : npc != null ? "E · " + npc.displayName + "와 대화" : merchant != null ? "E · " + merchant.merchantName + "와 거래" : null;
        var mounted = ForestVehicle.Mounted(game); var vehicle = ForestVehicle.Focused(game); var record = ForestRecord.Focused(game);
        if (mounted != null) prompt = mounted.DisplayName;
        else if (prompt == null && record != null) prompt = record.Prompt;
        else if (prompt == null && vehicle != null) prompt = vehicle.Owned ? "E · " + vehicle.DisplayName + " 타기" : vehicle.DisplayName + " · 상점 구매 $" + vehicle.price.ToString("N0");
        if (prompt != null) ui.WorldText(new Rect(160, 410, 640, 30), prompt.Replace("E · ",""), 17);
        if (game.view != null && !game.view.CursorCaptured) ui.WorldText(new Rect(260, 210, 440, 30), "화면을 클릭하면 조작을 다시 시작합니다", 17);
        if(game.resources!=null&&game.resources.RecentAmount>0&&Time.unscaledTime<game.resources.RecentUntil)
            ui.WorldText(new Rect(280,365,400,25),ForestResourceInventory.Name(game.resources.RecentItem)+" +"+game.resources.RecentAmount,14);
        DrawLocation();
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
    public static Rect NoticeRect(ForestGameSession.ScreenState state)
    {
        // 대화 중에는 얼굴(화면 위 30%)과 대화창(아래 35%) 사이, 대화창 바로 위에 띄운다.
        if(state==ForestGameSession.ScreenState.Dialogue)return new Rect(180,ForestMenuUI.DialogueTop-50,600,42);
        if(state==ForestGameSession.ScreenState.Playing)return new Rect(245,80,470,56);
        return new Rect(120,486,720,42);
    }
    public void RenderNotice()
    {
        if (ui == null || ui.game == null) return;
        var game=ui.game;
        if(game.State==ForestGameSession.ScreenState.Narrative||game.State==ForestGameSession.ScreenState.Sleeping||game.State==ForestGameSession.ScreenState.Success)return;
        if (game.story != null && game.story.Step < questStep) { questUntil = 0; questNotice = null; }
        string notice=game.Notice;
        bool controls=game.IsPlaying&&game.quests!=null&&game.quests.NeedsControlsHelp;
        if(controls)notice="Esc를 눌러 메뉴에서 조작법을 확인해 보세요";
        bool completed=Time.unscaledTime<questUntil;
        if(controls)completed=false;
        else if(completed)notice="퀘스트 완료";
        else if (string.IsNullOrEmpty(notice) || notice == questNotice || notice.Contains("선택") || notice.Contains("장착") || notice.Contains("획득") || notice.Contains("챙겼") || notice.Contains("퀘스트 수락") || notice.Contains("완료 · 아이템") || notice.StartsWith("유효 타격") || notice.Contains(" +")) return;
        var matrix=GUI.matrix;var rect=NoticeRect(game.State);
        ui.ScaleAt(rect.center.x,rect.center.y);
        ui.Card(rect);
        ui.Text(rect.x+12,rect.y+4,rect.width-24,rect.height-8,notice,ui.Label(completed?19:14,ui.Gold,TextAnchor.MiddleCenter));
        GUI.matrix=matrix;
    }
}
