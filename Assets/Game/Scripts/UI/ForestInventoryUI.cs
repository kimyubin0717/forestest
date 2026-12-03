using UnityEngine;

public sealed class ForestInventoryUI : MonoBehaviour
{
    public ForestGameUI ui;
    private int selected = -1;
    private bool toolsTab;
    private Vector2 toolScroll;
    private void Update()
    {
        if (ui != null && ui.game != null && ui.game.State != ForestGameSession.ScreenState.Inventory) selected = -1;
    }
    public bool DropOne(int slot)
    {
        var game = ui != null ? ui.game : null;
        if (game == null || game.State != ForestGameSession.ScreenState.Inventory || game.player == null ||
            game.resources == null || slot < 0 || slot >= game.resources.slots.Length) return false;
        var stack = game.resources.slots[slot];
        if (stack == null || stack.count <= 0 || !ForestResourceInventory.IsValid(stack.item)) return false;
        var origin = game.player.transform.position + Vector3.up * .4f;
        var forward = game.player.transform.forward;
        if (Physics.CheckSphere(origin, .22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            Physics.SphereCast(origin, .22f, forward, out _, 1.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            !Physics.Raycast(origin + forward * 1.8f + Vector3.up * .6f, Vector3.down, out var ground, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || ground.normal.y < .65f)
        { game.Notify("내려놓을 빈 바닥이 없습니다. 조금 이동한 뒤 다시 시도하세요."); return false; }
        var floor = ground.point + Vector3.up * .08f;
        if (Physics.CheckSphere(floor + Vector3.up * .2f, .22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        { game.Notify("내려놓을 공간이 부족합니다."); return false; }
        ForestResourcePickup.Spawn(game, stack.item, 1, floor);
        stack.count--;
        if (stack.count == 0) { game.resources.slots[slot] = null; if (selected == slot) selected = -1; }
        return true;
    }
    public void Render()
    {
        if (ui == null || ui.game == null || ui.game.resources == null) return;
        var game = ui.game; var bag = game.resources;
        if (selected >= bag.slots.Length || selected >= 0 && bag.slots[selected] == null) selected = -1;
        ui.Card(new Rect(140, 42, 680, 456));
        ui.Text(167, 69, 120, 35, "가방", ui.Label(24, ui.White));
        if(ui.Button(299,72,100,30,"자원",true,!toolsTab))toolsTab=false;
        if(ui.Button(407,72,100,30,"도구",true,toolsTab))toolsTab=true;
        if (ui.Button(698, 69, 95, 35, "닫기 · I")) { selected = -1; game.Resume(); return; }
        ui.Text(167, 121, 104, 20, "장비", ui.Label(13, ui.Muted));
        int tools = ForestPlayerInventory.EquipmentSlotCount;
        for (int i = 0; i < tools; i++)
        {
            int tool = game.inventory.EquipmentTool(i);
            bool owned = game.HasTool(tool);
            var rect = new Rect(167, 150 + i * 66, 104, 58);
            ui.Slot(rect, owned && game.SelectedSlot == tool);
            ui.Text(rect.x + 9, rect.y + 6, 20, 18, (i + 1).ToString(), ui.Label(12, ui.Muted));
            if (owned && ui.hotbar != null) ui.hotbar.ToolIcon(new Rect(rect.x + 39, rect.y + 6, 24, 24), tool, ui.Gold);
            else ui.Text(rect.x + 39, rect.y + 6, 24, 24, "—", ui.Label(16, ui.Muted, TextAnchor.MiddleCenter));
            ui.Text(rect.x + 3, rect.y + 36, 98, 17, owned ? game.toolNames[tool] : "비어 있음", ui.Label(11, ui.Muted, TextAnchor.MiddleCenter));
            GUI.Label(rect, new GUIContent("", "좌클릭 장착 · 우클릭 도구 선택"), GUIStyle.none);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && rect.Contains(Event.current.mousePosition))
            { int next=game.inventory.NextEquipmentTool(i);game.inventory.AssignEquipment(i,next);game.SelectSlot(next); Event.current.Use(); }
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && owned) game.SelectSlot(tool);
        }
        ui.Text(167, 346, 120, 18, "우클릭 · 도구 전환", ui.Label(10, ui.Muted));
        ui.Text(167, 367, 120, 20, "탈것 · X 호출", ui.Label(13, ui.Muted));
        var expedition = game.expedition;
        var vehicleRect = new Rect(167, 394, 104, 60);
        ui.Slot(vehicleRect, expedition != null && expedition.SelectedVehicle != null);
        ui.Text(170, 394, 98, 60, expedition?.SelectedVehicle != null ? expedition.SelectedVehicle.DisplayName : "미보유", ui.Label(11, ui.Gold, TextAnchor.MiddleCenter));
        if (expedition != null && GUI.Button(vehicleRect, GUIContent.none, GUIStyle.none))
        {
            var owned = System.Array.FindAll(expedition.vehicles, v => v.Owned);
            if (owned.Length > 0) expedition.SelectVehicle(owned[(System.Array.IndexOf(owned, expedition.SelectedVehicle) + 1) % owned.Length].vehicleId);
        }
        ui.Text(167, 459, 126, 18, "클릭 · 보유 탈것 전환", ui.Label(10, ui.Muted));
        if(toolsTab){DrawTools();return;}
        const float width = 75.6667f;
        for (int i = 0; i < bag.slots.Length; i++)
        {
            var rect = new Rect(299 + i % 6 * (width + 8), 121 + i / 6 * 58, width, 50);
            var stack = bag.slots[i]; bool hover = rect.Contains(Event.current.mousePosition);
            ui.Slot(rect, selected == i, hover);
            if (stack != null)
            {
                ui.ResourceIcon(new Rect(rect.center.x - 12, rect.y + 4, 24, 24), stack.item);
                ui.Text(rect.x + 5, rect.y + 31, width - 25, 14, ForestResourceInventory.Name(stack.item), ui.Label(10, ui.White));
                ui.Text(rect.x + width - 24, rect.y + 31, 19, 14, stack.count.ToString(), ui.Label(10, ui.Gold, TextAnchor.MiddleRight));
                GUI.Label(rect, new GUIContent("", ForestResourceInventory.Name(stack.item) + " " + stack.count + "개 · 우클릭 1개 내려놓기"), GUIStyle.none);
            }
            if (Event.current.type != EventType.MouseDown || !hover || Event.current.button > 1) continue;
            if (Event.current.button == 1 && stack != null)
            {
                DropOne(i);
            }
            else if (Event.current.button == 0)
            {
                if (selected < 0) { if (stack != null) selected = i; }
                else { bag.Move(selected, i); selected = -1; }
            }
            Event.current.Use();
        }
    }
    private void DrawTools()
    {
        var game=ui.game;
        ui.Text(299,117,490,26,"보유 도구 · 원하는 번호에 배치하거나 가방에 보관하세요",ui.Label(12,ui.Muted));
        toolScroll=GUI.BeginScrollView(new Rect(299,150,494,322),toolScroll,new Rect(0,0,472,8*68));
        int row=0;
        for(int id=0;id<ForestPlayerInventory.SlotCount;id++)
        {
            if(!game.HasTool(id))continue;
            float y=row++*68;
            ui.Slot(new Rect(0,y,52,56),game.SelectedSlot==id&&game.tool.Equipped);
            ui.hotbar?.ToolIcon(new Rect(3,y+4,46,46),id,ui.Gold);
            ui.Text(62,y+2,215,24,game.toolNames[id],ui.Label(15,ui.White));
            int assigned=System.Array.IndexOf(game.inventory.CaptureEquipment(),id);
            ui.Text(62,y+29,210,20,assigned<0?"가방에 보관 중":(assigned+1)+"번 도구칸",ui.Label(11,ui.Muted));
            for(int slot=0;slot<3;slot++)
                if(ui.Button(280+slot*39,y+3,34,30,(slot+1).ToString(),true,assigned==slot))game.inventory.AssignEquipment(slot,id);
            if(ui.Button(280,y+36,112,25,"가방에 보관"))game.inventory.StoreTool(id);
            if(ui.Button(400,y+3,65,58,"장착"))game.SelectSlot(id);
        }
        GUI.EndScrollView();
    }

}
