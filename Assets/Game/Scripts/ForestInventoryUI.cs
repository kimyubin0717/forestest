using UnityEngine;

public sealed class ForestInventoryUI : MonoBehaviour
{
    public ForestGameUI ui;
    private int selected = -1;
    private void Update()
    {
        if (ui != null && ui.game != null && ui.game.State != ForestGameSession.ScreenState.Inventory) selected = -1;
    }

    public void Render()
    {
        if (ui == null || ui.game == null || ui.game.resources == null) return;
        var game = ui.game; var bag = game.resources;
        if (selected >= bag.slots.Length || selected >= 0 && bag.slots[selected] == null) selected = -1;
        ui.Card(new Rect(34, 24, 892, 470));
        ui.Text(58, 39, 560, 22, "FIELD JOURNAL  /  나의 작업 가방", ui.Small);
        ui.Text(58, 65, 500, 42, "챙기고, 나가고, 만들어 보세요", ui.Label(27, ui.White));
        if (ui.Button(805, 48, 95, 35, "닫기 · I")) { selected = -1; game.Resume(); return; }
        ui.Panel(new Rect(252, 119, 1, 345), ui.Edge);
        ui.Panel(new Rect(651, 119, 1, 345), ui.Edge);

        ui.Text(58, 119, 170, 26, "숲의 일꾼", ui.Label(20, ui.Gold));
        ui.Text(58, 150, 170, 42, "작업 " + game.CompletedJobs + "회 완료\n보유 $" + game.Money.ToString("N0"), ui.Small);
        ui.Text(58, 204, 170, 22, "장비 · 1~8", ui.Small);
        for (int i = 0; i < 8; i++)
        {
            bool owned = game.HasTool(i);
            var r = new Rect(58 + i % 2 * 91, 238 + i / 2 * 49, 83, 42);
            ui.Panel(r, owned && game.SelectedSlot == i ? ui.Gold : ui.Edge);
            ui.Panel(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), ui.Ink);
            ui.Text(r.x + 5, r.y + 3, 15, 15, (i + 1).ToString(), ui.Small);
            if (owned && ui.hotbar != null) ui.hotbar.ToolIcon(new Rect(r.x + 25, r.y + 3, 22, 22), i, ui.Gold);
            ui.Text(r.x + 2, r.y + 24, 79, 16, owned ? game.toolNames[i] : "비어 있음", ui.Label(10, owned ? ui.White : ui.Muted, TextAnchor.MiddleCenter));
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && owned) game.SelectSlot(i);
        }
        int used = 0;
        foreach (var s in bag.slots) if (s != null && s.count > 0) used++;
        ui.Text(274, 117, 220, 26, "수집한 자원", ui.Label(18, ui.White));
        ui.Text(517, 117, 112, 26, used + " / 36 칸", ui.Label(13, ui.Gold, TextAnchor.MiddleRight));
        for (int i = 0; i < bag.slots.Length; i++)
        {
            var r = new Rect(274 + i % 6 * 59, 154 + i / 6 * 49, 55, 45);
            var stack = bag.slots[i]; bool hover = r.Contains(Event.current.mousePosition);
            ui.Panel(r, selected == i ? ui.Gold : hover ? ui.Muted : ui.Edge);
            ui.Panel(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), new Color(.085f, .14f, .12f));
            if (stack != null)
            {
                ui.ResourceIcon(new Rect(r.x + 17, r.y + 4, 22, 22), stack.item);
                ui.Text(r.x + 2, r.y + 27, 36, 16, ForestResourceInventory.Name(stack.item), ui.Label(10, ui.White));
                ui.Text(r.x + 32, r.y + 27, 20, 16, stack.count.ToString(), ui.Label(11, ui.Gold, TextAnchor.MiddleRight));
            }
            if (Event.current.type != EventType.MouseDown || !hover || Event.current.button > 1) continue;
            if (Event.current.button == 1 && stack != null)
            {
                ForestResourcePickup.Spawn(game, stack.item, 1, game.player.transform.position + game.player.transform.forward * 1.8f);
                stack.count--; if (stack.count == 0) { bag.slots[i] = null; if (selected == i) selected = -1; }
            }
            else if (Event.current.button == 0)
            {
                if (selected < 0) { if (stack != null) selected = i; }
                else { bag.Move(selected, i); selected = -1; }
            }
            Event.current.Use();
        }
        ui.Text(674, 119, 220, 24, "자원 정보", ui.Small);
        var item = selected >= 0 ? bag.slots[selected] : null;
        if (item != null)
        {
            ui.ResourceIcon(new Rect(741, 164, 76, 76), item.item);
            ui.Text(674, 252, 220, 34, ForestResourceInventory.Name(item.item), ui.Label(27, ui.White, TextAnchor.MiddleCenter));
            ui.Text(674, 292, 220, 28, "보유 " + bag.Count(item.item) + "개  ·  선택 " + item.count + "개", ui.Label(13, ui.Gold, TextAnchor.MiddleCenter));
            ui.Text(674, 342, 220, 80, "다른 칸을 누르면 이동합니다.\n같은 자원은 최대 64개까지 합쳐집니다.\n우클릭하면 한 개를 내려놓습니다.", ui.Small);
        }
        else
        {
            ui.Text(686, 177, 196, 85, "오늘의 수확을\n차곡차곡", ui.Label(28, ui.Gold, TextAnchor.MiddleCenter));
            ui.Text(674, 297, 220, 93, "자원을 선택하면 정보를 볼 수 있어요.\n\n가방이 가득 차면 남은 자원은 바닥에 유지됩니다.", ui.Small);
        }
        ui.Text(274, 454, 360, 20, "좌클릭 선택 · 다른 칸으로 이동 · 우클릭 1개 내려놓기", ui.Label(11, ui.Muted));
    }
}
