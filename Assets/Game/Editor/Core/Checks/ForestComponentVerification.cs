using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 분리한 컴포넌트의 게임 흐름을 임시 additive 씬에서 검증합니다.
/// 사용자 씬을 저장하거나 Play 모드를 전환하지 않습니다.
/// </summary>
public static class ForestComponentVerification
{
    [Serializable]
    private sealed class Report
    {
        public bool success;
        public int passedCount;
        public List<string> passed = new List<string>();
        public string failure;
    }

    private sealed class Rig
    {
        public GameObject anchor;
        public ForestGameSession game;
        public ForestPlayerController player;
        public ForestFirstPersonTool tool;
        public ForestToolPickup pickup;
        public Vector3 spawn;
        public readonly List<ForestWorkTree> targets = new List<ForestWorkTree>();
    }

    public static string Run()
    {
        if (Application.isPlaying)
            throw new InvalidOperationException("컴포넌트 검증은 편집 모드에서 실행하세요.");

        var report = new Report();
        Scene originalScene = SceneManager.GetActiveScene();
        Scene temporaryScene = default(Scene);
        GameObject anchor = null;
        CursorLockMode originalLock = Cursor.lockState;
        bool originalCursorVisible = Cursor.visible;

        try
        {
            temporaryScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temporaryScene);
            anchor = new GameObject("__ForestComponentVerification_" + Guid.NewGuid().ToString("N"));

            VerifyWallet(anchor.transform, report);
            Rig rig = CreateRig(anchor);
            VerifyMenusAndShop(rig, report);
            VerifyToolPresentation(rig, report);
            VerifyWorkObjects(rig, report);
            VerifyPhysicalContact(rig, report);
            VerifyRenewal(rig, report);
            VerifyRestart(rig, report);
            report.success = true;
        }
        catch (Exception exception)
        {
            Exception actual = exception is TargetInvocationException && exception.InnerException != null
                ? exception.InnerException
                : exception;
            report.failure = actual.ToString();
        }
        finally
        {
            // 씬 이름은 바뀔 수 있으므로 고유 테스트 오브젝트가 속한 씬을 우선합니다.
            Scene sceneToClose = anchor != null ? anchor.scene : temporaryScene;
            if (originalScene.IsValid() && originalScene.isLoaded)
                SceneManager.SetActiveScene(originalScene);
            if (sceneToClose.IsValid() && sceneToClose.isLoaded && sceneToClose != originalScene)
                EditorSceneManager.CloseScene(sceneToClose, true);

            // 테스트 플레이어의 OnDisable이 커서를 해제한 뒤 원래 상태를 복원합니다.
            Cursor.lockState = originalLock;
            Cursor.visible = originalCursorVisible;
        }

