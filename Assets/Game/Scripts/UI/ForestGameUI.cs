using System.Collections.Generic;
using UnityEngine;

/// <summary>Starlight 시안의 공통 스타일과 화면 순서.</summary>
[DisallowMultipleComponent]
public sealed class ForestGameUI : MonoBehaviour
{
    public ForestGameSession game;
    public ForestHUD hud;
    public ForestVillageOverlay village;
    public ForestHotbarUI hotbar;
    public ForestShopUI shop;
    public ForestMenuUI menu;
    public ForestInventoryUI inventoryPanel;
    public ForestExpeditionUI expeditionPanel;
    [Range(.6f, 1f)] public float uiScale = .78f;
    public bool reduceMotion;
    public Color Ink => new Color(1, 1, 1, .96f);
    public Color Gold { get; private set; }
    public Color Secondary { get; private set; }
    public Color Wash { get; private set; }
    public Color Background { get; private set; }
    public Color White => new Color(38 / 255f, 51 / 255f, 94 / 255f);
    public Color Muted => new Color(105 / 255f, 118 / 255f, 154 / 255f);
    public Color Edge => new Color(219 / 255f, 225 / 255f, 244 / 255f);
    public GUIStyle Small => Label(13, Muted);
    public GUIStyle Body => Label(17, White);
    public GUIStyle Title => Label(36, White);
    public GUIStyle Number => Label(24, Gold);
    public Font Serif { get; private set; }
    private Font font;
    private GUIStyle button, roundStyle, outlineStyle;
    private Texture2D rounded, outline, gradient, shade, primaryFill;
    private Color32 primaryFrom, primaryTo;
    private readonly Dictionary<int, GUIStyle> labels = new Dictionary<int, GUIStyle>();
    private readonly Dictionary<string, Texture2D> images = new Dictionary<string, Texture2D>();
    private ForestGameSession.ScreenState previousState;
    private float enteredAt;
    public float ScreenAge => Mathf.Max(0, Time.unscaledTime - enteredAt);
    public int ThemeIndex { get; private set; }
    public float ThemeProgress { get; private set; }
    private static readonly Color32[,] Palette = {
        {new Color32(185,83,131,255),new Color32(167,118,201,255),new Color32(255,231,240,255),new Color32(255,248,251,255)},
        {new Color32(45,132,182,255),new Color32(91,162,207,255),new Color32(218,242,255,255),new Color32(244,252,255,255)},
        {new Color32(171,91,44,255),new Color32(196,132,62,255),new Color32(255,231,206,255),new Color32(255,249,241,255)},
        {new Color32(98,120,145,255),new Color32(142,160,184,255),new Color32(241,246,252,255),new Color32(253,254,255,255)}
    };
    private void Awake()
    {
        font = Resources.Load<Font>("Fonts/NanumGothic-Regular");
        Serif = Resources.Load<Font>("Fonts/NanumMyeongjo-ExtraBold");
        ResolvePanels(); UpdateTheme();
        previousState = game != null ? game.State : ForestGameSession.ScreenState.Title;
        enteredAt = Time.unscaledTime;
    }
    private void Reset() { ResolvePanels(); }
    public void ResolvePanels()
    {
        if (game == null) game = GetComponentInParent<ForestGameSession>();
        if(village==null)village=GetComponent<ForestVillageOverlay>()??gameObject.AddComponent<ForestVillageOverlay>();village.ui=this;
        var markers=GetComponent<ForestNpcQuestMarkerSystem>()??gameObject.AddComponent<ForestNpcQuestMarkerSystem>();markers.ui=this;
        if (hud == null) hud = GetComponentInChildren<ForestHUD>(true);
        if (hotbar == null) hotbar = GetComponentInChildren<ForestHotbarUI>(true);
        if (shop == null) shop = GetComponentInChildren<ForestShopUI>(true);
        if (menu == null) menu = GetComponentInChildren<ForestMenuUI>(true);
        if (inventoryPanel == null) inventoryPanel = GetComponentInChildren<ForestInventoryUI>(true);
        if (expeditionPanel == null) expeditionPanel = GetComponentInChildren<ForestExpeditionUI>(true);
        if (expeditionPanel != null) expeditionPanel.ui = this;
        if (inventoryPanel != null && inventoryPanel.ui == null) inventoryPanel.ui = this;
        if (hud != null && hud.ui == null) hud.ui = this;
        if (hotbar != null && hotbar.ui == null) hotbar.ui = this;
        if (shop != null && shop.ui == null) shop.ui = this;
        if (menu != null && menu.ui == null) menu.ui = this;
    }
    private void Update()
    {
        if (game == null) return;
        if (previousState != game.State) { enteredAt = Time.unscaledTime; previousState = game.State; }
        UpdateTheme();
    }
    private void UpdateTheme()
    {
        var clock = game != null ? game.clock : null;
        int days = clock != null && clock.seasons != null ? Mathf.Max(1, clock.seasons.daysPerSeason) : 7;
        float phase = clock != null ? (Mathf.Max(1, clock.Day) - 1 + clock.Hour / 24f) / days % 4 : 0;
        ThemeIndex = Mathf.FloorToInt(phase); ThemeProgress = phase - ThemeIndex;
        Gold = Color.Lerp(Palette[ThemeIndex, 0], Palette[(ThemeIndex + 1) % 4, 0], ThemeProgress);
        Secondary = Color.Lerp(Palette[ThemeIndex, 1], Palette[(ThemeIndex + 1) % 4, 1], ThemeProgress);
        Wash = Color.Lerp(Palette[ThemeIndex, 2], Palette[(ThemeIndex + 1) % 4, 2], ThemeProgress);
        Background = Color.Lerp(Palette[ThemeIndex, 3], Palette[(ThemeIndex + 1) % 4, 3], ThemeProgress);
    }
    private void OnGUI()
    {
        if (game == null) return;
        EnsureStyles();
        Matrix4x4 matrix = GUI.matrix;
        Color color = GUI.color, backgroundColor = GUI.backgroundColor;
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960 * scale) * .5f, (Screen.height - 540 * scale) * .5f, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        var baseMatrix = GUI.matrix;
        float progress = reduceMotion ? 1 : Mathf.Clamp01(ScreenAge / .32f);
        float alpha = 1 - Mathf.Pow(1 - progress, 3);
        GUI.color = new Color(1, 1, 1, alpha);
        GUI.matrix *= Matrix4x4.Translate(new Vector3(0, (1 - alpha) * 8, 0));
        if (game.IsPlaying)
        {
            if (hud != null && hud.isActiveAndEnabled) hud.Render();
            if (hotbar != null && hotbar.isActiveAndEnabled) hotbar.Render();
            if(village!=null&&village.isActiveAndEnabled)village.Render();
        }
        else if (game.State == ForestGameSession.ScreenState.Dialogue)
        {
            GUI.matrix *= Matrix4x4.Translate(new Vector3(0, (Screen.height / scale - 540) * .5f, 0));
            if (menu != null && menu.isActiveAndEnabled) menu.Render();
        }
        else
        {
            float padX = (Screen.width / scale - 960) * .5f, padY = (Screen.height / scale - 540) * .5f;
            Panel(new Rect(-padX, -padY, 960 + padX * 2, 540 + padY * 2), Background);
            Tint(new Rect(-padX, -padY, 960 + padX * 2, 540 + padY * 2), shade, Wash);
            var menuMatrix = GUI.matrix;
            ScaleAt(480, 270);
            if (game.State == ForestGameSession.ScreenState.Inventory) { if (inventoryPanel != null && inventoryPanel.isActiveAndEnabled) inventoryPanel.Render(); }
            else if (game.State == ForestGameSession.ScreenState.Shop) { if (shop != null && shop.isActiveAndEnabled) shop.Render(); }
            else if (menu != null && menu.isActiveAndEnabled) menu.Render();
            GUI.matrix = menuMatrix;
        }
        GUI.matrix = baseMatrix; GUI.color = Color.white;
        if (hud != null && hud.isActiveAndEnabled) hud.RenderNotice();
        GUI.matrix = matrix; GUI.color = color; GUI.backgroundColor = backgroundColor;
    }
    public GUIStyle Label(int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        int key = size * 16 + (int)alignment;
        if (!labels.TryGetValue(key, out var style))
        {
            style = new GUIStyle { font = font, fontSize = size, alignment = alignment, wordWrap = true };
            labels.Add(key, style);
        }
        style.font = font; style.fontStyle = FontStyle.Normal;
        style.normal.textColor = color; return style;
    }
    private void EnsureStyles()
    {
        if (button != null) return;
        rounded = new Texture2D(40, 40, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        outline = new Texture2D(40, 40, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 40; y++) for (int x = 0; x < 40; x++)
        {
            float dx = Mathf.Max(11 - x, x - 28), dy = Mathf.Max(11 - y, y - 28);
            float distance = new Vector2(Mathf.Max(0, dx), Mathf.Max(0, dy)).magnitude;
            rounded.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(11 - distance)));
            outline.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(11 - distance) - Mathf.Clamp01(10 - distance)));
        }
        rounded.Apply();
        outline.Apply();
        primaryFill = new Texture2D(40, 40, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        roundStyle = new GUIStyle { normal = { background = rounded }, border = new RectOffset(12, 12, 12, 12) };
        outlineStyle = new GUIStyle { normal = { background = outline }, border = new RectOffset(12, 12, 12, 12) };
        button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(12, 12, 12, 12), padding = new RectOffset(4, 4, 2, 2),
            normal = { background = rounded }, hover = { background = rounded }, active = { background = rounded }, focused = { background = rounded } };
        gradient = new Texture2D(64, 1, TextureFormat.RGBA32, false);
        for (int x = 0; x < 64; x++) gradient.SetPixel(x, 0, new Color(1, 1, 1, x / 63f));
        gradient.Apply();
        shade = new Texture2D(96, 54, TextureFormat.RGBA32, false);
        for (int y = 0; y < 54; y++) for (int x = 0; x < 96; x++)
        {
            float glow = Mathf.Clamp01(1 - Vector2.Distance(new Vector2(x / 96f, 1 - y / 54f), new Vector2(.83f, .34f)) / .65f);
            shade.SetPixel(x, y, new Color(1, 1, 1, .4f + .5f * glow));
        }
        shade.Apply();
    }
    public void Panel(Rect rect, Color color) { Tint(rect, Texture2D.whiteTexture, color); }
    private void Tint(Rect rect, Texture2D texture, Color color)
    {
        var old = GUI.color; GUI.color = old * color; GUI.DrawTexture(rect, texture); GUI.color = old;
    }
    public void Round(Rect rect, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        var old = GUI.color; GUI.color = old * color;
        roundStyle.Draw(rect, GUIContent.none, false, false, false, false); GUI.color = old;
    }
    public void Card(Rect rect) { Card(rect, Ink); }
    public void Card(Rect rect, Color fill, bool accent = true)
    {
        Round(new Rect(rect.x, rect.y + 5, rect.width, rect.height), new Color(.46f, .51f, .70f, .1f));
        Round(rect, fill);
        if (Event.current.type == EventType.Repaint)
        {
            var old = GUI.color; GUI.color = old * (fill.a < .5f ? new Color(1, 1, 1, .35f) : Edge);
            outlineStyle.Draw(rect, GUIContent.none, false, false, false, false); GUI.color = old;
        }
        if (accent) Gradient(new Rect(rect.x + 24, rect.y, 44, 3), Gold, Secondary);
    }
    public void Gradient(Rect rect, Color from, Color to) { Panel(rect, from); Tint(rect, gradient, to); }
    public void Slot(Rect rect, bool selected, bool hover = false)
    {
        Round(rect, selected ? Color.Lerp(Edge, Gold, .5f) : Edge);
        Round(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), selected ? Color.Lerp(Color.white, Wash, .7f) : hover ? new Color(.91f, .93f, 1) : new Color(.945f, .957f, .988f));
    }
    public void Icon(Rect rect, string name, Color color)
    {
        if (!images.TryGetValue(name, out var texture)) { texture = Resources.Load<Texture2D>("UI/Starlight/" + name); images[name] = texture; }
        if (texture != null) Tint(rect, texture, color);
    }
    public void ResourceIcon(Rect rect, ForestResource item) { Icon(rect, "resource-" + (int)item, Color.white); }
    public void Text(float x, float y, float width, float height, string text, GUIStyle style) { GUI.Label(new Rect(x, y, width, height), text, style); }
    public void WorldText(Rect rect, string text, int size)
    {
        Text(rect.x + 1, rect.y + 1, rect.width, rect.height, text, Label(size, new Color(.12f, .18f, .28f, .9f), TextAnchor.MiddleCenter));
        Text(rect.x, rect.y, rect.width, rect.height, text, Label(size, Color.white, TextAnchor.MiddleCenter));
    }
    public bool Button(float x, float y, float width, float height, string text, bool enabled = true, bool primary = false)
    {
        bool previous = GUI.enabled; GUI.enabled = previous && enabled;
        var old = GUI.backgroundColor; GUI.backgroundColor = primary ? Color.white : new Color(.929f, .941f, 1);
        if (primary && (!primaryFrom.Equals((Color32)Gold) || !primaryTo.Equals((Color32)Secondary)))
        {
            primaryFrom = Gold; primaryTo = Secondary;
            for (int py = 0; py < 40; py++) for (int px = 0; px < 40; px++)
            {
                Color fill = Color.Lerp(primaryFrom, primaryTo, px / 39f); fill.a = rounded.GetPixel(px, py).a;
                primaryFill.SetPixel(px, py, fill);
            }
            primaryFill.Apply();
        }
        button.normal.background = button.hover.background = button.active.background = button.focused.background = primary ? primaryFill : rounded;
        button.fontSize = height <= 31 ? 12 : 15;
        button.normal.textColor = button.hover.textColor = button.active.textColor = button.focused.textColor = primary ? Color.white : new Color(.349f, .392f, .588f);
        bool clicked = GUI.Button(new Rect(x, y, width, height), text, button);
        GUI.backgroundColor = old; GUI.enabled = previous; return clicked;
    }
    public void ScaleAt(float x, float y) { GUI.matrix *= Matrix4x4.TRS(new Vector3(x * (1 - uiScale), y * (1 - uiScale), 0), Quaternion.identity, new Vector3(uiScale, uiScale, 1)); }
    private void OnDestroy() { if (rounded != null) Destroy(rounded); if (outline != null) Destroy(outline); if (primaryFill != null) Destroy(primaryFill); if (gradient != null) Destroy(gradient); if (shade != null) Destroy(shade); }
}
