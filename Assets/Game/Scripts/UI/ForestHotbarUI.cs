using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestHotbarUI : MonoBehaviour
{
    public ForestGameUI ui;
    private void Reset() { ui = GetComponentInParent<ForestGameUI>(); }
    public void Render()
    {
        if (ui == null || ui.game == null) return;
        var game = ui.game;
        var matrix = GUI.matrix;
        ui.ScaleAt(480, 540);
        int count = ForestPlayerInventory.EquipmentSlotCount;
        float x = 480 - (count * 73 - 5) * .5f;
        ui.Card(new Rect(x - 8, 466, count * 73 + 11, 68), ui.Ink, false);
        for (int i = 0; i < count; i++)
        {
            var rect = new Rect(x + i * 73, 474, 68, 52);
            int tool = game.inventory.EquipmentTool(i);
            bool selected = game.SelectedSlot == tool, owned = game.HasTool(tool);
            ui.Slot(rect, selected && owned);
            ui.Text(rect.x + 7, rect.y + 5, 14, 16, (i + 1).ToString(), ui.Label(12, selected ? ui.Gold : ui.Muted));
            if (owned) ToolIcon(new Rect(rect.x + 25, rect.y + 6, 24, 24), tool, selected ? ui.Gold : ui.Muted);
            else ui.Text(rect.x + 25, rect.y + 6, 24, 24, "—", ui.Label(16, ui.Muted, TextAnchor.MiddleCenter));
            ui.Text(rect.x + 6, rect.y + 33, 56, 14, owned ? game.toolNames[tool] : "비어 있음", ui.Label(10, ui.Muted, TextAnchor.MiddleCenter, false));
            if (game.view != null && !game.view.CursorCaptured && GUI.Button(rect, GUIContent.none, GUIStyle.none) && owned) game.SelectSlot(tool);
        }
        GUI.matrix = matrix;
    }
    private readonly Texture2D[] toolPictures = new Texture2D[ForestPlayerInventory.SlotCount];
    public void ToolIcon(Rect rect, int slot, Color color, Rect? clip = null)
    {
        if(slot<0||slot>=toolPictures.Length)return;
        if(toolPictures[slot]==null)toolPictures[slot]=Resources.Load<Texture2D>("UI/ToolIcons/Tool"+slot);
        if(toolPictures[slot]!=null){ui.ItemPicture(rect,toolPictures[slot],new Rect(0,0,1,1),clip);return;}
        if(slot<6)ui.Icon(rect,"tool-"+slot,color);
        else ui.Text(rect.x,rect.y,rect.width,rect.height,slot==ForestPlayerInventory.Chainsaw?"톱":slot==8?"물":slot==6?"T3":"T4",ui.Label(12,color,TextAnchor.MiddleCenter));
    }
}