        report.passedCount = report.passed.Count;
        return JsonUtility.ToJson(report, true);
    }

    private static void VerifyWallet(Transform parent, Report report)
    {
        var wallet = Child("Wallet Unit", parent).AddComponent<ForestWallet>();
        wallet.initialMoney = 500;
        wallet.initialDebt = 800;
        wallet.ResetBalance();
        Check(wallet.Money == 500 && wallet.Debt == 800 && wallet.CompletedJobs == 0,
            "지갑 초기 금액/부채", report);

        wallet.CreditSale(125);
        Check(wallet.Money == 625 && wallet.CompletedJobs == 0, "판매 수익은 작업 횟수를 늘리지 않음", report);
        wallet.TrySpend(-100);
        Check(wallet.Money == 625, "음수 지출로 돈이 늘어나지 않음", report);
        Check(!wallet.TrySpend(1000) && wallet.Money == 625, "잔액 부족 지출 거부", report);
        Check(wallet.TrySpend(25) && wallet.Money == 600, "정상 지출", report);
        Check(wallet.Repay(100) == 100 && wallet.Money == 500 && wallet.Debt == 700,
            "일부 부채 상환", report);
        Check(wallet.Repay(int.MaxValue) == 500 && wallet.Money == 0 && wallet.Debt == 200,
            "상환액을 잔액으로 제한", report);
        Check(wallet.Repay(-10) == 0 && wallet.Money == 0 && wallet.Debt == 200,
            "음수 상환 거부", report);
        wallet.CreditSale(-100);
        Check(wallet.Money == 0, "음수 작업 보상을 0으로 제한", report);

        wallet.initialMoney = -1;
        wallet.initialDebt = -1;
        wallet.ResetBalance();
        Check(wallet.Money == 0 && wallet.Debt == 0 && wallet.CompletedJobs == 0,
            "음수 초기값을 0으로 제한하고 횟수 초기화", report);
    }

    private static Rig CreateRig(GameObject anchor)
    {
        var rig = new Rig { anchor = anchor, spawn = new Vector3(5000f, 1000f, 5000f) };
        Child("Test Directional Light", anchor.transform).AddComponent<Light>().type = LightType.Directional;
        GameObject playerObject = Child("Player", anchor.transform);
        playerObject.transform.position = rig.spawn;
        rig.player = playerObject.AddComponent<ForestPlayerController>();
        var view = playerObject.AddComponent<ForestFirstPersonView>();
        rig.tool = playerObject.AddComponent<ForestFirstPersonTool>();
        rig.tool.interaction = playerObject.GetComponent<ForestToolInteraction>();
        rig.tool.stroke = playerObject.GetComponent<ForestToolStroke>();
        rig.tool.presentation = playerObject.GetComponent<ForestToolPresentation>();
        rig.tool.interaction.tool = rig.tool;
        rig.tool.stroke.tool = rig.tool;
        rig.tool.presentation.tool = rig.tool;

        var camera = Child("Main Camera", playerObject.transform).AddComponent<Camera>();
        var pivot = Child("Tool Pivot", camera.transform).transform;
        var hand = Child("Grip", pivot).transform;
        view.player = playerObject.transform;
        view.cameraPivot = camera.transform;
        view.worldBody = new Renderer[0];
        view.tool = rig.tool;
        rig.player.movementCamera = camera.transform;
        rig.player.firstPerson = true;
        rig.tool.player = rig.player;
        rig.tool.view = view;
        rig.tool.viewCamera = camera;
        rig.tool.toolPivot = pivot;
        rig.tool.rightHand = hand;

        GameObject systems = Child("Game Systems", anchor.transform);
        rig.game = systems.AddComponent<ForestGameSession>();
        rig.game.wallet = systems.AddComponent<ForestWallet>();
        rig.game.inventory = playerObject.AddComponent<ForestPlayerInventory>();
        rig.game.shop = systems.AddComponent<ForestShop>();
        rig.game.player = rig.player;
        rig.game.view = view;
        rig.game.tool = rig.tool;
        rig.game.initialMoney = 0;
        rig.game.initialDebt = 10000;
        rig.game.trees = new ForestWorkTree[0];
        rig.game.zones = new ForestWorkZone[0];
        rig.game.toolModels = new GameObject[8];
        for (int i = 0; i < 6; i++)
        {
            rig.game.toolModels[i] = Child("Held Tool " + i, pivot);
            rig.game.toolModels[i].SetActive(false);
        }

        rig.pickup = Child("Ground Axe", anchor.transform).AddComponent<ForestToolPickup>();
        rig.game.pickup = rig.pickup;
        rig.tool.heldTool = rig.game.toolModels[0];
        rig.tool.game = rig.game;
        rig.player.game = rig.game;
        view.game = rig.game;
        rig.game.inventory.tool = rig.tool;
        rig.game.shop.game = rig.game;
        rig.game.shop.inventory = rig.game.inventory;
        rig.game.shop.wallet = rig.game.wallet;
        rig.game.TransferExistingSettings();

        // 편집 모드 AddComponent는 일반 MonoBehaviour의 Start를 호출하지 않습니다.
        MethodInfo start = typeof(ForestGameSession).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
        if (start != null) start.Invoke(rig.game, null);
        return rig;
    }

    private static void VerifyMenusAndShop(Rig rig, Report report)
    {
        ForestGameSession game = rig.game;
        Check(game.State == ForestGameSession.ScreenState.Title, "시작 화면 초기 상태", report);
        game.ShowHelp();
        Check(game.State == ForestGameSession.ScreenState.Help, "도움말 화면", report);
        game.ReturnToTitle();
        game.StartGame();
        Check(game.IsPlaying && game.Money == 0 && game.Debt == 10000, "게임 시작과 잔액 초기화", report);
        game.Pause();
        Check(game.State == ForestGameSession.ScreenState.Pause, "일시정지 화면", report);
        game.Resume();
        Check(game.IsPlaying, "일시정지에서 재개", report);
        Check(!game.BuyTool(1) && game.Repay(1) == 0, "상점 밖 구매와 상환 거부", report);

        rig.pickup.Collect(rig.tool);
        Check(rig.pickup.Collected && !rig.pickup.gameObject.activeSelf && game.HasTool(0) && rig.tool.Equipped,
            "바닥 도끼 획득과 장착", report);
        // 2026-12-01 물뿌리개(8번) 추가로 도구 칸은 0~8. 범위 밖 번호만 거부 대상.
        Check(!game.SelectSlot(-1) && !game.SelectSlot(ForestPlayerInventory.SlotCount) && game.SelectedSlot == 0,
            "잘못된 슬롯 번호 거부", report);
        // 새 게임은 곡괭이(1)를 기본 지급(MINEFIX-01) → 미보유 도구 예시는 망치(3, 250).
        Check(!game.SelectSlot(3) && !rig.tool.Equipped && !game.HasTool(3), "미보유 도구 장착 거부", report);
        Check(!game.SelectSlot(7) && !rig.tool.Equipped, "빈 슬롯 장착 거부", report);
        game.SelectSlot(0);

        var merchantObject=Child("Test Merchant",rig.anchor.transform);
        merchantObject.transform.position=rig.tool.viewCamera.transform.position+rig.tool.viewCamera.transform.forward*1.8f;
        merchantObject.AddComponent<ForestMerchant>();
        merchantObject.AddComponent<BoxCollider>().size=Vector3.one*.3f;
        Physics.SyncTransforms();
        game.OpenShop();
        Check(game.State == ForestGameSession.ScreenState.Shop && !game.BuyTool(3),
            "상점 진입과 잔액 부족 구매 거부", report);
        game.wallet.CreditSale(1000);
        Check(game.BuyTool(3) && game.HasTool(3) && game.SelectedSlot == 3 && game.Money == 750,
            "망치 구매와 자동 선택", report);
        Check(!game.BuyTool(3) && !game.BuyTool(1) && !game.BuyTool(0) && !game.BuyTool(7) && game.Money == 750,
            "중복 구매/기본 곡괭이·무료 도끼 구매/빈 슬롯 구매 거부", report);
        Check(game.Repay(100) == 0 && game.Money == 750 && game.Debt == 10000,
            "상점에서 빚 상환 거부", report);
        game.Resume();
        Check(game.Repay(100) == 0 && game.Money == 750, "작업 중 부채 상환 거부", report);

        game.StartGame();
        Check(game.IsPlaying && game.Money == 0 && game.Debt == 10000 && !game.HasTool(0),
            "성공 후 다시 시작", report);
        UnityEngine.Object.DestroyImmediate(merchantObject);
    }

    private static void VerifyToolPresentation(Rig rig, Report report)
    {
        rig.game.GrantTool(0);
        rig.tool.ApplyGesture(new Vector2(10f, 20f));
        Check(rig.tool.ToolAngles == Vector2.zero && rig.tool.toolPivot.localRotation == Quaternion.identity,
            "도끼 입력 중 팔과 도구는 카메라 기준 고정 자세 유지", report);
        int money = rig.game.Money;
        rig.game.GrantTool(1);
        rig.tool.ApplyGesture(new Vector2(50f, 40f));
        Check(rig.tool.ToolAngles == Vector2.zero && rig.tool.toolPivot.localPosition == rig.tool.holdPosition,
            "곡괭이도 독립 회전과 팔 이동 없이 고정", report);
        rig.tool.ApplyGesture(new Vector2(0f, -60f));
        Check(rig.game.Money == money && rig.game.CompletedJobs == 0,
            "접촉 없는 손 움직임은 보상을 생성하지 않음", report);
        rig.tool.SetEquipped(false);
        Check(!rig.tool.Equipped && rig.tool.ToolAngles == Vector2.zero && !rig.tool.toolPivot.gameObject.activeSelf,
            "도구 넣기와 손 자세 초기화", report);
    }

    private static void VerifyWorkObjects(Rig rig, Report report)
    {
        for (int i = 0; i < 6; i++) rig.game.GrantTool(i);
        ForestWorkTree tree = Target<ForestTreeWork>(rig, "Tree", 2, 100);
        rig.game.SelectSlot(1);
        Check(!tree.TryHit(1) && tree.Progress == 0, "나무에 곡괭이 사용 거부", report);
        rig.game.SelectSlot(0);
        Check(tree.TryHit(1) && tree.Progress == 1 && !tree.TryHit(1) && tree.Progress == 1,
            "같은 휘두르기로 중복 타격 방지", report);
        Check(tree.TryHit(2) && tree.Completed && !tree.workCollider.enabled && !tree.visual.activeSelf,
            "나무 완료 시 모델과 충돌체 해제", report);
        tree.ResetWork();
        rig.game.SelectSlot(5);
        Check(tree.TryHit(3) && tree.Completed, "개량 도끼 효율 2배", report);

        VerifySimpleTarget<ForestOreWork>(rig, "Ore", 1, report);
        VerifySimpleTarget<ForestCarpentryWork>(rig, "Carpentry", 3, report);
        VerifySimpleTarget<ForestDiggingWork>(rig, "Digging", 1, report); // 삽(4) → 곡괭이(1) 통합

        ForestWorkTree farm = Target<ForestFarmWork>(rig, "Farm", 3, 120);
        farm.needsShovelPreparation = true;
        farm.preparedVisual = Child("Prepared Soil", farm.transform);
        farm.finishedVisual = Child("Crops", farm.transform);
        farm.unlockObjects = new[] { Child("Farm Detail", farm.transform) };
        farm.ResetWork();
        int beforeMoney = rig.game.Money;
        int beforeJobs = rig.game.CompletedJobs;
        rig.game.SelectSlot(2);
        Check(!farm.TryHit(100) && !farm.Prepared, "삽 준비 전 괭이 작업 차단", report);
        rig.game.SelectSlot(1);
        Hit(farm, 100, 3);
        Check(farm.Prepared && !farm.Completed && farm.Progress == 0 &&
            rig.game.Money == beforeMoney && rig.game.CompletedJobs == beforeJobs &&
            farm.preparedVisual.activeSelf && farm.unlockObjects[0].activeSelf &&
            Near(((BoxCollider)farm.workCollider).size.y, .16f), "삽 세 번으로 밭 준비·무보상·충돌체 변경", report);
        rig.game.SelectSlot(2);
        Hit(farm, 103, 3);
        Check(farm.Completed && rig.game.Money == beforeMoney &&
            rig.game.CompletedJobs == beforeJobs + 1 && farm.finishedVisual.activeSelf &&
            !farm.preparedVisual.activeSelf && !farm.workCollider.enabled && !farm.TryHit(106),
            "경작 완료와 작업 횟수 증가 · 현금 없음", report);

        VerifyPrerequisite<ForestOreWork>(rig, "Mine Entrance", "Gated Ore", 1, report);
        VerifyPrerequisite<ForestCarpentryWork>(rig, "Workshop Ground", "Gated Carpentry", 3, report);
        rig.game.trees = rig.targets.ToArray();
    }

    private static void VerifySimpleTarget<T>(Rig rig, string name, int slot, Report report)
        where T : ForestWorkBehaviour
    {
        ForestWorkTree target = Target<T>(rig, name, 2, 75);
        rig.game.SelectSlot(0);
        Check(!target.TryHit(10), name + " 잘못된 도구 차단", report);
        rig.game.SelectSlot(slot);
        int money = rig.game.Money;
        Hit(target, 10, 2);
        Check(target.Completed && rig.game.Money == money, name + " 담당 도구로 완료하되 현금 지급 없음", report);
    }

    private static void VerifyPrerequisite<T>(Rig rig, string preparationName, string workName, int slot, Report report)
        where T : ForestWorkBehaviour
    {
        ForestWorkTree preparation = Target<ForestDiggingWork>(rig, preparationName, 3, 0);
        preparation.needsShovelPreparation = true;
        preparation.preparationOnly = true;
        preparation.preparationName = preparationName;
        ForestWorkTree work = Target<T>(rig, workName, 2, 150);
        work.prerequisite = preparation;
        preparation.unlockObjects = new[] { work.gameObject };
        preparation.ResetWork();
        rig.game.SelectSlot(slot);
        Check(!work.TryHit(200) && !work.gameObject.activeSelf, workName + " 선행 삽 작업 전 차단", report);
        int money = rig.game.Money;
        int jobs = rig.game.CompletedJobs;
        rig.game.SelectSlot(1);
        Hit(preparation, 200, 3);
        Check(preparation.Prepared && preparation.Completed && !preparation.workCollider.enabled &&
            work.gameObject.activeSelf && rig.game.Money == money && rig.game.CompletedJobs == jobs,
            preparationName + " 준비 완료는 다음 작업만 해제", report);
        rig.game.SelectSlot(slot);
        Hit(work, 203, 2);
        Check(work.Completed && rig.game.Money == money, workName + " 선행 작업 후 완료", report);
    }

    private static void VerifyRestart(Rig rig, Report report)
    {
        rig.pickup.Collect(rig.tool);
        rig.player.ResetPosition(rig.spawn + new Vector3(3f, 0f, 4f), Quaternion.Euler(0f, 90f, 0f));
        rig.game.StartGame();
        bool allTargetsReset = true;
        foreach (ForestWorkTree target in rig.targets)
        {
            allTargetsReset &= !target.Prepared && !target.Completed && target.Progress == 0 &&
                target.workCollider.enabled && target.visual.activeSelf;
            if (target.preparedVisual != null) allTargetsReset &= !target.preparedVisual.activeSelf;
            if (target.finishedVisual != null) allTargetsReset &= !target.finishedVisual.activeSelf;
            if (target.unlockObjects != null)
                foreach (GameObject item in target.unlockObjects) allTargetsReset &= !item.activeSelf;
        }
        Check(allTargetsReset, "재시작 시 밭/광산/집터 준비·시각 요소·충돌체 초기화", report);
        bool inventoryReset = true;
        for (int i = 0; i < ForestPlayerInventory.SlotCount; i++) inventoryReset &= i == 1 ? rig.game.HasTool(1) : !rig.game.HasTool(i); // 곡괭이는 새 게임 기본 지급
        Check(inventoryReset && !rig.tool.OwnsAxe && rig.game.SelectedSlot == 1 &&
            !rig.pickup.Collected && rig.pickup.gameObject.activeSelf, "재시작 시 인벤토리와 바닥 도끼 초기화", report);
        Check(rig.game.Money == 0 && rig.game.Debt == 10000 && rig.game.CompletedJobs == 0,
            "재시작 시 보상/부채/작업 횟수 초기화", report);
        Check(Vector3.Distance(rig.player.transform.position, rig.spawn) < .001f && Near(rig.game.view.pitch, 6f),
            "재시작 시 플레이어 위치와 시점 복원", report);
    }

    private static void VerifyPhysicalContact(Rig rig, Report report)
    {
        AddToolMesh(rig.game.toolModels[0]);
        AddToolMesh(rig.game.toolModels[1]);
        var limiter = rig.player.gameObject.AddComponent<ForestToolContactLimiter>();
        limiter.tool = rig.tool;
        rig.tool.contactLimiter = limiter;
        rig.game.view.CaptureCursor();
        Check(rig.game.CanControl, "실제 접촉 검사에서 게임/커서 조작 활성", report);

        rig.game.SelectSlot(0);
        ForestWorkTree tree = Target<ForestTreeWork>(rig, "Contact Tree", 3, 100);
        PlaceInToolContact(rig, tree);
        Check(limiter.Blocked && limiter.ContactCollider == tree.workCollider,
            "도끼 convex 메시와 나무 BoxCollider의 실제 관통/분리 감지", report);
        int money = rig.game.Money;
        rig.tool.ResetGesture();
        rig.tool.stroke.ProcessGesture(new Vector2(40f, 0f));
        Check(tree.Progress == 1 && rig.game.Money == money, "실제 도끼 접촉으로 작업 타격 전달", report);
        rig.tool.stroke.ProcessGesture(new Vector2(40f, 0f));
        Check(tree.Progress == 1, "실제 접촉 중 같은 휘두르기는 한 번만 타격", report);
        rig.tool.stroke.ProcessGesture(new Vector2(-40f, 0f));
        Check(tree.Progress == 2, "반대 방향 휘두르기를 다음 타격으로 구분", report);

        tree.ResetWork();
        rig.game.SelectSlot(1);
        PlaceInToolContact(rig, tree);
        Check(limiter.Blocked && limiter.ContactCollider == tree.workCollider,
            "곡괭이 convex 메시도 실제 접촉 감지", report);
        rig.tool.ResetGesture();
        rig.tool.stroke.ProcessGesture(new Vector2(0f, -40f));
        Check(tree.Progress == 0 && rig.game.Money == money && rig.tool.RecoilAmount == 0f,
            "잘못된 도구는 진행과 반동 없이 접촉 자세 유지", report);
        tree.workCollider.enabled = false;

        ForestWorkTree ore = Target<ForestOreWork>(rig, "Contact Ore", 3, 100);
        PlaceInToolContact(rig, ore);
        Check(limiter.Blocked && limiter.ContactCollider == ore.workCollider,
            "곡괭이와 광석의 실제 접촉 감지", report);
        rig.tool.ResetGesture();
        rig.tool.stroke.ProcessGesture(new Vector2(0f, 40f));
        Check(ore.Progress == 0, "곡괭이 올리는 준비 동작은 접촉해도 무효", report);
        rig.tool.stroke.ProcessGesture(new Vector2(0f, -40f));
        Check(ore.Progress == 1, "곡괭이 내리기는 실제 광석 접촉 시 유효", report);
        rig.tool.stroke.ProcessGesture(new Vector2(0f, -40f));
        Check(ore.Progress == 1, "곡괭이도 한 휘두르기당 한 타격", report);

        ore.workCollider.enabled = false;
        Physics.SyncTransforms();
        limiter.ResetContact();
        rig.tool.ResetGesture();
        rig.tool.stroke.ProcessGesture(new Vector2(0f, -40f));
        Check(ore.Progress == 1 && !limiter.Blocked && rig.game.Money == money,
            "접촉이 사라지면 휘둘러도 진행과 보상 없음", report);
        tree.ResetWork();
        ore.ResetWork();
        rig.game.trees = rig.targets.ToArray();
    }

    private static void PlaceInToolContact(Rig rig, ForestWorkTree target)
    {
        // 테스트 대상은 플레이어 자식이 아니므로 limiter의 자기 충돌 제외에 걸리지 않습니다.
        target.transform.position = rig.tool.heldTool.transform.position;
        ((BoxCollider)target.workCollider).size = new Vector3(.4f, .4f, .4f);
        Physics.SyncTransforms();
        rig.tool.contactLimiter.ResetContact();
        rig.tool.contactLimiter.Resolve(rig.tool.toolPivot.position, rig.tool.toolPivot.rotation);
    }

    private static void AddToolMesh(GameObject model)
    {
        var mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mesh.name = "Contact Test Tool Mesh";
        mesh.transform.SetParent(model.transform, false);
        mesh.transform.localScale = new Vector3(.18f, .18f, .7f);
        // 실제 코드 Bind()가 이 MeshFilter에 convex MeshCollider를 붙이도록 합니다.
        UnityEngine.Object.DestroyImmediate(mesh.GetComponent<BoxCollider>());
    }

    private static void VerifyRenewal(Rig rig, Report report)
    {
        VerifyRenewingTarget<ForestTreeWork>(rig, "Renewing Tree", 0, report);
        VerifyRenewingTarget<ForestOreWork>(rig, "Renewing Ore", 1, report);
        VerifyRenewingTarget<ForestDiggingWork>(rig, "Renewing Digging", 1, report);

        ForestWorkTree farm = Target<ForestFarmWork>(rig, "Persistent Farm", 1, 0);
        farm.needsShovelPreparation = true;
        farm.renewDelay = 0f;
        rig.game.SelectSlot(1);
        Hit(farm, 300, 1);
        rig.game.SelectSlot(2);
        Hit(farm, 301, 1);
        InvokeWorkUpdate(farm);
        Check(farm.Prepared && farm.Completed && !farm.workCollider.enabled,
            "준비한 밭의 경작 상태는 재생 시간 후에도 유지", report);

        ForestWorkTree entrance = Target<ForestDiggingWork>(rig, "Persistent Entrance", 1, 0);
        entrance.needsShovelPreparation = true;
        entrance.preparationOnly = true;
        entrance.renewDelay = 0f;
        rig.game.SelectSlot(1);
        Hit(entrance, 310, 1);
        ForestWorkTree ore = Target<ForestOreWork>(rig, "Persistent Gated Ore", 1, 0);
        ore.prerequisite = entrance;
        ore.renewDelay = 0f;
        rig.game.SelectSlot(1);
        Hit(ore, 311, 1);
        InvokeWorkUpdate(entrance);
        InvokeWorkUpdate(ore);
        Check(entrance.Prepared && entrance.Completed && ore.Completed && !ore.workCollider.enabled,
            "선행 준비 대상과 그 후속 작업은 자동 재생하지 않음", report);
        rig.game.trees = rig.targets.ToArray();
    }

    private static void VerifyRenewingTarget<T>(Rig rig, string name, int slot, Report report)
        where T : ForestWorkBehaviour
    {
        ForestWorkTree target = Target<T>(rig, name, 1, 0);
        target.renewDelay = 0f;
        rig.game.SelectSlot(slot);
        Hit(target, 290, 1);
        if (!target.Completed) throw new InvalidOperationException(name + " 완료 전 재생 검사 요청");
        InvokeWorkUpdate(target);
        Check(!target.Completed && target.Progress == 0 && target.visual.activeSelf && target.workCollider.enabled,
            name + " 완료 후 재생 및 Collider 복원", report);
    }

    private static void InvokeWorkUpdate(ForestWorkTree target)
    {
        MethodInfo update = typeof(ForestWorkTree).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
        if (update == null) throw new MissingMethodException("ForestWorkTree.Update");
        update.Invoke(target, null);
    }

    private static ForestWorkTree Target<T>(Rig rig, string name, int hits, int reward)
        where T : ForestWorkBehaviour
    {
        GameObject root = Child(name, rig.anchor.transform);
        var target = root.AddComponent<ForestWorkTree>();
        var behaviour = root.AddComponent<T>();
        target.behaviour = behaviour;
        target.kind = behaviour.Kind;
        target.game = rig.game;
        target.visual = Child(name + " Visual", root.transform);
        target.workCollider = root.AddComponent<BoxCollider>();
        target.requiredHits = hits;
        target.reward = reward;
        target.ResetWork();
        rig.targets.Add(target);
        return target;
    }

    private static void Hit(ForestWorkTree target, int firstStroke, int count)
    {
        for (int i = 0; i < count; i++)
            if (!target.TryHit(firstStroke + i))
                throw new InvalidOperationException(target.name + " 타격 거부: " + i);
    }

    private static GameObject Child(string name, Transform parent)
    {
        var item = new GameObject(name);
        item.transform.SetParent(parent, false);
        return item;
    }

    private static bool Near(float value, float expected)
    {
        return Mathf.Abs(value - expected) < .001f;
    }

    private static void Check(bool condition, string label, Report report)
    {
        if (!condition) throw new InvalidOperationException("검증 실패: " + label);
        report.passed.Add(label);
    }
}
