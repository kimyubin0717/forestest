using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 시스템 간 상태 일관성·중단/복구·반복 누적·판정 일치·프레임 시간을 실제 Play에서 확인하는 개발 전용 검사.
/// 저장은 Verification 폴더의 검사 전용 경로로만 한다(실제 세이브를 쓰지 않음).
/// 실행: ForestConsistencyVerification.Begin() (Edit 모드에서).
/// </summary>
[InitializeOnLoad]
public static class ForestConsistencyVerification
{
    const string Key = "Forest.Consistency.Verifying", RunKey = "Forest.Consistency.Run";
    public const string Folder = "C:/work/forest/Verification/Consistency20261203";
    sealed class Result { public string id, area, verdict, criterion, evidence; }
    static readonly List<Result> results = new List<Result>();
    static readonly List<string> log = new List<string>();
    static IEnumerator routine;
    static float waitUntil;
    static int frames;
    static ForestGameSession game;
    static string savePath;

    static ForestConsistencyVerification() { EditorApplication.update += Tick; }

    public static void Begin(int run = 1)
    {
        if (Application.isPlaying) throw new InvalidOperationException("Edit 모드에서 시작하세요.");
        SessionState.SetInt(RunKey, run);
        SessionState.SetBool(Key, true); EditorApplication.isPlaying = true;
    }

