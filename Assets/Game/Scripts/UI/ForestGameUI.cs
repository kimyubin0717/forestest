using System.Collections.Generic;
using UnityEngine;

/// <summary>숲의 사계절 기록장: 나무 틀·수제 종이·계절 압화. 화면 순서와 입력은 기존 UI를 따른다.</summary>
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
    public GUIStyle Title => Heading(34, White);
    public GUIStyle Number => Label(24, Gold);
    public Font Serif { get; private set; }
    private Font font;
    private Texture2D botanicalAtlas, villageAtlas, resourceAtlas;
    public string SeasonName => SeasonNames[ThemeIndex];
    private static readonly string[] SeasonNames = { "봄", "여름", "가을", "겨울" };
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
        botanicalAtlas = Resources.Load<Texture2D>("UI/FieldJournal/seasonal-botanicals");
        villageAtlas = Resources.Load<Texture2D>("UI/FieldJournal/seasonal-village");
        resourceAtlas = Resources.Load<Texture2D>("UI/FieldJournal/resource-items");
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
        if (game != null && game.State != ForestGameSession.ScreenState.Title &&
            game.State != ForestGameSession.ScreenState.Worlds)
        {
            var worlds = ForestVoxelWorld.For(game);
            foreach (var world in worlds)
                if (world.TryGetComponent<ForestContinuousMine>(out _)) world.LoadAll();
            while (!MinesReady(worlds)) yield return null;
            Physics.SyncTransforms();
            yield return null;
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
            bool moved = false;
            try { moved = move(); } catch(System.Exception e){Debug.LogException(e);game.Notify("이동하지 못했습니다. 다시 시도하세요");}
            if (moved)
            {
                var worlds = ForestVoxelWorld.For(game);
                while (!MinesReady(worlds)) yield return null;
                Physics.SyncTransforms();
            }
            yield return null;
            for(float t=0;t<.18f;t+=Time.unscaledDeltaTime){loadingAlpha=1-t/.18f;yield return null;}
        }
        finally {loadingAlpha=0;Loading=false;shortTravel=false;game?.tool?.ResetGesture();}
    }
    private static bool MinesReady(ForestVoxelWorld[] worlds)
    {
        foreach (var world in worlds)
            if (world != null && world.isActiveAndEnabled && !world.Settled) return false;
        return true;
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
            // Auto-dig cinematic with a full-screen white transition and a lower-third caption.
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
            if (ForestMineCinematic.White > 0)
                Panel(new Rect(-padX, -padY, fullW, fullH), new Color(1, 1, 1, ForestMineCinematic.White));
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
            var backdrop = new Rect(-padX, -padY, 960 + padX * 2, 540 + padY * 2);
            bool titleBackdrop = game.State == ForestGameSession.ScreenState.Title || game.State == ForestGameSession.ScreenState.Worlds ||
                (game.State == ForestGameSession.ScreenState.Help && !game.HelpReturnsToPause);
            if (titleBackdrop)
            {
                Panel(backdrop, Background);
                Tint(backdrop, shade, new Color(Wash.r, Wash.g, Wash.b, .36f));
                BotanicalCorner(new Rect(-padX - 22, -padY - 22, 200, 200), false, .32f);
                BotanicalCorner(new Rect(804 + padX, 384 + padY, 184, 184), true, .28f);
                Panel(new Rect(32 - padX, 28 - padY, 896 + padX * 2, 1), Edge);
                Panel(new Rect(32 - padX, 511 + padY, 896 + padX * 2, 1), Edge);
            }
            else Panel(backdrop, new Color(.10f, .13f, .09f, .52f));
            // Sleep hides the whole window (also the side bars of wide screens), not only the 960×540 frame.
            if (game.State == ForestGameSession.ScreenState.Sleeping) Cover(new Rect(-padX, -padY, 960 + padX * 2, 540 + padY * 2), "sleep-background");
            var menuMatrix = GUI.matrix;
            ScaleAt(480, 270);
            if (game.State == ForestGameSession.ScreenState.Inventory) { if (inventoryPanel != null && inventoryPanel.isActiveAndEnabled) inventoryPanel.Render(); }
            else if (game.State == ForestGameSession.ScreenState.Shop) { if (shop != null && shop.isActiveAndEnabled) shop.Render(); }
            else if (game.State == ForestGameSession.ScreenState.Production) game.production?.DrawManagement(this);
            else if (menu != null && menu.isActiveAndEnabled) menu.Render();
            GUI.matrix = menuMatrix;
        }
        GUI.matrix = baseMatrix; GUI.color = Color.white;
        if (hud != null && hud.isActiveAndEnabled && !(game.opening != null && game.opening.Active)) hud.RenderNotice();
        LoadingCover(scale);
        GUI.matrix = matrix; GUI.color = color; GUI.backgroundColor = backgroundColor;
    }
    public GUIStyle Label(int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft, bool wrap = true)
    {
        int key = size * 32 + (int)alignment * 2 + (wrap ? 1 : 0);
        if (!labels.TryGetValue(key, out var style))
        {
            style = new GUIStyle { font = font, fontSize = size, alignment = alignment, wordWrap = wrap };
            labels.Add(key, style);
        }
        style.font = font; style.fontSize = size; style.wordWrap = wrap; style.fontStyle = FontStyle.Normal;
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
        BuildWoodTextures();
        primaryFill = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        roundStyle = new GUIStyle { normal = { background = rounded }, border = new RectOffset(Radius + 1, Radius + 1, Radius + 1, Radius + 1) };
        outlineStyle = new GUIStyle { normal = { background = outline }, border = new RectOffset(Radius + 1, Radius + 1, Radius + 1, Radius + 1) };
        button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(Radius + 1, Radius + 1, Radius + 1, Radius + 1), padding = new RectOffset(4, 4, 2, 2),
            normal = { background = plank }, hover = { background = plank }, active = { background = plank }, focused = { background = plank } };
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
        if (rect.width < 30 || rect.height < 30) { Panel(rect, color); return; }
        var old = GUI.color; GUI.color = old * color;
        roundStyle.Draw(rect, GUIContent.none, false, false, false, false); GUI.color = old;
    }
    // ── 나무판 공방 스타일(디자인 전용): 호두나무 틀 + 양피지 속지, 참나무 판자 버튼·슬롯. 계절색은 강조에만 쓴다. ──
    private const int FrameRing = 9;
    private Texture2D woodFrame, plank, slotRim, boards;
    private GUIStyle frameStyle, slotRimStyle;
    private static readonly Color32 WalnutDark = new Color32(80, 50, 28, 255), WalnutLight = new Color32(146, 100, 58, 255);
    private static readonly Color32 OakDark = new Color32(206, 170, 118, 255), OakLight = new Color32(234, 208, 160, 255);
    private static float RoundedDistance(float x, float y, int size, float radius)
    {
        float h = size * .5f; float qx = Mathf.Abs(x + .5f - h) - (h - radius), qy = Mathf.Abs(y + .5f - h) - (h - radius);
        return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
    }
    private static float Grain(int x, int y, float seed) =>
        Mathf.Clamp01(.55f * Mathf.PerlinNoise(seed + x * .045f, seed + y * .55f) + .45f * Mathf.PerlinNoise(seed * 2 + x * .18f, y * 1.7f));
    private void BuildWoodTextures()
    {
        woodFrame = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        plank = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        slotRim = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        const float frameRadius = 12f;
        for (int y = 0; y < Tex; y++) for (int x = 0; x < Tex; x++)
        {
            // 호두나무 틀: 바깥 가장자리 어둡게, 안쪽 모서리에 밝은 모따기, 네 귀퉁이에 놋쇠 못.
            float sd = RoundedDistance(x, y, Tex, frameRadius);
            float ring = Mathf.Clamp01(.5f - sd) * Mathf.Clamp01(sd + FrameRing + .5f);
            Color wood = Color.Lerp(WalnutDark, WalnutLight, Grain(x, y, 3.1f));
            if (sd > -1.6f) wood *= .72f;
            if (sd < -FrameRing + 1.4f) wood = Color.Lerp(wood, new Color(.80f, .62f, .40f), .45f);
            float nail = Mathf.Min(Mathf.Min(Vector2.Distance(new Vector2(x, y), new Vector2(9, 9)), Vector2.Distance(new Vector2(x, y), new Vector2(Tex - 10, 9))),
                Mathf.Min(Vector2.Distance(new Vector2(x, y), new Vector2(9, Tex - 10)), Vector2.Distance(new Vector2(x, y), new Vector2(Tex - 10, Tex - 10))));
            if (nail < 2.2f) wood = Color.Lerp(new Color(.40f, .30f, .14f), new Color(.93f, .80f, .45f), Mathf.Clamp01(1.6f - nail) + (nail < .9f ? .3f : 0));
            wood.a = ring; woodFrame.SetPixel(x, y, wood);

            // 참나무 판자(버튼): 가로 나뭇결, 아래쪽 2px 그림자 턱, 위쪽 1px 하이라이트.
            float sp = RoundedDistance(x, y, Tex, Radius);
            Color oak = Color.Lerp(OakDark, OakLight, .35f + .65f * Grain(x, y, 7.7f));
            if (y < 3) oak *= .78f; else if (y > Tex - 3) oak = Color.Lerp(oak, Color.white, .35f);
            if (sp > -1.2f) oak *= .82f;
            oak.a = Mathf.Clamp01(.5f - sp); plank.SetPixel(x, y, oak);

            // 슬롯 테두리: 얇은 호두나무 홈(안쪽은 비움).
            float rim = Mathf.Clamp01(.5f - sp) * Mathf.Clamp01(sp + 3.5f);
            Color rimColor = Color.Lerp(WalnutDark, WalnutLight, Grain(x, y, 11.3f) * .6f); rimColor.a = rim; slotRim.SetPixel(x, y, rimColor);
        }
        woodFrame.Apply(); plank.Apply(); slotRim.Apply();
        frameStyle = new GUIStyle { normal = { background = woodFrame }, border = new RectOffset(20, 20, 20, 20) };
        // 손으로 뜬 종이의 섬유. 반복되는 판자 줄이 본문을 가르지 않도록 한다.
        boards = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
        {
            float fibre = Mathf.PerlinNoise(x * .32f, y * 1.2f);
            float fleck = ((x * 37 + y * 73) % 113 == 0) ? .22f : 0f;
            boards.SetPixel(x, y, new Color(.46f, .30f, .15f, .045f + fibre * .095f + fleck));
        }
        boards.Apply();
        slotRimStyle = new GUIStyle { normal = { background = slotRim }, border = new RectOffset(Radius + 1, Radius + 1, Radius + 1, Radius + 1) };
    }
    private void DrawStyle(GUIStyle style, Rect rect, Color color)
    {
        if (Event.current.type != EventType.Repaint || style == null) return;
        var old = GUI.color; GUI.color = old * color; style.Draw(rect, GUIContent.none, false, false, false, false); GUI.color = old;
    }
    public void Card(Rect rect) { Card(rect, Ink); }
    public void Card(Rect rect, Color fill, bool accent = true)
    {
        bool hudCard = fill.a < .8f;
        Round(new Rect(rect.x + 2, rect.y + 6, rect.width, rect.height), new Color(Shadow.r, Shadow.g, Shadow.b, hudCard ? .12f : .26f));
        Round(new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6), fill);
        if (!hudCard && Event.current.type == EventType.Repaint && boards != null)
        {
            var inner = new Rect(rect.x + 6, rect.y + 6, rect.width - 12, rect.height - 12);
            var old = GUI.color; GUI.color = old * new Color(1, 1, 1, .48f);
            GUI.DrawTextureWithTexCoords(inner, boards, new Rect(0, 0, inner.width / 128f, inner.height / 128f)); GUI.color = old;
        }
        DrawStyle(frameStyle, rect, new Color(1, 1, 1, hudCard ? .82f : 1f));
        if (rect.width > 120 && rect.height > 70)
            DrawStyle(outlineStyle, new Rect(rect.x + 12, rect.y + 12, rect.width - 24, rect.height - 24), new Color(.64f, .47f, .28f, .3f));
        if (accent)
        {
            if (rect.height >= 90 && rect.width >= 200)
            {
                float ornament = rect.height >= 250 ? 82 : 47;
                BotanicalCorner(new Rect(rect.x - 24, rect.y - 23, ornament, ornament), false);
                BotanicalCorner(new Rect(rect.xMax - ornament + 22, rect.yMax - ornament + 22, ornament, ornament), true);
            }
        }
    }
    public void Gradient(Rect rect, Color from, Color to) { Panel(rect, from); Tint(rect, gradient, to); }
    public void Slot(Rect rect, bool selected, bool hover = false)
    {
        var inner = new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4);
        Color oak = selected ? Color.Lerp(OakLight, Wash, .55f) : hover ? Color.Lerp(OakLight, OakDark, .35f) : Color.Lerp(OakLight, Ink, .45f);
        Round(rect, oak);
        if (Event.current.type == EventType.Repaint) { var old = GUI.color; GUI.color = old * new Color(1, 1, 1, .18f); GUI.DrawTexture(inner, plank, ScaleMode.StretchToFill); GUI.color = old; }
        DrawStyle(slotRimStyle, rect, Color.white);
        if (selected)
        {
            DrawStyle(outlineStyle, rect, Gold);
            DrawStyle(outlineStyle, new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), Gold);
            Panel(new Rect(rect.center.x - 8, rect.yMax - 4, 16, 3), Gold);
        }
    }
    public GUIStyle Heading(int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var style = Label(size, color, alignment);
        if (Serif != null) style.font = Serif;
        return style;
    }
    public void BotanicalCorner(Rect rect, bool reverse = false, float alpha = 1)
    {
        if (Event.current.type != EventType.Repaint || botanicalAtlas == null) return;
        // 압화는 계절 말에만 다음 계절로 이어져 현재 계절의 모양이 명확하게 남는다.
        float blend = Mathf.InverseLerp(.85f, 1f, ThemeProgress);
        DrawBotanical(rect, ThemeIndex, reverse, alpha * (1 - blend));
        if (blend > 0) DrawBotanical(rect, (ThemeIndex + 1) % 4, reverse, alpha * blend);
    }
    private void DrawBotanical(Rect rect, int season, bool reverse, float alpha)
    {
        float u = (season % 2) * .5f, v = season < 2 ? .5f : 0;
        var uv = reverse ? new Rect(u + .5f, v + .5f, -.5f, -.5f) : new Rect(u, v, .5f, .5f);
        var old = GUI.color; GUI.color = old * new Color(1, 1, 1, alpha);
        GUI.DrawTextureWithTexCoords(rect, botanicalAtlas, uv, true); GUI.color = old;
    }
    public void VillageIllustration(Rect rect)
    {
        if (Event.current.type != EventType.Repaint || villageAtlas == null) return;
        float blend = Mathf.InverseLerp(.85f, 1f, ThemeProgress);
        for (int layer = 0; layer < (blend > 0 ? 2 : 1); layer++)
        {
            int season = (ThemeIndex + layer) % 4;
            var uv = new Rect((season % 2) * .5f + .003f, (season < 2 ? .5f : 0) + .003f, .494f, .494f);
            var old = GUI.color; GUI.color = old * new Color(1, 1, 1, layer == 0 ? 1 - blend : blend);
            GUI.DrawTextureWithTexCoords(rect, villageAtlas, uv, true); GUI.color = old;
        }
    }
    public void SeasonSeal(Rect rect)
    {
        Round(new Rect(rect.x + 1, rect.y + 2, rect.width, rect.height), Shadow);
        Round(rect, Color.Lerp(Ink, Wash, .5f)); DrawStyle(outlineStyle, rect, Edge);
        Text(rect.x + 5, rect.y, rect.width - 10, rect.height, SeasonName + "의 기록", Label(12, Gold, TextAnchor.MiddleCenter));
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
    public void ResourceIcon(Rect rect, ForestResource item, Rect? clip = null)
    {
        int id = (int)item;
        if (resourceAtlas == null || !ForestResourceInventory.IsValid(item)) { Icon(rect, "resource-" + id, Color.white); return; }
        var uv = new Rect(id % 5 / 5f, (3 - id / 5) / 4f, .2f, .25f);
        ItemPicture(rect, resourceAtlas, uv, clip);
    }
    public void Text(float x, float y, float width, float height, string text, GUIStyle style)
    {
        var rect = new Rect(x, y, width, height);
        if (style.fontSize >= 19 && Event.current.type == EventType.Repaint)
            OutlinedLabel(rect, text, style, new Color(1, .97f, .87f, .94f), style.fontSize >= 48 ? 1.35f : .65f);
        else GUI.Label(rect, text, style);
    }
    private void OutlinedLabel(Rect rect, string text, GUIStyle style, Color edge, float width)
    {
        if (Event.current.type != EventType.Repaint) return;
        Color ink = style.normal.textColor;
        style.normal.textColor = new Color(.20f, .13f, .08f, .24f);
        GUI.Label(new Rect(rect.x + width, rect.y + width * 2, rect.width, rect.height), text, style);
        style.normal.textColor = edge;
        for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
            if (x != 0 || y != 0) GUI.Label(new Rect(rect.x + x * width, rect.y + y * width, rect.width, rect.height), text, style);
        style.normal.textColor = ink; GUI.Label(rect, text, style);
    }
    private Material itemSticker;
    public void ItemPicture(Rect rect, Texture2D texture, Rect uv, Rect? clip = null)
    {
        if (Event.current.type != EventType.Repaint || texture == null) return;
        float aspect = texture.width * uv.width / (texture.height * uv.height);
        Vector2 centre = rect.center;
        if (aspect > rect.width / rect.height) rect.height = rect.width / aspect; else rect.width = rect.height * aspect;
        rect.center = centre;
        if (itemSticker == null)
        {
            var shader = Resources.Load<Shader>("UI/FieldJournal/ItemSticker");
            if (shader != null && shader.isSupported) itemSticker = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        if (itemSticker == null) { GUI.DrawTextureWithTexCoords(rect, texture, uv, true); return; }
        itemSticker.SetColor("_Tint", GUI.color);
        itemSticker.SetVector("_UVBounds", new Vector4(uv.xMin, uv.yMin, uv.xMax, uv.yMax));
        itemSticker.SetVector("_Step", new Vector4(uv.width / rect.width, uv.height / rect.height, 0, 0));
        // Graphics.DrawTexture does not apply IMGUI scroll clipping; trim geometry and UVs together.
        if (clip.HasValue)
        {
            Rect visible = Rect.MinMaxRect(Mathf.Max(rect.xMin, clip.Value.xMin), Mathf.Max(rect.yMin, clip.Value.yMin),
                Mathf.Min(rect.xMax, clip.Value.xMax), Mathf.Min(rect.yMax, clip.Value.yMax));
            if (visible.width <= 0 || visible.height <= 0) return;
            uv = new Rect(uv.x + (visible.x - rect.x) / rect.width * uv.width,
                uv.y + (rect.yMax - visible.yMax) / rect.height * uv.height,
                uv.width * visible.width / rect.width, uv.height * visible.height / rect.height);
            rect = visible;
        }
        Graphics.DrawTexture(rect, texture, uv, 0, 0, 0, 0, Color.white, itemSticker);
    }
    public void WorldText(Rect rect, string text, int size)
    {
        Text(rect.x + 1, rect.y + 1, rect.width, rect.height, text, Label(size, new Color(.16f, .11f, .07f, .9f), TextAnchor.MiddleCenter));
        Text(rect.x, rect.y, rect.width, rect.height, text, Label(size, Color.white, TextAnchor.MiddleCenter));
    }
    public bool Button(float x, float y, float width, float height, string text, bool enabled = true, bool primary = false, float leadingInset = 0f)
    {
        primary &= enabled;
        bool previous = GUI.enabled; GUI.enabled = previous && enabled;
        var old = GUI.backgroundColor; GUI.backgroundColor = Color.white;
        if (primary && (!primaryFrom.Equals((Color32)Gold) || !primaryTo.Equals((Color32)Secondary)))
        {
            primaryFrom = Gold; primaryTo = Secondary;
            for (int py = 0; py < Tex; py++) for (int px = 0; px < Tex; px++)
            {
                // 계절 강조색 그라데이션은 그대로, 나뭇결 명암과 아래 턱만 얹는다.
                Color fill = Color.Lerp(primaryFrom, primaryTo, px / (Tex - 1f)) * (.9f + .14f * Grain(px, py, 7.7f));
                if (py < 3) fill *= .74f; else if (py > Tex - 3) fill = Color.Lerp(fill, Color.white, .25f);
                fill.a = plank.GetPixel(px, py).a; primaryFill.SetPixel(px, py, fill);
            }
            primaryFill.Apply();
        }
        button.normal.background = button.hover.background = button.active.background = button.focused.background = primary ? primaryFill : plank;
        button.fontSize = height <= 31 ? 12 : 15;
        button.normal.textColor = button.hover.textColor = button.active.textColor = button.focused.textColor = primary ? Color.white : NeutralText;
        var rect = new Rect(x, y, width, height);
        if (!enabled && previous && Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition)) ForestSounds.Play(ForestSoundId.UIDenied, null, .8f, 0f);
        bool clicked = GUI.Button(rect, "", button);
        var content = new Rect(x + 8 + leadingInset, y + 2, Mathf.Max(1, width - 16 - leadingInset), Mathf.Max(1, height - 4));
        var textStyle = Label(button.fontSize, enabled ? (primary ? Color.white : NeutralText) : Muted, TextAnchor.MiddleCenter, false);
        textStyle.fontStyle = enabled ? FontStyle.Bold : FontStyle.Normal;
        float natural = textStyle.CalcSize(new GUIContent(text)).x;
        if (natural > content.width) textStyle.fontSize = Mathf.Max(9, Mathf.FloorToInt(textStyle.fontSize * content.width / natural));
        if (enabled) OutlinedLabel(content, text, textStyle, primary ? new Color(.16f, .22f, .13f, .8f) : new Color(1, .97f, .85f, .9f), .6f);
        if (enabled && rect.Contains(Event.current.mousePosition))
            DrawStyle(outlineStyle, new Rect(x + 1, y + 1, width - 2, height - 2), primary ? new Color(1, .91f, .65f, .9f) : Gold);
        if(!enabled){GUI.enabled=previous;GUI.Label(content,text,textStyle);}
        if (clicked) ForestSounds.Play(ForestSoundId.UISelect, null, .8f, 0f);
        GUI.backgroundColor = old; GUI.enabled = previous; return clicked;
    }
    public void ScaleAt(float x, float y) { GUI.matrix *= Matrix4x4.TRS(new Vector3(x * (1 - uiScale), y * (1 - uiScale), 0), Quaternion.identity, new Vector3(uiScale, uiScale, 1)); }
    private void OnDestroy() { if (itemSticker != null) Destroy(itemSticker); if (spinning != null) Destroy(spinning); if (rounded != null) Destroy(rounded); if (outline != null) Destroy(outline); if (primaryFill != null) Destroy(primaryFill); if (gradient != null) Destroy(gradient); if (shade != null) Destroy(shade); if (woodFrame != null) Destroy(woodFrame); if (plank != null) Destroy(plank); if (slotRim != null) Destroy(slotRim); if (boards != null) Destroy(boards); }
}
