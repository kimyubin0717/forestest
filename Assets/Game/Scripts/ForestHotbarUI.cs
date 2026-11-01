using UnityEngine;

/// <summary>8개 도구 슬롯의 표시, 아이콘과 마우스 선택을 담당합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestHotbarUI : MonoBehaviour
{
    [Header("연결 · 드래그 앤 드롭")]
    [Tooltip("부모 Game Systems 또는 UI Root의 ForestGameUI를 넣으세요.")]
    public ForestGameUI ui;

    private void Reset() { ui = GetComponentInParent<ForestGameUI>(); }

    public void Render()
    {
        if (ui == null || ui.game == null) return;
        var game = ui.game;
        var barMatrix = GUI.matrix;
        ui.ScaleAt(480, 540);
        float x = 192;
        ui.Card(new Rect(x - 8, 472, 592, 60));
        for (int i = 0; i < 8; i++)
        {
            var rect = new Rect(x + i * 72, 478, 68, 48);
            bool selected = game.SelectedSlot == i;
            bool owned = game.HasTool(i);
            Color toolColor = owned ? ui.White : new Color(.38f, .46f, .39f);
            ui.Panel(rect, selected ? ui.Gold : ui.Edge);
            ui.Panel(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), selected ? new Color(.17f, .25f, .18f) : new Color(.07f, .12f, .10f));
            ui.Text(rect.x + 5, rect.y + 1, 16, 18, (i + 1).ToString(), ui.Label(12, selected ? ui.Gold : ui.Muted));
            if (game.toolModels[i] != null) ToolIcon(new Rect(rect.x + 26, rect.y + 3, 22, 22), i, selected && owned ? ui.Gold : toolColor);
            else ui.Text(rect.x + 25, rect.y + 3, 24, 22, "—", ui.Label(16, toolColor, TextAnchor.MiddleCenter));
            ui.Text(rect.x + 3, rect.y + 27, 62, 18, owned ? game.toolNames[i] : "비어 있음", ui.Label(11, toolColor, TextAnchor.MiddleCenter));
            if (selected && game.tool != null && game.tool.Equipped) ui.Panel(new Rect(rect.x + 21, rect.y - 4, 26, 2), ui.Gold);
            if (game.view != null && !game.view.CursorCaptured && GUI.Button(rect, GUIContent.none, GUIStyle.none)) game.SelectSlot(i);
        }
        GUI.matrix = barMatrix;
    }

    private void IconLine(Vector2 from, Vector2 to, Color color, float width = 2)
    {
        var matrix = GUI.matrix;
        Vector2 direction = to - from;
        GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(from.x, from.y, 0),
            Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg), Vector3.one);
        ui.Panel(new Rect(0, -width * .5f, direction.magnitude, width), color);
        GUI.matrix = matrix;
    }

    public void ToolIcon(Rect rect, int slot, Color color)
    {
        float x = rect.x, y = rect.y;
        IconLine(new Vector2(x + 11, y + 21), new Vector2(x + 11, y + 6), color);
        if (slot == 0 || slot == 5)
        {
            ui.Panel(new Rect(x + 10, y + 2, 8, 8), color);
            IconLine(new Vector2(x + 18, y + 2), new Vector2(x + 21, y + 5), color);
            IconLine(new Vector2(x + 21, y + 5), new Vector2(x + 18, y + 10), color);
            if (slot == 5) IconLine(new Vector2(x + 6, y + 4), new Vector2(x + 6, y + 9), ui.Gold, 1);
        }
        else if (slot == 1)
        {
            IconLine(new Vector2(x + 2, y + 9), new Vector2(x + 11, y + 4), color);
            IconLine(new Vector2(x + 11, y + 4), new Vector2(x + 21, y + 9), color);
        }
        else if (slot == 2)
        {
            IconLine(new Vector2(x + 5, y + 6), new Vector2(x + 18, y + 6), color);
            ui.Panel(new Rect(x + 2, y + 6, 5, 6), color);
        }
        else if (slot == 3) ui.Panel(new Rect(x + 4, y + 3, 15, 7), color);
        else if (slot == 4)
        {
            IconLine(new Vector2(x + 7, y + 1), new Vector2(x + 15, y + 1), color);
            IconLine(new Vector2(x + 7, y + 1), new Vector2(x + 11, y + 6), color, 1);
            IconLine(new Vector2(x + 15, y + 1), new Vector2(x + 11, y + 6), color, 1);
            ui.Panel(new Rect(x + 6, y + 14, 10, 5), color);
            IconLine(new Vector2(x + 6, y + 19), new Vector2(x + 11, y + 23), color);
            IconLine(new Vector2(x + 11, y + 23), new Vector2(x + 16, y + 19), color);
        }
    }
}