    static void Record(string id, string area, bool? pass, string criterion, string evidence)
    {
        results.Add(new Result { id = id, area = area, verdict = pass == null ? "미검증" : pass.Value ? "통과" : "실패", criterion = criterion, evidence = evidence });
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying || EditorApplication.isCompiling) return;
        Application.runInBackground = true; EditorApplication.QueuePlayerLoopUpdate();
        if (++frames < 30) return;
        if (Time.realtimeSinceStartup < waitUntil) return;
        try
        {
            if (routine == null) routine = Run();
            if (!routine.MoveNext()) { Finish(null); return; }
            if (routine.Current is float seconds) waitUntil = Time.realtimeSinceStartup + seconds;
        }
        catch (Exception e) { Finish(e); }
    }

    static void Finish(Exception error)
    {
        int run = SessionState.GetInt(RunKey, 1);
        Directory.CreateDirectory(Folder);
        var md = new StringBuilder();
        md.AppendLine("# 일관성 검사 실행 " + run + " · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        md.AppendLine();
        md.AppendLine("Unity " + Application.unityVersion + " · Editor Play · 씬 " + (game != null ? game.gameObject.scene.name : "?") + " · 검사 저장 경로 " + savePath);
        md.AppendLine(error == null ? "실행 완료" : "중단: " + error);
        md.AppendLine();
        md.AppendLine("| ID | 영역 | 판정 | 기준 | 증거 |");
        md.AppendLine("|---|---|---|---|---|");
        foreach (var r in results) md.AppendLine("| " + r.id + " | " + r.area + " | " + r.verdict + " | " + Esc(r.criterion) + " | " + Esc(r.evidence) + " |");
        md.AppendLine();
        md.AppendLine("## 로그");
        foreach (var l in log) md.AppendLine("- " + l);
        File.WriteAllText(Folder + "/run-" + run + ".md", md.ToString());
        routine = null; results.Clear(); log.Clear(); frames = 0; game = null;
        SessionState.SetBool(Key, false); EditorApplication.isPlaying = false;
    }
    static string Esc(string s) => (s ?? "").Replace("|", "/").Replace("\n", " ");

    // ───────────── helpers ─────────────
    static ForestResourcePickup[] Drops() => UnityEngine.Object.FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None).Where(d => d.game == game && d.isActiveAndEnabled && d.amount > 0).ToArray();
    static int DropAmount(ForestResource item) => Drops().Where(d => d.item == item).Sum(d => d.amount);
    static object Field(object o, string name) => o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(o);
    static void SetField(object o, string name, object v) => o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(o, v);
    static ForestWorkTree FreshTree() => game.trees.First(t => t != null && t.GetComponent<ForestTreeWork>() != null && !t.Completed && t.workCollider != null && t.workCollider.enabled);
    static ForestCropPlant Plant() => game.farm.Plants.OrderBy(p => ForestCheckpoint.StableId(p.transform)).First();
    static void SetGrowth(ForestCropPlant plant, int phase, float remaining) => plant.RestoreGrowth(new ForestFarmProgress.PlotState { id = ForestCheckpoint.StableId(plant.transform), phase = phase, remaining = remaining, growthVersion = 1 });
    static IEnumerable<float> Frames(int n) { for (int i = 0; i < n; i++) yield return 0f; }
    static void Pickup(Vector3 offset, ForestResource item, int amount, out ForestResourcePickup drop)
    {
        Vector3 floor = game.player.transform.position + Vector3.up * .1f + offset;   // bob centre = player + 0.3m (pickup reference)
        drop = ForestResourcePickup.Spawn(game, item, amount, floor);
    }
    static string Snapshot(ForestCheckpoint.Data d)
    {
        var sb = new StringBuilder();
        sb.Append("money=" + d.money + ";debt=" + d.debt + ";jobs=" + d.jobs + ";sel=" + d.selectedSlot + ";eq=" + d.equipped);
        sb.Append(";owned=" + string.Join("", d.owned.Select(b => b ? "1" : "0")) + ";equip=" + string.Join(",", d.equipmentTools ?? new int[0]));
        sb.Append(";bag=" + string.Join(",", d.bag.Where(s => s != null && s.count > 0).Select(s => s.item + "x" + s.count)));
        sb.Append(";drops=" + string.Join(",", d.drops.OrderBy(x => x.item).ThenBy(x => x.amount).Select(x => x.item + "x" + x.amount)));
        sb.Append(";work=" + string.Join(",", d.work.Where(w => w.progress > 0 || w.completed || w.prepared).Select(w => w.id.GetHashCode() + ":" + w.progress + (w.completed ? "C" : "") + (w.prepared ? "P" : ""))));
        sb.Append(";plots=" + (d.farming == null ? "null" : string.Join(",", d.farming.plots.Where(p => p.phase != 3).Select(p => p.id.GetHashCode() + ":" + p.phase))));
        sb.Append(";quests=" + (d.quests == null ? "null" : d.quests.events.ToString()));
        return sb.ToString();
    }

    // ───────────── checks ─────────────
    static IEnumerator Run()
    {
        game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
        Directory.CreateDirectory(Folder);
        savePath = Folder + "/verify-save-run" + SessionState.GetInt(RunKey, 1) + ".json";
        SetField(game.checkpoint, "verificationPath", savePath);
        if (game.checkpoint.SavePath != savePath) throw new Exception("검사 저장 경로 전환 실패 · 실제 세이브 보호를 위해 중단");
        game.StartGame();
        yield return 1.5f;
        game.view.CaptureCursor();
        log.Add("시작 위치 " + game.player.transform.position.ToString("F2") + " · 상태 " + game.State);

        // ── C01 보상 1회 · 같은 휘두르기 중복 금지 · 완료 후 타격 금지 ──
        {
            game.GrantTool(0); game.SelectSlot(0);
            var tree = FreshTree(); var yi = tree.GetComponent<ForestResourceYield>();
            int jobs0 = game.CompletedJobs, bag0 = game.resources.Count(yi.item), drop0 = DropAmount(yi.item);
            int stroke = 900000, valid = 0, duplicateAccepted = 0;
            while (!tree.Completed && valid < 100)
            {
                if (tree.TryHit(stroke)) valid++;
                if (tree.TryHit(stroke)) duplicateAccepted++;
                stroke++;
            }
            bool afterDone = tree.TryHit(stroke + 1);
            int gained = game.resources.Count(yi.item) - bag0 + DropAmount(yi.item) - drop0;
            Record("C01", "작업 보상", tree.Completed && duplicateAccepted == 0 && !afterDone && game.CompletedJobs == jobs0 + 1 && gained == yi.amount && !tree.workCollider.enabled,
                "같은 stroke 재타격 0회 인정, 완료 후 타격 거부, 작업 완료 +1, 획득량=yi.amount(" + yi.amount + "), 완료 후 충돌체 꺼짐",
                "필요 타격 " + tree.requiredHits + ", 유효 " + valid + ", 중복 인정 " + duplicateAccepted + ", 완료 후 인정 " + afterDone + ", jobs " + jobs0 + "→" + game.CompletedJobs + ", 획득 " + gained + ", 충돌체 " + tree.workCollider.enabled);
        }

        // ── C02 픽업 거리·시간 경계 ──
        {
            var start = game.player.transform.position;
            Pickup(new Vector3(.5f, 0, 0), ForestResource.Stone, 1, out var early);
            Pickup(new Vector3(0, 0, 1.64f), ForestResource.Stone, 1, out var inside);
            Pickup(new Vector3(0, 0, -1.66f), ForestResource.Stone, 1, out var outside);
            yield return .45f;
            bool earlyKept = early != null && early.amount == 1;
            yield return .55f;
            float moved = Vector3.Distance(start, game.player.transform.position);
            bool earlyTaken = early == null, insideTaken = inside == null, outsideKept = outside != null && outside.amount == 1;
            float dOut = outside != null ? Vector3.Distance(game.player.transform.position + Vector3.up * .3f, outside.transform.position) : -1;
            Record("C02", "획득 경계", earlyKept && earlyTaken && insideTaken && outsideKept && moved < .05f,
                "반경 1.65m(플레이어+0.3m 기준) 안·생성 0.65초 후만 획득. 허용 오차: 둥실 이동 ±0.035m → 거리 오차 ≤0.0004m",
                "0.45초 시점 근접 드롭 유지 " + earlyKept + ", 1.0초 시점 획득 " + earlyTaken + ", 1.64m 획득 " + insideTaken + ", 1.66m 유지 " + outsideKept + "(실측 " + dOut.ToString("F4") + "m), 플레이어 이동 " + moved.ToString("F3") + "m");
            if (outside != null) UnityEngine.Object.Destroy(outside.gameObject);
        }

        // ── C03 가방 가득 참 · 드롭 보존 · 저장 포함 ──
        {
            var keep = game.resources.slots.Select(s => s == null ? null : new ForestResourceInventory.Stack { item = s.item, count = s.count }).ToArray();
            for (int i = 0; i < ForestResourceInventory.Capacity; i++) game.resources.slots[i] = new ForestResourceInventory.Stack { item = ForestResource.Stone, count = ForestResourceInventory.StackLimit };
            Pickup(new Vector3(.3f, 0, 0), ForestResource.Wood, 3, out var blocked);
            yield return 1f;
            bool kept = blocked != null && blocked.amount == 3; int keptAmount = blocked != null ? blocked.amount : 0;
            var captured = game.checkpoint.Capture("검사");
            bool inSave = captured.drops.Any(d => d.item == ForestResource.Wood && d.amount == 3);
            game.resources.slots[0] = null;
            yield return .3f;
            bool collected = blocked == null && game.resources.Count(ForestResource.Wood) >= 3;
            Record("C03", "획득 경계", kept && inSave && collected,
                "가방이 가득 차면 드롭 수량 유지·저장에 포함, 공간이 생기면 즉시 획득",
                "가득 참 1초 후 수량 " + keptAmount + ", 저장 포함 " + inSave + ", 한 칸 비운 뒤 획득 " + collected);
            game.resources.slots = keep;
        }

        // ── C04 일시정지 중 진행 금지(작물 타이머·드롭·타격) ──
        {
            var plant = Plant(); SetGrowth(plant, 2, 5f);
            Pickup(new Vector3(.3f, 0, 0), ForestResource.Stone, 1, out var paused);
            game.Pause();
            yield return 1.2f;
            float remaining = plant.RemainingSeconds;
            bool dropKept = paused != null && paused.amount == 1;
            game.GrantTool(0); var tree = FreshTree(); bool hit = tree.TryHit(800000);
            game.Resume(); game.view.CaptureCursor();
            yield return 1.2f;
            float after = plant.RemainingSeconds;
            Record("C04", "중단·복구", Mathf.Approximately(remaining, 5f) && dropKept && !hit && after < 5f && paused == null,
                "Pause 동안 작물 30초 타이머·자동 획득·타격 정지, 재개 후 진행",
                "Pause 1.2초 후 남은 시간 " + remaining.ToString("F2") + "s, 드롭 유지 " + dropKept + ", 타격 인정 " + hit + ", 재개 1.2초 후 " + after.ToString("F2") + "s, 드롭 획득 " + (paused == null));
        }

        // ── C05 새 게임 시작이 진행 중 타이머를 취소 ──
        {
            var plant = Plant(); SetGrowth(plant, 2, .4f);
            var tree = FreshTree(); game.GrantTool(0); game.SelectSlot(0); int s = 700000; while (!tree.Completed) tree.TryHit(s++);
            Pickup(new Vector3(.3f, 0, 0), ForestResource.Stone, 1, out _);
            game.StartGame(); game.view.CaptureCursor();
            yield return 1.0f;
            bool grownRecorded = game.quests.Has("grown");
            bool resetTree = !tree.Completed && tree.Progress == 0 && tree.workCollider.enabled;
            Record("C05", "지연 실행", !grownRecorded && plant.Mature && resetTree && Drops().Length == 0,
                "StartGame 이후 이전 판의 0.4초 남은 성장 완료·드롭·완료 상태가 나타나지 않음",
                "1초 후 grown 기록 " + grownRecorded + ", 작물 성숙(초기값) " + plant.Mature + ", 나무 초기화 " + resetTree + ", 남은 드롭 " + Drops().Length);
        }

        // ── C06/C07 저장→불러오기 순서 변경 (드롭 미회수/회수) ──
        foreach (bool collectBeforeSave in new[] { false, true })
        {
            game.StartGame(); game.view.CaptureCursor(); yield return 1.0f;
            game.GrantTool(0); game.SelectSlot(0);
            var tree = FreshTree(); var yi = tree.GetComponent<ForestResourceYield>(); int s = 600000 + (collectBeforeSave ? 1000 : 0);
            while (!tree.Completed) tree.TryHit(s++);
            var plant = Plant(); SetGrowth(plant, 2, 20f);
            if (collectBeforeSave) foreach (var d in Drops()) d.TryCollect();
            game.wallet.Restore(1234, game.Debt, game.CompletedJobs);
            if (!game.checkpoint.SaveProgress("일관성 검사")) throw new Exception("검사 저장 실패");
            string before = Snapshot(JsonUtility.FromJson<ForestCheckpoint.Data>(File.ReadAllText(savePath)));
            // 저장 뒤 상태를 흐트러뜨림: 돈·추가 드롭·다른 나무 진행
            game.wallet.Restore(1, game.Debt, game.CompletedJobs);
            Pickup(new Vector3(8, 0, 8), ForestResource.Stone, 5, out _);
            FreshTree().TryHit(s + 50);
            game.Pause();
            float loadStarted = Time.realtimeSinceStartup, loadFrame = Time.unscaledTime;   // growth ticks with frame deltas from this frame's start
            bool loaded = game.checkpoint.Load();
            float loadSeconds = Time.realtimeSinceStartup - loadStarted;
            yield return .2f;
            float sinceLoad = Time.unscaledTime - loadFrame;
            string after = Snapshot(game.checkpoint.Capture("일관성 검사"));
            int woodDrops = DropAmount(yi.item), stoneDrops = DropAmount(ForestResource.Stone);
            Record(collectBeforeSave ? "C07" : "C06", "저장 일관성", loaded && before == after && stoneDrops == 0 && woodDrops == (collectBeforeSave ? 0 : yi.amount) && Mathf.Abs(plant.RemainingSeconds - (20f - sinceLoad)) < .05f,
                (collectBeforeSave ? "획득→저장" : "저장(드롭 미회수)") + "→상태 변경→불러오기 후 저장 시점과 동일, 저장 이후 생긴 드롭 제거, 미회수 드롭은 1회만 복원, 작물 남은 시간=저장값 20s−불러오기 프레임 이후 프레임 시간 합(±0.05s, Time.unscaledTime 기준)",
                "불러오기 " + loaded + "(" + (loadSeconds * 1000).ToString("F0") + "ms, 이후 경과 " + sinceLoad.ToString("F2") + "s)" + ", 스냅샷 일치 " + (before == after) + (before == after ? "" : " [저장 " + before + "] [복원 " + after + "]") + ", 목재 드롭 " + woodDrops + ", 이후 돌 드롭 " + stoneDrops + ", 작물 남은 " + plant.RemainingSeconds.ToString("F2") + "s");
            game.view.CaptureCursor();
        }

        // ── C08 같은 저장을 연속 두 번 불러와도 드롭·보상 중복 없음 ──
        {
            game.Pause(); game.checkpoint.Load(); yield return .2f; game.Pause(); game.checkpoint.Load(); yield return .2f;
            int wood = DropAmount(ForestResource.Wood);
            var data = JsonUtility.FromJson<ForestCheckpoint.Data>(File.ReadAllText(savePath));
            int expected = data.drops.Where(d => d.item == ForestResource.Wood).Sum(d => d.amount);
            Record("C08", "저장 일관성", wood == expected && game.Money == data.money && game.CompletedJobs == data.jobs,
                "연속 불러오기 2회 후 드롭·돈·작업 수가 저장 파일과 같음",
                "목재 드롭 " + wood + "/" + expected + ", 돈 " + game.Money + "/" + data.money + ", 작업 " + game.CompletedJobs + "/" + data.jobs);
            game.view.CaptureCursor();
        }

        // ── C09 불러오기가 진행 중 작물 타이머를 저장 값으로 교체(옛 타이머 지연 완료 없음) ──
        {
            var plant = Plant(); var data = JsonUtility.FromJson<ForestCheckpoint.Data>(File.ReadAllText(savePath));
            var savedPlot = data.farming.plots.First(p => p.id == ForestCheckpoint.StableId(plant.transform));
            SetGrowth(plant, 2, .3f);
            game.Pause(); game.checkpoint.Load(); game.view.CaptureCursor();
            yield return 1.0f;
            Record("C09", "지연 실행", plant.RemainingSeconds > savedPlot.remaining - 2f && !plant.Mature,
                "불러오기 직전 0.3초 남았던 성장은 사라지고 저장된 남은 시간(" + savedPlot.remaining.ToString("F1") + "s)부터 진행",
                "1초 후 남은 " + plant.RemainingSeconds.ToString("F2") + "s, 성숙 " + plant.Mature);
        }

        // ── C10 포털 이동 페이드 중 상태 ──
        {
            var ui = UnityEngine.Object.FindObjectsByType<ForestGameUI>(FindObjectsSortMode.None).FirstOrDefault(u => u.game == game);
            int moves = 0;
            bool started = ui != null && ui.StartTravel(() => { moves++; return true; });
            bool controlDuring = game.CanControl, secondStart = ui != null && ui.StartTravel(() => { moves += 10; return true; });
            yield return .6f;
            Record("C10", "맵 전환", started && !controlDuring && !secondStart && moves == 1 && !ForestGameUI.Loading,
                "이동 페이드 동안 조작 불가·중복 이동 요청 거부·이동 1회·종료 후 Loading 해제",
                "시작 " + started + ", 중 조작 " + controlDuring + ", 중복 요청 수락 " + secondStart + ", 이동 실행 " + moves + "회, 종료 후 Loading " + ForestGameUI.Loading);
        }

        // ── C11 반복 실행 누적 (새 게임+불러오기 10회) ──
        {
            var samples = new List<string>(); long[] mem = new long[11]; int[] go = new int[11], mats = new int[11], meshes = new int[11], audio = new int[11], drops = new int[11];
            for (int i = 0; i <= 10; i++)
            {
                if (i > 0) { game.StartGame(); yield return .4f; game.Pause(); game.checkpoint.Load(); yield return .6f; }
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                yield return .1f;
                mem[i] = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                go[i] = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                mats[i] = Resources.FindObjectsOfTypeAll<Material>().Length;
                meshes[i] = Resources.FindObjectsOfTypeAll<Mesh>().Length;
                audio[i] = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                drops[i] = Drops().Length;
            }
            var changed = typeof(ForestAudioSettings).GetField("Changed", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as Delegate;
            string series(int[] a) => string.Join("→", a);
            bool flat(int[] a) => a.Skip(2).Max() - a.Skip(2).Min() <= Math.Max(2, a[2] / 200);
            bool memFlat = mem.Skip(2).Max() - mem.Skip(2).Min() < 64L * 1024 * 1024;
            Record("C11", "반복 누적", flat(go) && flat(mats) && flat(meshes) && flat(audio) && flat(drops) && memFlat,
                "2회차 이후 GameObject·Material·Mesh·AudioSource·드롭 수 변동 ≤0.5%(최소 2), Mono 메모리 변동 <64MB",
                "GameObject " + series(go) + " / Material " + series(mats) + " / Mesh " + series(meshes) + " / AudioSource " + series(audio) + " / 드롭 " + series(drops) + " / Mono MB " + string.Join("→", mem.Select(m => (m / 1048576).ToString())) + " / Audio.Changed 구독 " + (changed == null ? 0 : changed.GetInvocationList().Length));
            game.view.CaptureCursor();
        }

        // ── C12 QA 관리자 이동 vs 정상 진입 ──
        {
            var qa = typeof(ForestQaWindow).GetMethod("TryGetLanding", BindingFlags.Static | BindingFlags.NonPublic);
            var cc = game.player.GetComponent<CharacterController>();
            var lines = new List<string>(); bool allOk = true;
            foreach (var p in new[] { new Vector2(0, -19), new Vector2(-100, 0), new Vector2(0, 159), new Vector2(106, 0) })
            {
                var args = new object[] { game.player, p, null, null };
                bool ok = (bool)qa.Invoke(null, args);
                if (!ok) { lines.Add(p + " 거부: " + args[3]); allOk = false; continue; }
                var landing = (Vector3)args[2];
                game.player.ResetPosition(landing, game.player.transform.rotation); Physics.SyncTransforms();
                yield return .5f;
                float drop = landing.y - game.player.transform.position.y;
                bool grounded = Physics.Raycast(game.player.transform.position + Vector3.up * .2f, Vector3.down, out var floor, .6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool topCover = Physics.Raycast(new Vector3(p.x, 150, p.y), Vector3.down, out var top, 300, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && top.point.y > landing.y + 2f && top.point.y < 140;
                lines.Add(p + " 착지 y " + landing.y.ToString("F2") + ", 0.5초 후 낙하 " + drop.ToString("F2") + "m, 바닥 " + (grounded ? floor.collider.name : "없음") + (topCover ? ", 위쪽 덮개 " + top.collider.name + " y " + top.point.y.ToString("F1") : ""));
                if (!grounded || drop > .3f) allOk = false;
            }
            // 정상 진입: 광산 입구 귀환(Home)과 같은 경로
            game.expedition.mine.ReturnToEntrance(); Physics.SyncTransforms(); yield return .5f;
            var normal = game.player.transform.position;
            bool normalGround = Physics.Raycast(normal + Vector3.up * .2f, Vector3.down, out var nf, .6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            lines.Add("정상 광산 귀환 위치 " + normal.ToString("F2") + " 바닥 " + (normalGround ? nf.collider.name : "없음"));
            Record("C12", "관리자 경로", allOk && normalGround,
                "QA 이동 4곳 모두 지면 착지(0.5초 낙하 ≤0.3m, 0.6m 아래 바닥), 정상 귀환도 지면",
                string.Join(" ; ", lines));
        }

        // ── C13 작업 대상 시각 모델 vs 판정 충돌체 ──
        {
            int checkedCount = 0; var bad = new List<string>();
            foreach (var t in game.trees.Where(t => t != null && t.workCollider != null && t.visual != null))
            {
                // Inactive renderers report empty bounds: only compare visuals that are currently shown.
                var rs = t.visual.GetComponentsInChildren<Renderer>(false).Where(r => !(r is ParticleSystemRenderer) && r.enabled).ToArray();
                if (!t.visual.activeInHierarchy || rs.Length == 0) continue;
                bool colEnabled = t.workCollider.enabled;
                var vb = rs[0].bounds; foreach (var r in rs) vb.Encapsulate(r.bounds);
                t.workCollider.enabled = true; var cb = t.workCollider.bounds; t.workCollider.enabled = colEnabled;
                checkedCount++;
                Vector2 vc = new Vector2(vb.center.x, vb.center.z), ccen = new Vector2(cb.center.x, cb.center.z);
                float horizontal = Vector2.Distance(vc, ccen), allowed = Mathf.Max(vb.extents.x, vb.extents.z) + .25f;
                bool inside = cb.min.y < vb.max.y + .05f && cb.max.y > vb.min.y - .05f;
                if (horizontal > allowed || !inside) bad.Add(t.name + " 수평 " + horizontal.ToString("F2") + "/" + allowed.ToString("F2") + "m, 높이겹침 " + inside);
            }
            var body = game.player.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name.Contains("Body") || r.name.Contains("Big")).ToArray();
            var cc = game.player.GetComponent<CharacterController>();
            string bodyInfo = body.Length == 0 ? "몸 렌더러 없음" : "몸 높이 " + body.Select(b => b.bounds.size.y).Max().ToString("F2") + "m vs 캡슐 " + cc.height + "m, 몸 폭 " + body.Select(b => Mathf.Max(b.bounds.size.x, b.bounds.size.z)).Max().ToString("F2") + "m vs 지름 " + (cc.radius * 2) + "m";
            Record("C13", "판정 일치", bad.Count == 0,
                "작업 충돌체 중심이 시각 모델 수평 범위(+0.25m) 안, 높이가 겹침",
                "검사 " + checkedCount + "개, 불일치 " + bad.Count + (bad.Count > 0 ? ": " + string.Join("; ", bad.Take(8)) : "") + " · 플레이어 " + bodyInfo);
        }

        // ── C14 프레임 시간 (마을 정지 화면, 같은 조건 10초) ──
        {
            game.StartGame(); float startedAt = Time.realtimeSinceStartup; game.view.CaptureCursor(); yield return 3f;
            var times = new List<float>(); float end = Time.realtimeSinceStartup + 10f, worstAt = 0, worst = 0;
            while (Time.realtimeSinceStartup < end) { float ms = Time.unscaledDeltaTime * 1000f; times.Add(ms); if (ms > worst) { worst = ms; worstAt = Time.realtimeSinceStartup - startedAt; } yield return 0f; }
            log.Add("C14 최대 프레임 " + worst.ToString("F1") + "ms · StartGame 후 " + worstAt.ToString("F2") + "초");
            times.Sort();
            float median = times[times.Count / 2], p99 = times[(int)(times.Count * .99f)], max = times[times.Count - 1];
            int over33 = times.Count(t => t > 33.3f);
            Record("C14", "성능", null,
                "목표 성능 문서 기준 없음(기준 미정). 참고값: 기존 보고서의 33ms 초과 프레임 0, 로딩 해제 25ms",
                "에디터 Play·마을 시작점 정지 10초 " + times.Count + "프레임: 중앙 " + median.ToString("F2") + "ms, p99 " + p99.ToString("F2") + "ms, 최대 " + max.ToString("F2") + "ms, 33ms 초과 " + over33 + "회 (에디터 측정·MCP 호출 없음)");
        }

        // ── C15 같은 조건에서 프로파일러로 가장 긴 프레임의 원인 표본 ──
        {
            UnityEditorInternal.ProfilerDriver.ClearAllFrames();
            UnityEditorInternal.ProfilerDriver.enabled = true;
            game.StartGame(); game.view.CaptureCursor();   // same condition as C14: right after a new run
            yield return 13f;
            UnityEditorInternal.ProfilerDriver.enabled = false;
            int first = UnityEditorInternal.ProfilerDriver.firstFrameIndex, last = UnityEditorInternal.ProfilerDriver.lastFrameIndex;
            var spikes = new List<KeyValuePair<int, float>>();
            for (int f = first; f <= last; f++)
                using (var raw = UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(f, 0))
                    if (raw != null && raw.valid) spikes.Add(new KeyValuePair<int, float>(f, raw.frameTimeMs));
            var elapsedAt = new Dictionary<int, float>(); float acc = 0; foreach (var s in spikes) { acc += s.Value; elapsedAt[s.Key] = acc / 1000f; }
            var top = spikes.OrderByDescending(s => s.Value).Take(3).ToArray();
            var lines = new List<string>();
            foreach (var spike in top)
                using (var view = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(spike.Key, 0, UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime, false))
                {
                    if (view == null || !view.valid) continue;
                    // Collect every sample's self time and report the largest contributors.
                    var all = new List<KeyValuePair<string, float>>(); var stack = new Stack<int>(); stack.Push(view.GetRootItemID()); var kids = new List<int>();
                    while (stack.Count > 0)
                    {
                        int id = stack.Pop(); view.GetItemChildren(id, kids);
                        foreach (int k in kids) { all.Add(new KeyValuePair<string, float>(view.GetItemName(k), view.GetItemColumnDataAsFloat(k, UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime))); stack.Push(k); }
                    }
                    float gc = 0; foreach (var kv in all) if (kv.Key.StartsWith("GC.Collect")) gc += kv.Value;
                    lines.Add("프레임 " + spike.Key + "(기록 시작 후 " + elapsedAt[spike.Key].ToString("F2") + "초) " + spike.Value.ToString("F1") + "ms: " + string.Join(", ", all.GroupBy(a => a.Key).Select(g => new { g.Key, t = g.Sum(x => x.Value) }).OrderByDescending(x => x.t).Take(5).Select(x => x.Key + " " + x.t.ToString("F1"))) + (gc > 0 ? " · GC.Collect " + gc.ToString("F1") + "ms" : ""));
                }
            var sorted = spikes.Select(s => s.Value).OrderBy(v => v).ToArray();
            Record("C15", "성능", null,
                "C14와 같은 조건(StartGame 직후부터 13초, 마을 정지) + 프로파일러 기록. 원인 표본 수집용(프로파일러 부하 포함)",
                "기록 " + sorted.Length + "프레임, 중앙 " + (sorted.Length > 0 ? sorted[sorted.Length / 2].ToString("F2") : "-") + "ms; 상위 프레임 self time 상위 5 → " + string.Join(" ; ", lines));
        }
        yield return 0f;
    }
}
