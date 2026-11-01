using UnityEngine;

public sealed class ForestControlsHUD : MonoBehaviour
{
    public ForestFirstPersonView view;
    public ForestFirstPersonTool tool;
    private GUIStyle text;
    private Font font;

    private void Awake() { font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 17); }
    private void OnDestroy() { if (font != null) Destroy(font); }
    private void OnGUI()
    {
        if (view == null || tool == null) return;
        if (text == null) text = new GUIStyle(GUI.skin.label) { font = font, fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        GUI.color = Color.white;
        GUI.Label(new Rect(Screen.width / 2f - 8f, Screen.height / 2f - 12f, 16f, 24f), "+", text);
        string prompt = !view.CursorCaptured ? "화면을 클릭하면 시점을 조작합니다" :
            tool.FocusedPickup != null ? "E · 도끼 획득 및 장착" :
            tool.OwnsAxe ? (tool.Equipped ? "E · 도끼 넣기" : "E · 도끼 장착") : "앞의 도끼를 바라보고 E를 누르세요";
        GUI.Box(new Rect(12f, Screen.height - 96f, Screen.width - 24f, 84f), GUIContent.none);
        GUI.Label(new Rect(20f, Screen.height - 94f, Screen.width - 40f, 30f), prompt, text);
        GUI.Label(new Rect(20f, Screen.height - 64f, Screen.width - 40f, 48f),
            "WASD 이동 · Shift 달리기 · Space 점프 · Esc 커서 해제\n마우스 이동: 시점 회전 + 장착한 도끼 휘두르기 · E 장착/넣기", text);
    }
}
