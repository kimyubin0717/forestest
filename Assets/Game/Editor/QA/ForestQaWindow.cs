using System;
using UnityEditor;
using UnityEngine;

public sealed class ForestQaWindow : EditorWindow
{
    [NonSerialized] private ForestGameSession game;
    [NonSerialized] private float speed = 1f;
    [NonSerialized] private double lastTick;
    private Vector2 destination, scroll;
    private string message;
    private int taskIndex;

    [MenuItem("Forest/QA 관리자 _F8")]
    public static void Open()
    {
        var existing = Resources.FindObjectsOfTypeAll<ForestQaWindow>();
        if (existing.Length > 0) { existing[0].Close(); return; }
        var window = GetWindow<ForestQaWindow>("QA 관리자");
        window.minSize = new Vector2(340, 370);
        window.Show();
        window.Focus();
    }

    private void OnEnable()
    {
        speed = 1f;
        lastTick = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += PlayModeChanged;
    }

    private void OnDisable()
    {
        speed = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= PlayModeChanged;
        if (!Application.isPlaying || EditorApplication.isCompiling || game == null) return;
        if (game.State == ForestGameSession.ScreenState.Pause) game.Resume();
        var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (gameView != null) FocusWindowIfItsOpen(gameView);
        if (game.IsPlaying && game.view != null) game.view.CaptureCursor();
    }

    private void PlayModeChanged(PlayModeStateChange state)
    {
        speed = 1f;
        game = null;
        lastTick = EditorApplication.timeSinceStartup;
        Repaint();
    }

