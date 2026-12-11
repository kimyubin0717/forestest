using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Starlight의 색·시간·연결 검사만 독립된 씬에서 실행합니다.</summary>
public static class ForestStarlightVerification
{
    public static string Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Use edit mode");
        var original = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var passed = new List<string>();
        try
        {
            var root = new GameObject("__StarlightVerification");
            var game = root.AddComponent<ForestGameSession>();
            game.clock = root.AddComponent<ForestWorldClock>();
            game.clock.seasons = root.AddComponent<ForestSeasons>();
            game.clock.seasons.clock = game.clock;
            var ui = root.AddComponent<ForestGameUI>();
            ui.game = game;
            ui.hud = Child<ForestHUD>(root, "HUD");
            ui.hotbar = Child<ForestHotbarUI>(root, "Hotbar");
            ui.menu = Child<ForestMenuUI>(root, "Menus");
            ui.shop = Child<ForestShopUI>(root, "Shop");
            ui.inventoryPanel = Child<ForestInventoryUI>(root, "Inventory");
            Invoke(ui, "Awake");
            Check(ui.hud.ui == ui && ui.hotbar.ui == ui && ui.menu.ui == ui && ui.shop.ui == ui && ui.inventoryPanel.ui == ui, "기존 자식 UI 자동 연결", passed);
            // 계절 강조색(ForestGameUI.Palette, 대비 4.5:1로 개정): 봄 새싹, 여름 숲, 가을 수확, 겨울 소나무
            var expected = new[] { new Color32(78,124,52,255), new Color32(40,100,76,255), new Color32(156,88,32,255), new Color32(66,92,104,255) };
            for (int i = 0; i < 4; i++)
            {
                SetClock(game.clock, i * 7 + 1, 0); Invoke(ui, "UpdateTheme");
                Check(ui.ThemeIndex == i && ColorDistance(ui.Gold, expected[i]) < .001f, "계절 시작 팔레트 " + i, passed);
                SetClock(game.clock, (i + 1) * 7, 23.999f); Invoke(ui, "UpdateTheme");
                Color before = ui.Gold;
                SetClock(game.clock, (i + 1) * 7 + 1, 0); Invoke(ui, "UpdateTheme");
                Check(ColorDistance(before, ui.Gold) < .001f, "계절 경계 연속성 " + i, passed);
            }
            game.clock.seasons.daysPerSeason = 14;
            SetClock(game.clock, 15, 0); Invoke(ui, "UpdateTheme");
            Check(ui.ThemeIndex == 1, "게임의 계절 길이 설정 사용", passed);
            for (int i = 0; i < 20; i++) Check(Resources.Load<Texture2D>("UI/Starlight/resource-" + i) != null, "원본 자원 아이콘 " + i, passed);
            for (int i = 0; i < 6; i++) Check(Resources.Load<Texture2D>("UI/Starlight/tool-" + i) != null, "원본 도구 아이콘 " + i, passed);
            var font = Resources.Load<Font>("Fonts/NanumGothic-Regular");
            var serif = Resources.Load<Font>("Fonts/NanumMyeongjo-ExtraBold");
            Check(font != null && serif != null && ui.Serif == serif, "배포용 한글 폰트 포함", passed);
            foreach (char ch in "가방퀘스트완료빚을모두갚았습니다") Check(font.HasCharacter(ch) && serif.HasCharacter(ch), "한글 글리프 " + ch, passed);
            var first = ui.Label(14, Color.red);
            for (int i = 0; i < 1000; i++) ui.Label(14, new Color(i / 1000f, .3f, .6f));
            var styles = (System.Collections.IDictionary)typeof(ForestGameUI).GetField("labels", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            Check(ReferenceEquals(first, ui.Label(14, Color.blue)) && styles.Count == 1, "색 변화 시 스타일 캐시 증가 없음", passed);
            typeof(ForestGameUI).GetField("enteredAt", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(ui, Time.unscaledTime - 2);
            Invoke(ui, "Update"); float age = ui.ScreenAge;
            Invoke(ui, "Update"); Check(ui.ScreenAge >= age, "같은 화면 갱신 시 전환 재시작 없음", passed);
            game.Pause(); Invoke(ui, "Update"); Check(ui.ScreenAge < .1f, "화면 전환 시 등장 시간 초기화", passed);
            game.Resume(); game.BeginSleep(); Invoke(ui, "Update"); Check(Mathf.FloorToInt(ui.ScreenAge) % 6 == 0, "수면 진입 시 점 애니메이션 초기화", passed);
            for (int second = 0; second < 12; second++)
            {
                typeof(ForestGameUI).GetField("enteredAt", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(ui, Time.unscaledTime - second - .1f);
                Check(Mathf.FloorToInt(ui.ScreenAge) % 6 == second % 6, "수면 점 주기 " + second, passed);
            }
            var npc = Child<ForestNpc>(root, "Dialogue"); npc.lines = new[] { "인사", "일상", "마지막" };
            typeof(ForestGameSession).GetMethod("SetScreen", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(game, new object[] { ForestGameSession.ScreenState.Dialogue });
            typeof(ForestGameSession).GetProperty("ActiveNpc").SetValue(game, npc);
            // OpenDialogue가 채우는 현재 대사 목록(DialogueLines)을 직접 연결
            typeof(ForestGameSession).GetField("dialogueLines", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(game, npc.lines);
            game.NextDialogue(); Check(game.DialogueLine == 1 && game.State == ForestGameSession.ScreenState.Dialogue, "다음 대화는 두 번째 문장까지 유지", passed);
            game.NextDialogue(); Check(game.DialogueLine == 2 && game.State == ForestGameSession.ScreenState.Dialogue, "세 번째 대화도 조기 종료 없음", passed);
            return "PASS " + passed.Count + " Starlight checks: " + string.Join(", ", passed);
        }
        finally
        {
            SceneManager.SetActiveScene(original);
            var anchor = GameObject.Find("__StarlightVerification");
            EditorSceneManager.CloseScene(anchor != null ? anchor.scene : scene, true);
        }
    }
    private static T Child<T>(GameObject parent, string name) where T : Component
    { var child = new GameObject(name); child.transform.SetParent(parent.transform); return child.AddComponent<T>(); }
    private static void SetClock(ForestWorldClock clock, int day, float hour)
    { typeof(ForestWorldClock).GetProperty("Day").SetValue(clock, day); typeof(ForestWorldClock).GetProperty("Hour").SetValue(clock, hour); }
    private static void Invoke(object value, string name) { value.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(value, null); }
    private static float ColorDistance(Color a, Color b) { return Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b); }
    private static void Check(bool ok, string name, List<string> passed) { if (!ok) throw new Exception(name); passed.Add(name); }
}
