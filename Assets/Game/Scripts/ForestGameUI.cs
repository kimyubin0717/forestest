using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>UI의 공통 모양과 그리는 순서만 관리합니다. 각 화면의 내용은 자식 UI가 담당합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestGameUI : MonoBehaviour
{
    [Header("게임 연결 · 드래그 앤 드롭")]
    [Tooltip("Hierarchy의 Game Systems에서 ForestGameSession이 붙은 오브젝트를 넣으세요.")]
    public ForestGameSession game;

    [Header("화면별 UI 연결 · 자식 오브젝트를 드래그")]
    [Tooltip("HUD 자식의 ForestHUD 컴포넌트를 넣으세요. 금액, 작업 대상, 지역, 알림을 표시합니다.")]
    public ForestHUD hud;
    [Tooltip("Hotbar 자식의 ForestHotbarUI 컴포넌트를 넣으세요.")]
    public ForestHotbarUI hotbar;
    [Tooltip("Shop 자식의 ForestShopUI 컴포넌트를 넣으세요.")]
    public ForestShopUI shop;
    [Tooltip("Menus 자식의 ForestMenuUI 컴포넌트를 넣으세요.")]
    public ForestMenuUI menu;
    public ForestInventoryUI inventoryPanel;

    [Header("화면 표시")]
    [Range(.6f, 1f)] public float uiScale = .78f;

    public Color Ink { get; } = new Color(.06f, .10f, .09f, .94f);
    public Color Gold { get; } = new Color(.94f, .73f, .32f);
    public Color White { get; } = new Color(.94f, .95f, .88f);
    public Color Muted { get; } = new Color(.64f, .72f, .65f);
    public Color Edge { get; } = new Color(.31f, .40f, .32f, .8f);
    public GUIStyle Small { get; private set; }
    public GUIStyle Body { get; private set; }
    public GUIStyle Title { get; private set; }
    public GUIStyle Number { get; private set; }

    private Font font;
    private GUIStyle button, roundStyle;
    private Texture2D buttonNormal, buttonHover, rounded;
    private readonly Dictionary<LabelKey, GUIStyle> labelStyles = new Dictionary<LabelKey, GUIStyle>();

    private struct LabelKey : IEquatable<LabelKey>
    {
        public int size;
        public Color color;
        public TextAnchor alignment;
        public bool Equals(LabelKey other) => size == other.size && color.Equals(other.color) && alignment == other.alignment;
        public override bool Equals(object value) => value is LabelKey && Equals((LabelKey)value);
        public override int GetHashCode() => size * 397 ^ color.GetHashCode() ^ (int)alignment;
    }

    private void Awake()
    {
        font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 24);
        ResolvePanels();
    }

    private void Reset() { ResolvePanels(); }

    // Inspector에서 연결한 참조를 우선 사용하고, 비어 있는 참조만 같은 계층에서 찾습니다.
    public void ResolvePanels()
    {
        if (game == null) game = GetComponentInParent<ForestGameSession>();
        if (hud == null) hud = GetComponentInChildren<ForestHUD>(true);
        if (hotbar == null) hotbar = GetComponentInChildren<ForestHotbarUI>(true);
        if (shop == null) shop = GetComponentInChildren<ForestShopUI>(true);
        if (menu == null) menu = GetComponentInChildren<ForestMenuUI>(true);
        if (inventoryPanel == null) inventoryPanel = GetComponentInChildren<ForestInventoryUI>(true);
        if (inventoryPanel != null) inventoryPanel.ui=this;
        if (hud != null && hud.ui == null) hud.ui = this;
        if (hotbar != null && hotbar.ui == null) hotbar.ui = this;
        if (shop != null && shop.ui == null) shop.ui = this;
        if (menu != null && menu.ui == null) menu.ui = this;
    }

    private void OnGUI()
    {
        if (game == null) return;
        EnsureStyles();
        var oldMatrix = GUI.matrix;
        var oldColor = GUI.color;
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960 * scale) * .5f, (Screen.height - 540 * scale) * .5f, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        if (game.IsPlaying)
        {
            if (hud != null && hud.isActiveAndEnabled) hud.Render();
        }
        else
        {
            float padX = (Screen.width / scale - 960) * .5f, padY = (Screen.height / scale - 540) * .5f;
            Panel(new Rect(-padX, -padY, 960 + padX * 2, 540 + padY * 2), new Color(.025f, .06f, .045f, .82f));
            var menuMatrix = GUI.matrix;
            ScaleAt(480, 270);
            if(game.State==ForestGameSession.ScreenState.Inventory)
            {
                if(inventoryPanel!=null)inventoryPanel.Render();
            }
            else if (game.State == ForestGameSession.ScreenState.Shop)
            {
                if (shop != null && shop.isActiveAndEnabled) shop.Render();
            }
            else if (menu != null && menu.isActiveAndEnabled) menu.Render();
            GUI.matrix = menuMatrix;
        }
        if (game.IsPlaying && hotbar != null && hotbar.isActiveAndEnabled) hotbar.Render();
        if (hud != null && hud.isActiveAndEnabled && (game.IsPlaying || game.State == ForestGameSession.ScreenState.Shop)) hud.RenderNotice();
        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
    }

    public GUIStyle Label(int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var key = new LabelKey { size = size, color = color, alignment = alignment };
        if (labelStyles.TryGetValue(key, out var style)) return style;
        style = new GUIStyle { font = font, fontSize = size, normal = { textColor = color }, alignment = alignment, wordWrap = true };
        labelStyles.Add(key, style);
        return style;
    }

    private Texture2D Solid(Color color)
    {
        var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
        {
            float dx = Mathf.Max(7 - x, x - 24), dy = Mathf.Max(7 - y, y - 24);
            float alpha = Mathf.Clamp01(7 - new Vector2(Mathf.Max(0, dx), Mathf.Max(0, dy)).magnitude);
            texture.SetPixel(x, y, new Color(color.r, color.g, color.b, color.a * alpha));
        }
        texture.Apply(); return texture;
    }

    private void EnsureStyles()
    {
        if (Body != null) return;
        rounded = Solid(Color.white);
        roundStyle = new GUIStyle { normal = { background = rounded }, border = new RectOffset(8, 8, 8, 8) };
        Small = Label(13, Muted); Body = Label(17, White); Title = Label(36, White); Number = Label(24, Gold);
        buttonNormal = Solid(new Color(.19f, .30f, .23f)); buttonHover = Solid(new Color(.28f, .43f, .31f));
        button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 17, alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(8, 8, 8, 8),
            normal = { background = buttonNormal, textColor = White }, hover = { background = buttonHover, textColor = White },
            active = { background = buttonHover, textColor = Gold } };
    }

    public void Panel(Rect rect, Color color)
    { GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = Color.white; }
    public void Card(Rect rect)
    {
        Round(new Rect(rect.x + 3, rect.y + 5, rect.width, rect.height), new Color(0, 0, 0, .23f));
        Round(rect, Edge);
        Round(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), Ink);
        Panel(new Rect(rect.x + 18, rect.y, Mathf.Min(48, rect.width - 36), 2), Gold);
    }
    private void Round(Rect rect, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.color = color; roundStyle.Draw(rect, GUIContent.none, false, false, false, false); GUI.color = Color.white;
    }

    public void ResourceIcon(Rect r, ForestResource item)
    {
        Color color = ForestResourceInventory.ColorOf(item);
        if (item == ForestResource.Wood)
        {
            Panel(new Rect(r.x + r.width * .12f, r.y + r.height * .2f, r.width * .76f, r.height * .6f), color);
            Panel(new Rect(r.x + r.width * .68f, r.y + r.height * .2f, r.width * .2f, r.height * .6f), Gold);
            Panel(new Rect(r.x + r.width * .22f, r.y + r.height * .4f, r.width * .36f, r.height * .07f), Muted);
        }
        else if (item == ForestResource.Stone || item == ForestResource.Soil)
        {
            Round(new Rect(r.x + r.width * .1f, r.y + r.height * .24f, r.width * .8f, r.height * .62f), color);
            Panel(new Rect(r.x + r.width * .24f, r.y + r.height * .34f, r.width * .32f, r.height * .1f), color * 1.3f);
        }
        else
        {
            Round(new Rect(r.x + r.width * .19f, r.y + r.height * .26f, r.width * .62f, r.height * .64f), color);
            Panel(new Rect(r.x + r.width * .43f, r.y + r.height * .06f, r.width * .13f, r.height * .3f), new Color(.35f, .59f, .27f));
            Panel(new Rect(r.x + r.width * .51f, r.y + r.height * .12f, r.width * .23f, r.height * .1f), new Color(.35f, .59f, .27f));
        }
    }
    public void Text(float x, float y, float width, float height, string text, GUIStyle style)
    { GUI.Label(new Rect(x, y, width, height), text, style); }
    public bool Button(float x, float y, float width, float height, string text, bool enabled = true)
    {
        bool previous = GUI.enabled;
        GUI.enabled = previous && enabled;
        bool clicked = GUI.Button(new Rect(x, y, width, height), text, button);
        GUI.enabled = previous;
        return clicked;
    }
    public void ScaleAt(float x, float y)
    { GUI.matrix = GUI.matrix * Matrix4x4.TRS(new Vector3(x * (1 - uiScale), y * (1 - uiScale), 0), Quaternion.identity, new Vector3(uiScale, uiScale, 1)); }

    private void OnDestroy()
    { if (font != null) Destroy(font); if (buttonNormal != null) Destroy(buttonNormal); if (buttonHover != null) Destroy(buttonHover); if (rounded != null) Destroy(rounded); }
}