    private void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        float seconds = Mathf.Clamp((float)(now - lastTick), 0f, .25f);
        lastTick = now;
        if (!EditorApplication.isPlaying || EditorApplication.isPaused) return;
        if (game == null) game = FindFirstObjectByType<ForestGameSession>();
        if (game == null) return;
        if (focusedWindow == this && game.view != null) game.view.ReleaseCursor();
        if (game.IsPlaying && game.clock != null && speed > 1f)
            game.clock.Advance(seconds * (speed - 1f));
        Repaint();
    }

    private bool Ready => Application.isPlaying && game != null && game.clock != null &&
        (game.IsPlaying || game.State == ForestGameSession.ScreenState.Pause);

    private void OnGUI()
    {
        EditorGUILayout.LabelField("개발 전용 QA · F8", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("F8로 열고 닫습니다. 창을 닫으면 게임으로 돌아갑니다. 배포 빌드에는 포함되지 않습니다.", MessageType.Info);
        if (game == null && Application.isPlaying) game = FindFirstObjectByType<ForestGameSession>();
        scroll = EditorGUILayout.BeginScrollView(scroll);
        using (new EditorGUI.DisabledScope(!Ready))
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(game != null && game.clock != null ? game.clock.DisplayTime : "시간", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            foreach (float value in new[] { 1f, 10f, 60f, 300f })
                if (GUILayout.Toggle(speed == value, value + "배", "Button")) speed = value;
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("게임 시간만 배속 · 창을 닫으면 1배", EditorStyles.miniLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("낮 · 12:00")) SetHour(12f);
            if (GUILayout.Button("밤 · 22:00")) SetHour(22f);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("도구 지급·장착", EditorStyles.boldLabel);
            if (game != null && game.inventory != null)
                for (int i = 0; i < ForestPlayerInventory.SlotCount; i++)
                {
                    if(i==4)continue;
                    using (new EditorGUI.DisabledScope(!game.inventory.HasModel(i) || ForestVehicle.Mounted(game) != null))
                        if (GUILayout.Button((game.HasTool(i) ? "보유 · " : "지급 · ") + game.inventory.toolNames[i]))
                            message = GrantToolForQa(game, i) ? "도구를 지급하고 장착했습니다." : "도구를 지급하지 못했습니다.";
                }
            using (new EditorGUI.DisabledScope(game == null || game.story == null || game.story.Complete))
                if (GUILayout.Button("현재 봄 축제 퀘스트 스킵")) message = SkipQuestForQa(game) ? "현재 단계만 넘겼습니다. 납품 아이템과 보상은 변경하지 않았습니다." : "넘길 퀘스트가 없습니다.";
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("빠른 진행", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("모든 퀘스트 한번에 완료")) message = CompleteAllQuestsForQa(game, out int done) ? "퀘스트 " + done + "개를 완료 처리했습니다. (봄 축제 + 생활·탐험 과제)" : "완료할 퀘스트가 없습니다.";
            if (GUILayout.Button("돈 $1,000,000 지급")) message = GrantMoneyForQa(game, 1000000) ? "$1,000,000을 지급했습니다. 보유 $" + game.Money.ToString("N0") : "지급하지 못했습니다.";
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();
            if(game!=null&&game.quests!=null)
            {
                taskIndex=EditorGUILayout.Popup("생활·탐험 과제",taskIndex,ForestQuestProgress.Titles);
                if(GUILayout.Button("선택 과제 스킵"))message=game.quests.SkipForQa(ForestQuestProgress.Ids[taskIndex])?"선택 과제만 완료했습니다. 자원/보상은 변경하지 않았습니다.":"이미 완료한 과제입니다.";
            }
            EditorGUILayout.LabelField("바로 이동", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("마을")) Teleport(new Vector2(0, -19));
            if (GUILayout.Button("숲")) Teleport(new Vector2(-100, 0));
            if (GUILayout.Button("광산")) Teleport(new Vector2(0, 159));
            if (GUILayout.Button("농장")) Teleport(new Vector2(106, 0));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("좌표 이동 · 높이는 바닥에 맞춤");
            EditorGUILayout.BeginHorizontal();
            float oldLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 16;
            destination.x = EditorGUILayout.FloatField("X", destination.x);
            destination.y = EditorGUILayout.FloatField("Z", destination.y);
            EditorGUIUtility.labelWidth = oldLabelWidth;
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("지정한 곳으로 이동")) Teleport(destination);
        }
        if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    internal static bool GrantToolForQa(ForestGameSession target, int slot)
    {
        if (target == null || target.inventory == null || (!target.IsPlaying && target.State != ForestGameSession.ScreenState.Pause) ||
            !target.inventory.HasModel(slot) || ForestVehicle.Mounted(target) != null) return false;
        target.GrantTool(slot);
        return target.HasTool(slot);
    }

    internal static bool SkipQuestForQa(ForestGameSession target)
    {
        if (target == null || target.story == null || target.story.Complete || (!target.IsPlaying && target.State != ForestGameSession.ScreenState.Pause)) return false;
        target.story.Restore(target.story.Step + 1, false);
        return true;
    }

    // 봄 축제 단계와 생활·탐험 과제를 모두 완료 상태로 만든다. 완료 보상 도구(물뿌리개 등)는 기존 규칙대로 이어서 지급된다.
    internal static bool CompleteAllQuestsForQa(ForestGameSession target, out int completed)
    {
        completed = 0;
        if (target == null || (!target.IsPlaying && target.State != ForestGameSession.ScreenState.Pause)) return false;
        if (target.story != null)
            for (int guard = 0; guard < 64 && !target.story.Complete; guard++)
                if (SkipQuestForQa(target)) completed++; else break;
        if (target.quests != null)
            foreach (var id in ForestQuestProgress.Ids)
                if (target.quests.SkipForQa(id)) completed++;
        if (target.quests != null) target.quests.EnsureWateringReward();
        return completed > 0;
    }

    internal static bool GrantMoneyForQa(ForestGameSession target, int amount)
    {
        if (target == null || target.wallet == null || amount <= 0 || (!target.IsPlaying && target.State != ForestGameSession.ScreenState.Pause)) return false;
        long total = (long)target.wallet.Money + amount;
        target.wallet.Restore((int)Math.Min(int.MaxValue, total), target.wallet.Debt, target.wallet.CompletedJobs);
        return true;
    }

    private void SetHour(float hour)
    {
        if (!Ready) return;
        game.clock.Restore(game.clock.Day, hour);
        message = hour < 18 ? "낮으로 변경했습니다." : "밤으로 변경했습니다.";
    }

    private void Teleport(Vector2 point)
    {
        if (!Ready || game.player == null) return;
        if (!TryGetLanding(game.player, point, out var landing, out var reason))
        {
            message = reason;
            return;
        }
        var vehicle = ForestVehicle.Mounted(game);
        if (vehicle != null) vehicle.ReleaseRider(false);
        game.player.ResetPosition(landing, game.player.transform.rotation);
        game.tool?.contactLimiter?.ResetContact();
        message = $"이동 완료 · X {point.x:0.0}, Z {point.y:0.0}";
    }

    internal static bool TryGetLanding(ForestPlayerController player, Vector2 point, out Vector3 landing, out string reason)
    {
        landing = default;
        reason = "맵 안의 비어 있는 지면을 지정하세요.";
        if (player == null || !float.IsFinite(point.x) || !float.IsFinite(point.y)) return false;
        var boundary = GameObject.Find("World Boundary and Horizon");
        if (boundary != null)
        {
            bool inside = false;
            foreach (var wall in boundary.transform.Find("Invisible Perimeter").GetComponentsInChildren<BoxCollider>())
            {
                // Boundary modules overlap by 1m at both ends; use their logical edges for the polygon.
                float half = (wall.size.x - 2f) * .5f;
                var a = wall.transform.TransformPoint(wall.center + Vector3.left * half);
                var b = wall.transform.TransformPoint(wall.center + Vector3.right * half);
                if ((a.z > point.y) != (b.z > point.y) && point.x < (b.x - a.x) * (point.y - a.z) / (b.z - a.z) + a.x)
                    inside = !inside;
            }
            if (!inside) { reason = "외곽 경계 밖으로 이동할 수 없습니다."; return false; }
        }
        float ground = float.NegativeInfinity;
        foreach (var hit in Physics.RaycastAll(new Vector3(point.x, 150, point.y), Vector3.down, 300, ~0, QueryTriggerInteraction.Ignore))
            if (IsGround(hit.collider)) ground = Mathf.Max(ground, hit.point.y);
        if (float.IsNegativeInfinity(ground)) return false;
        landing = new Vector3(point.x, ground + .06f, point.y);
        var controller = player.GetComponent<CharacterController>();
        if (controller == null) return false;
        Vector3 center = landing + controller.center;
        float offset = Mathf.Max(0f, controller.height * .5f - controller.radius);
        foreach (var collider in Physics.OverlapCapsule(center + Vector3.up * offset, center - Vector3.up * offset,
                     controller.radius, ~0, QueryTriggerInteraction.Ignore))
            if (!collider.transform.IsChildOf(player.transform) && !IsGround(collider))
            {
                reason = "건물·울타리·바위와 겹칩니다. 가까운 빈 곳을 지정하세요.";
                return false;
            }
        reason = null;
        return true;
    }


    private static bool IsGround(Collider collider)
    {
        return collider.name.StartsWith("COL_SpringTerrain_", StringComparison.Ordinal) ||
               collider.name == "COL_RM_WalkableFloor";
    }
}
