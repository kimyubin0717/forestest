using System.Collections.Generic;
using UnityEngine;

/// <summary>숲 마을 공방(종이·호두나무 잉크) 공통 스타일과 화면 순서. 계절은 강조색만 바꾼다.</summary>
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
    private bool shortTravel;
    public readonly ForestDialogueReader reader = new ForestDialogueReader();
    // 고정 바탕: 종이 카드, 호두나무색 글씨. 이름은 기존 호출부 호환을 위해 유지한다(White=본문 잉크, Ink=카드 바탕).
    public Color Ink => new Color(251 / 255f, 246 / 255f, 234 / 255f, .97f);
    public Color Gold { get; private set; }
    public Color Secondary { get; private set; }
    public Color Wash { get; private set; }
    public Color Background { get; private set; }
    public Color White => new Color(61 / 255f, 46 / 255f, 33 / 255f);
    public Color Muted => new Color(122 / 255f, 104 / 255f, 84 / 255f);
    public Color Edge => new Color(222 / 255f, 207 / 255f, 180 / 255f);
    public Color Shadow => new Color(92 / 255f, 64 / 255f, 38 / 255f, .14f);
    public Color Neutral => new Color(240 / 255f, 231 / 255f, 212 / 255f);
    public Color NeutralText => new Color(92 / 255f, 72 / 255f, 52 / 255f);
    /// <summary>3D 화면 위에 겹치는 HUD 카드. 글씨가 풍경에 묻히지 않도록 종이색을 반투명으로 깐다.</summary>
    public Color HudCard => new Color(251 / 255f, 246 / 255f, 234 / 255f, .62f);
    public GUIStyle Small => Label(13, Muted);
    public GUIStyle Body => Label(17, White);
    public GUIStyle Title => Label(36, White);
    public GUIStyle Number => Label(24, Gold);
    public Font Serif { get; private set; }
    private Font font;
    private GUIStyle button, roundStyle, outlineStyle;
    // 9-slice 테두리(Radius+1)×2가 가장 낮은 버튼(30px)을 넘지 않도록 14로 둔다.
    private const int Tex = 48, Radius = 14;
    private Texture2D rounded, outline, gradient, shade, primaryFill;
    private Color32 primaryFrom, primaryTo;
    private readonly Dictionary<int, GUIStyle> labels = new Dictionary<int, GUIStyle>();
    private readonly Dictionary<string, Texture2D> images = new Dictionary<string, Texture2D>();
    private ForestGameSession.ScreenState previousState;
    private float enteredAt;
    public float ScreenAge => Mathf.Max(0, Time.unscaledTime - enteredAt);
    public int ThemeIndex { get; private set; }
    public float ThemeProgress { get; private set; }
    // 계절 강조색 {강조, 보조, 옅은 바탕, 화면 바탕}: 봄 새싹, 여름 짙은 숲, 가을 수확, 겨울 소나무.
    // 강조색은 종이 바탕 위 작은 글씨로도 읽히도록 명도 대비 4.5:1 이상으로 맞춘다.
    private static readonly Color32[,] Palette = {
        {new Color32(78,124,52,255),new Color32(112,146,60,255),new Color32(232,240,210,255),new Color32(250,247,236,255)},
        {new Color32(40,100,76,255),new Color32(62,128,96,255),new Color32(216,236,222,255),new Color32(246,248,238,255)},
        {new Color32(156,88,32,255),new Color32(184,118,48,255),new Color32(246,226,198,255),new Color32(252,245,232,255)},
        {new Color32(66,92,104,255),new Color32(98,124,132,255),new Color32(226,234,234,255),new Color32(247,247,242,255)}
    };
    private void Awake()
    {
        font = Resources.Load<Font>("Fonts/NanumGothic-Regular");
        reduceMotion = ForestAccessibility.ReducedMotion;
        Serif = Resources.Load<Font>("Fonts/NanumMyeongjo-ExtraBold");
        ResolvePanels(); UpdateTheme();
        previousState = game != null ? game.State : ForestGameSession.ScreenState.Title;
        enteredAt = Time.unscaledTime;
    }
    private void Reset() { ResolvePanels(); }

    // Frame pacing (user 2026-11-26: the title planet "shook"): uncapped hundreds of fps tear a rotating picture.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void PaceFrames()
    {
        QualitySettings.vSyncCount = 1;
#if UNITY_EDITOR
        // The editor ignores vSyncCount; cap at the monitor rate and turn on the Game view's own VSync toggle.
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = Mathf.Max(60, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value));
        var gameView = System.Type.GetType("UnityEditor.GameView,UnityEditor");
        var vSync = gameView?.GetProperty("vSyncEnabled", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (vSync != null && vSync.CanWrite) foreach (var view in Resources.FindObjectsOfTypeAll(gameView)) vSync.SetValue(view, true, null);
#endif
    }

    // ── Loading screen: covers the first frames of a new run / load until the world around the player is built and frames are steady. ──
    public static bool Loading { get; private set; }
    private float loadingAlpha; private string loadingText = "숲으로 가는 중…";
    public void StartWithLoading(System.Action start)
    {
        if (Loading || start == null) return;
        StartCoroutine(LoadingRoutine(start));
    }
    private System.Collections.IEnumerator LoadingRoutine(System.Action start)
    {
        Loading = true;
        try {
        for (float t = 0; t < .25f; t += Time.unscaledDeltaTime) { loadingAlpha = t / .25f; yield return null; }
        loadingAlpha = 1; yield return null; yield return null;   // the cover is on screen before the heavy work
        try { start(); } catch (System.Exception e) { Debug.LogException(e); }
        ForestSounds.Warm();   // once per run; later calls return at once
        // At least 1.5 s (the late first-run work lands there), then every mine caught up with streaming and
        // 30 frames in a row under 25 ms; never longer than 6 s.
        int steady = 0; float waited = 0;
        while (waited < 6f && (waited < 1.5f || steady < 30))
        {
            yield return null; waited += Time.unscaledDeltaTime;
            bool settled = true; if (game != null) foreach (var w in ForestVoxelWorld.For(game)) if (!w.Settled) settled = false;
            steady = settled && Time.unscaledDeltaTime < .025f ? steady + 1 : 0;
        }
        for (float t = 0; t < .35f; t += Time.unscaledDeltaTime) { loadingAlpha = 1 - t / .35f; yield return null; }
        } finally { loadingAlpha = 0; Loading = false; }
    }
    public bool StartTravel(System.Func<bool> move)
    {
        if (Loading || move == null || ForestContinuousMine.AnyBusy) return false;
        StartCoroutine(TravelRoutine(move)); return true;
    }
    private System.Collections.IEnumerator TravelRoutine(System.Func<bool> move)
    {
        Loading = true; shortTravel=true;
        try
        {
            for(float t=0;t<.12f;t+=Time.unscaledDeltaTime){loadingAlpha=t/.12f;yield return null;}
            loadingAlpha=1;yield return null;
            try { move(); } catch(System.Exception e){Debug.LogException(e);game.Notify("이동하지 못했습니다. 다시 시도하세요");}
            yield return null;
            for(float t=0;t<.18f;t+=Time.unscaledDeltaTime){loadingAlpha=1-t/.18f;yield return null;}
        }
        finally {loadingAlpha=0;Loading=false;shortTravel=false;game?.tool?.ResetGesture();}
    }
    private void OnDisable(){StopAllCoroutines();loadingAlpha=0;Loading=false;}
    public void ReadDialogue(string context,string line,Rect rect,int size=20)
    {
        reader.Begin(context,line);
        var style=Label(size,White);if(line.StartsWith("["))style.fontStyle=FontStyle.Italic;
        Text(rect.x,rect.y,rect.width,rect.height,reader.Visible,style);
    }
    private void LoadingCover(float scale)
    {
        if (loadingAlpha <= 0) return;
        float padX = (Screen.width / scale - 960) * .5f, padY = (Screen.height / scale - 540) * .5f;
        Panel(new Rect(-padX, -padY, 960 + padX * 2, 540 + padY * 2), new Color(.06f, .07f, .06f, loadingAlpha));
        if(shortTravel)return;
        var old = GUI.color; GUI.color = new Color(1, 1, 1, loadingAlpha);
        int dots = Mathf.FloorToInt(Time.unscaledTime * 3) % 4;
        Text(0, 250, 960, 40, loadingText.TrimEnd('…') + new string('.', dots), Label(20, Gold, TextAnchor.MiddleCenter));
        GUI.color = old;
    }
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
        if (game.opening != null && game.opening.IsFilm)
        {
            GUI.matrix=baseMatrix;GUI.color=Color.white;game.opening.Render(this);LoadingCover(scale);
            GUI.matrix=matrix;GUI.color=color;GUI.backgroundColor=backgroundColor;return;
        }
        if (ForestMineCinematic.Active)
        {
            // Auto-dig cinematic: film bars, fade through black and a lower-third caption instead of the HUD.
            GUI.matrix = baseMatrix; GUI.color = Color.white;
            float padX = (Screen.width / scale - 960) * .5f, padY = (Screen.height / scale - 540) * .5f, fullW = 960 + padX * 2, fullH = 540 + padY * 2;
            if (ForestMineCinematic.Black > 0) Panel(new Rect(-padX, -padY, fullW, fullH), new Color(0, 0, 0, ForestMineCinematic.Black));
            float bar = fullH * .12f * Mathf.SmoothStep(0, 1, ForestMineCinematic.Letterbox);
            Panel(new Rect(-padX, -padY, fullW, bar), Color.black); Panel(new Rect(-padX, 540 + padY - bar, fullW, bar), Color.black);
            if (ForestMineCinematic.CaptionAlpha > 0 && !string.IsNullOrEmpty(ForestMineCinematic.Caption))
            {
                var caption = Label(22, new Color(.96f, .93f, .86f, ForestMineCinematic.CaptionAlpha), TextAnchor.MiddleCenter);
                Text(180, 540 + padY - bar - 64, 600, 40, ForestMineCinematic.Caption, caption);
            }
            if (Button(700, 480, 230, 32, ForestMineCinematic.SkipRequested ? "광산 준비 중…" : "연출 건너뛰기 · Space", !ForestMineCinematic.SkipRequested)) ForestMineCinematic.RequestSkip();
            GUI.matrix = matrix; GUI.color = color; GUI.backgroundColor = backgroundColor;
            return;
        }
        if (game.IsPlaying)
        {
            if (hud != null && hud.isActiveAndEnabled) hud.Render();
            if (hotbar != null && hotbar.isActiveAndEnabled) hotbar.Render();
            if(village!=null&&village.isActiveAndEnabled)village.Render();
        }
        else if (game.State == ForestGameSession.ScreenState.Dialogue || game.State == ForestGameSession.ScreenState.Narrative)
        {
            GUI.matrix *= Matrix4x4.Translate(new Vector3(0, (Screen.height / scale - 540) * .5f, 0));
            if (menu != null && menu.isActiveAndEnabled) menu.Render();
        }
        else
        {
            float padX = (Screen.width / scale - 960) * .5f, padY = (Screen.height / scale - 540) * .5f;
            Panel(new Rect(-padX, -padY, 960 + padX * 2, 540 + padY * 2), Background);
            Tint(new Rect(-padX, -padY, 960 + padX * 2, 540 + padY * 2), shade, Wash);
            // Sleep hides the whole window (also the side bars of wide screens), not only the 960×540 frame.
            if (game.State == ForestGameSession.ScreenState.Sleeping) Cover(new Rect(-padX, -padY, 960 + padX * 2, 540 + padY * 2), "sleep-background");
            var menuMatrix = GUI.matrix;
            ScaleAt(480, 270);
            if (game.State == ForestGameSession.ScreenState.Inventory) { if (inventoryPanel != null && inventoryPanel.isActiveAndEnabled) inventoryPanel.Render(); }
            else if (game.State == ForestGameSession.ScreenState.Shop) { if (shop != null && shop.isActiveAndEnabled) shop.Render(); }
            else if (menu != null && menu.isActiveAndEnabled) menu.Render();
            GUI.matrix = menuMatrix;
        }
        GUI.matrix = baseMatrix; GUI.color = Color.white;
        if (hud != null && hud.isActiveAndEnabled && !(game.opening != null && game.opening.Active)) hud.RenderNotice();
        LoadingCover(scale);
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
        // 둥근 모서리(반지름 14)와 1.5px 테두리: 로우폴리 모델의 둥근 모서리와 맞춘 말랑한 카드·버튼
        rounded = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        outline = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < Tex; y++) for (int x = 0; x < Tex; x++)
        {
            float dx = Mathf.Max(Radius - x, x - (Tex - 1 - Radius)), dy = Mathf.Max(Radius - y, y - (Tex - 1 - Radius));
            float distance = new Vector2(Mathf.Max(0, dx), Mathf.Max(0, dy)).magnitude;
            rounded.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(Radius - distance)));
            outline.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(Radius - distance) - Mathf.Clamp01(Radius - 1.5f - distance)));
        }
        rounded.Apply();
        outline.Apply();
        primaryFill = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        roundStyle = new GUIStyle { normal = { background = rounded }, border = new RectOffset(Radius + 1, Radius + 1, Radius + 1, Radius + 1) };
        outlineStyle = new GUIStyle { normal = { background = outline }, border = new RectOffset(Radius + 1, Radius + 1, Radius + 1, Radius + 1) };
        button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(Radius + 1, Radius + 1, Radius + 1, Radius + 1), padding = new RectOffset(4, 4, 2, 2),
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
        Round(new Rect(rect.x, rect.y + 5, rect.width, rect.height), Shadow);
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
        Round(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), selected ? Color.Lerp(Ink, Wash, .7f) : hover ? new Color(238 / 255f, 228 / 255f, 206 / 255f) : new Color(245 / 255f, 238 / 255f, 224 / 255f));
    }
    public void Icon(Rect rect, string name, Color color)
    {
        if (!images.TryGetValue(name, out var texture)) { texture = Resources.Load<Texture2D>("UI/Starlight/" + name); images[name] = texture; }
        if (texture != null) Tint(rect, texture, color);
    }
    private Material spinning;
    /// <summary>An icon spinning in place without jitter: the quad stays still, the shader rotates the picture.</summary>
    public void SpinIcon(Rect rect, string name, Color color, float degrees)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (!images.TryGetValue(name, out var texture)) { texture = Resources.Load<Texture2D>("UI/Starlight/" + name); images[name] = texture; }
        if (texture == null) return;
        if (spinning == null)
        {
            var shader = Resources.Load<Shader>("UI/SpinningIcon");
            if (shader == null || !shader.isSupported) { Tint(rect, texture, color); return; }
            spinning = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        spinning.SetFloat("_Angle", degrees * Mathf.Deg2Rad); spinning.SetColor("_Tint", GUI.color * color);
        const float grow = 1.41421356f;
        Graphics.DrawTexture(new Rect(rect.center.x - rect.width * grow * .5f, rect.center.y - rect.height * grow * .5f, rect.width * grow, rect.height * grow), texture, spinning);
    }
    private void Cover(Rect rect, string name)
    {
        Panel(rect, new Color(.07f, .08f, .07f));
        if (!images.TryGetValue(name, out var texture)) { texture = Resources.Load<Texture2D>("UI/Starlight/" + name); images[name] = texture; }
        if (texture != null) GUI.DrawTexture(rect, texture, ScaleMode.ScaleAndCrop);
    }
    public void ResourceIcon(Rect rect, ForestResource item) { Icon(rect, "resource-" + (int)item, Color.white); }
    public void Text(float x, float y, float width, float height, string text, GUIStyle style) { GUI.Label(new Rect(x, y, width, height), text, style); }
    public void WorldText(Rect rect, string text, int size)
    {
        Text(rect.x + 1, rect.y + 1, rect.width, rect.height, text, Label(size, new Color(.16f, .11f, .07f, .9f), TextAnchor.MiddleCenter));
        Text(rect.x, rect.y, rect.width, rect.height, text, Label(size, Color.white, TextAnchor.MiddleCenter));
    }
    public bool Button(float x, float y, float width, float height, string text, bool enabled = true, bool primary = false)
    {
        primary &= enabled;
        bool previous = GUI.enabled; GUI.enabled = previous && enabled;
        var old = GUI.backgroundColor; GUI.backgroundColor = primary ? Color.white : Neutral;
        if (primary && (!primaryFrom.Equals((Color32)Gold) || !primaryTo.Equals((Color32)Secondary)))
        {
            primaryFrom = Gold; primaryTo = Secondary;
            for (int py = 0; py < Tex; py++) for (int px = 0; px < Tex; px++)
            {
                Color fill = Color.Lerp(primaryFrom, primaryTo, px / (Tex - 1f)); fill.a = rounded.GetPixel(px, py).a;
                primaryFill.SetPixel(px, py, fill);
            }
            primaryFill.Apply();
        }
        button.normal.background = button.hover.background = button.active.background = button.focused.background = primary ? primaryFill : rounded;
        button.fontSize = height <= 31 ? 12 : 15;
        button.normal.textColor = button.hover.textColor = button.active.textColor = button.focused.textColor = primary ? Color.white : NeutralText;
        var rect = new Rect(x, y, width, height);
        if (!enabled && previous && Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition)) ForestSounds.Play(ForestSoundId.UIDenied, null, .8f, 0f);
        bool clicked = GUI.Button(rect, enabled ? text : "", button);
        if(!enabled){GUI.enabled=previous;GUI.Label(rect,text,Label(button.fontSize,Muted,TextAnchor.MiddleCenter));}
        if (clicked) ForestSounds.Play(ForestSoundId.UISelect, null, .8f, 0f);
        GUI.backgroundColor = old; GUI.enabled = previous; return clicked;
    }
    public void ScaleAt(float x, float y) { GUI.matrix *= Matrix4x4.TRS(new Vector3(x * (1 - uiScale), y * (1 - uiScale), 0), Quaternion.identity, new Vector3(uiScale, uiScale, 1)); }
    private void OnDestroy() { if (spinning != null) Destroy(spinning); if (rounded != null) Destroy(rounded); if (outline != null) Destroy(outline); if (primaryFill != null) Destroy(primaryFill); if (gradient != null) Destroy(gradient); if (shade != null) Destroy(shade); }
}
