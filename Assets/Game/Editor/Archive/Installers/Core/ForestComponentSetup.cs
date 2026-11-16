using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>기존 씬/프리팹의 설정값과 참조를 보존하면서 역할별 컴포넌트를 연결합니다.</summary>
public static class ForestComponentSetup
{
    private const string PlayerPrefabPath = "Assets/Game/Prefabs/ForestPlayer.prefab";
    private const string OrePrefabPath = "Assets/Game/Prefabs/PrototypeOre.prefab";
    private const string SoilPrefabPath = "Assets/Game/Prefabs/PrototypeSoil.prefab";
    private const string UndoLabel = "Connect Forest Components";

    [MenuItem("Forest/Refactor/Connect Scene Components")]
    public static void ConfigureActiveScene()
    {
        Debug.Log(ConfigureScene(EditorSceneManager.GetActiveScene()));
    }

    [MenuItem("Forest/Refactor/Check Scene Connections")]
    public static void ValidateActiveScene()
    {
        string report = ValidateScene(EditorSceneManager.GetActiveScene());
        if (report == "OK") Debug.Log("Forest 연결 검사: OK");
        else Debug.LogWarning(report);
    }

    /// <summary>씬을 저장하지 않습니다. 이미 연결된 필드는 유지하고 빈 참조만 보완합니다.</summary>
    public static string ConfigureScene(Scene scene)
    {
        EnsureEditMode();
        if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("열려 있는 씬이 필요합니다.");

        var games = FindInScene<ForestGameSession>(scene);
        if (games.Length != 1) throw new InvalidOperationException("이 씬에는 ForestGameSession이 정확히 하나 있어야 합니다.");
        var game = games[0];
        var player = game.player != null ? game.player : FindInScene<ForestPlayerController>(scene).FirstOrDefault();
        if (player == null) throw new InvalidOperationException("ForestPlayerController가 있는 플레이어를 먼저 연결하세요.");

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoLabel);
        Record(game);

        if (game.player == null) game.player = player;
        if (game.view == null) game.view = player.GetComponent<ForestFirstPersonView>();
        if (game.tool == null) game.tool = player.GetComponent<ForestFirstPersonTool>();
        if (game.pickup == null) game.pickup = FindInScene<ForestToolPickup>(scene).FirstOrDefault();
        game.trees = (game.trees ?? new ForestWorkTree[0]).Concat(FindInScene<ForestWorkTree>(scene))
            .Where(target => target != null).Distinct().ToArray();
        game.zones = (game.zones ?? new ForestWorkZone[0]).Concat(FindInScene<ForestWorkZone>(scene))
            .Where(zone => zone != null).Distinct().ToArray();

        if (game.wallet == null) game.wallet = Component<ForestWallet>(game.gameObject, true);
        if (game.inventory == null) game.inventory = Component<ForestPlayerInventory>(player.gameObject, true);
        if (game.shop == null)
        {
            game.shop = game.GetComponentInChildren<ForestShop>(true);
            if (game.shop == null) game.shop = Component<ForestShop>(Child(game.transform, "Tool Shop", true), true);
        }

        Record(game.wallet);
        Record(game.inventory);
        Record(game.shop);
        if (game.inventory.tool == null) game.inventory.tool = game.tool;
        if (game.shop.game == null) game.shop.game = game;
        if (game.shop.inventory == null) game.shop.inventory = game.inventory;
        if (game.shop.wallet == null) game.shop.wallet = game.wallet;

        var input = Component<ForestPlayerInput>(player.gameObject, true);
        Record(input);
        if (input.game == null) input.game = game;
        Record(player);
        if (player.game == null) player.game = game;
        if (game.view != null)
        {
            Record(game.view);
            if (game.view.game == null) game.view.game = game;
        }
        if (game.tool != null)
        {
            Record(game.tool);
            if (game.tool.game == null) game.tool.game = game;
            ConnectTool(game.tool, true);
        }

        // 이 메서드 내부의 1회 이전 플래그가 이미 조정한 신규 컴포넌트 값을 보호합니다.
        game.TransferExistingSettings();

        var ui = game.GetComponent<ForestGameUI>();
        if (ui == null) ui = game.GetComponentInChildren<ForestGameUI>(true);
        if (ui == null) ui = Component<ForestGameUI>(game.gameObject, true);
        Record(ui);
        if (ui.game == null) ui.game = game;
        ConnectUI(ui);

        // 초기 프리팹의 단일 도끼 HUD와 새 HUD가 겹치지 않게 합니다.
        var legacyHUD = player.GetComponent<ForestControlsHUD>();
        if (legacyHUD != null && legacyHUD.enabled)
        {
            Record(legacyHUD);
            legacyHUD.enabled = false;
            Mark(legacyHUD);
        }

        int count = 0;
        foreach (var target in FindInScene<ForestWorkTree>(scene))
        {
            Record(target);
            if (target.game == null) target.game = game;
            ConnectWorkTarget(target, true);
            Mark(target);
            Mark(target.behaviour);
            count++;
        }

        Mark(game);
        Mark(game.wallet);
        Mark(game.inventory);
        Mark(game.shop);
        Mark(input);
        Mark(player);
        Mark(game.view);
        Mark(game.tool);
        Mark(ui);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(group);
        return "Forest 연결 완료: 작업 대상 " + count + "개. 씬은 저장하지 않았습니다.";
    }

    private static void ConnectUI(ForestGameUI ui)
    {
        // Inspector에서 다른 UI를 직접 지정했다면 그 참조를 그대로 사용합니다.
        Transform parent = ui.transform;
        if (ui.hud == null) ui.hud = ui.GetComponentInChildren<ForestHUD>(true);
        if (ui.hotbar == null) ui.hotbar = ui.GetComponentInChildren<ForestHotbarUI>(true);
        if (ui.shop == null) ui.shop = ui.GetComponentInChildren<ForestShopUI>(true);
        if (ui.menu == null) ui.menu = ui.GetComponentInChildren<ForestMenuUI>(true);

        if (ui.hud == null || ui.hotbar == null || ui.shop == null || ui.menu == null)
            parent = Child(parent, "UI", true).transform;
        if (ui.hud == null) ui.hud = Component<ForestHUD>(Child(parent, "HUD", true), true);
        if (ui.hotbar == null) ui.hotbar = Component<ForestHotbarUI>(Child(parent, "Hotbar", true), true);
        if (ui.shop == null) ui.shop = Component<ForestShopUI>(Child(parent, "Shop", true), true);
        if (ui.menu == null) ui.menu = Component<ForestMenuUI>(Child(parent, "Menus", true), true);

        Record(ui.hud);
        Record(ui.hotbar);
        Record(ui.shop);
        Record(ui.menu);
        if (ui.hud.ui == null) ui.hud.ui = ui;
        if (ui.hotbar.ui == null) ui.hotbar.ui = ui;
        if (ui.shop.ui == null) ui.shop.ui = ui;
        if (ui.menu.ui == null) ui.menu.ui = ui;
        Mark(ui.hud);
        Mark(ui.hotbar);
        Mark(ui.shop);
        Mark(ui.menu);
    }

    private static void ConnectTool(ForestFirstPersonTool tool, bool undo)
    {
        if (undo) Record(tool);
        if (tool.interaction == null) tool.interaction = Component<ForestToolInteraction>(tool.gameObject, undo);
        if (tool.stroke == null) tool.stroke = Component<ForestToolStroke>(tool.gameObject, undo);
        if (tool.presentation == null) tool.presentation = Component<ForestToolPresentation>(tool.gameObject, undo);
        if (tool.contactLimiter == null) tool.contactLimiter = Component<ForestToolContactLimiter>(tool.gameObject, undo);
        if (undo)
        {
            Record(tool.interaction);
            Record(tool.stroke);
            Record(tool.presentation);
            Record(tool.contactLimiter);
        }
        if (tool.interaction.tool == null) tool.interaction.tool = tool;
        if (tool.stroke.tool == null) tool.stroke.tool = tool;
        if (tool.presentation.tool == null) tool.presentation.tool = tool;
        if (tool.contactLimiter.tool == null) tool.contactLimiter.tool = tool;
        Mark(tool.interaction);
        Mark(tool.stroke);
        Mark(tool.presentation);
        Mark(tool.contactLimiter);
    }

    private static void ConnectWorkTarget(ForestWorkTree target, bool undo)
    {
        // 여러 번 실행해도 이미 연결한 개별 설정을 바꾸지 않습니다.
        if (target.behaviour != null) return;
        target.behaviour = target.GetComponent<ForestWorkBehaviour>();
        if (target.behaviour != null) return;
        switch (target.kind)
        {
            case ForestWorkTree.WorkKind.Ore:
                target.behaviour = Component<ForestOreWork>(target.gameObject, undo); break;
            case ForestWorkTree.WorkKind.Soil:
                target.behaviour = Component<ForestFarmWork>(target.gameObject, undo); break;
            case ForestWorkTree.WorkKind.Carpentry:
                target.behaviour = Component<ForestCarpentryWork>(target.gameObject, undo); break;
            case ForestWorkTree.WorkKind.Digging:
                target.behaviour = Component<ForestDiggingWork>(target.gameObject, undo); break;
            default:
                target.behaviour = Component<ForestTreeWork>(target.gameObject, undo); break;
        }
    }

    /// <summary>명시적으로 호출한 경우에만 디스크의 재사용 프리팹 세 개를 갱신합니다.</summary>
    public static string ConfigurePrefabs()
    {
        EnsureEditMode();
        ConfigurePlayerPrefab();
        ConfigureWorkPrefab(OrePrefabPath);
        ConfigureWorkPrefab(SoilPrefabPath);
        AssetDatabase.SaveAssets();
        return "ForestPlayer 프리팹 연결 완료. PrototypeOre/PrototypeSoil은 모델 전용 프리팹으로 유지합니다.";
    }

    private static void ConfigurePlayerPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            var player = root.GetComponentInChildren<ForestPlayerController>(true);
            if (player == null) throw new InvalidOperationException("ForestPlayer 프리팹에 PlayerController가 없습니다.");
            var inventory = Component<ForestPlayerInventory>(player.gameObject, false);
            Component<ForestPlayerInput>(player.gameObject, false);
            var tool = player.GetComponent<ForestFirstPersonTool>();
            if (tool != null)
            {
                if (inventory.tool == null) inventory.tool = tool;
                ConnectTool(tool, false);
                ConnectPrefabModels(inventory, tool);
            }
            // 씬의 Game Systems 참조는 프리팹 에셋에 저장하지 않습니다.
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void ConnectPrefabModels(ForestPlayerInventory inventory, ForestFirstPersonTool tool)
    {
        if (inventory.toolModels == null) inventory.toolModels = new GameObject[ForestPlayerInventory.SlotCount];
        if (inventory.toolModels.Length < ForestPlayerInventory.SlotCount)
        {
            var models = inventory.toolModels;
            Array.Resize(ref models, ForestPlayerInventory.SlotCount);
            inventory.toolModels = models;
        }
        if (inventory.toolModels[0] == null) inventory.toolModels[0] = tool.heldTool;
        if (tool.toolPivot == null) return;

        // 프리팹 안에 실제로 있는 모델만 연결합니다. 씬 전용 도구를 새로 생성하지 않습니다.
        var names = new[] { "Held 도끼", "Held 곡괭이", "Held 괭이", "Held 망치", "Held 삽", "Held 개량 도끼" };
        var sourceNames = new[] { "axe", "pickaxe", "hoe", "hammer", "shovel", "" };
        var children = tool.toolPivot.GetComponentsInChildren<Transform>(true);
        for (int slot = 0; slot < names.Length; slot++)
        {
            if (inventory.toolModels[slot] != null) continue;
            var model = children.FirstOrDefault(child => child.name == names[slot] ||
                (!string.IsNullOrEmpty(sourceNames[slot]) && child.name == sourceNames[slot]));
            if (model != null) inventory.toolModels[slot] = model.gameObject;
        }
    }

    private static void ConfigureWorkPrefab(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (var target in root.GetComponentsInChildren<ForestWorkTree>(true))
                ConnectWorkTarget(target, false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    public static string ValidateScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return "연결 검사: 열려 있는 씬이 아닙니다.";
        var errors = new List<string>();
        var games = FindInScene<ForestGameSession>(scene);
        if (games.Length != 1) return "연결 검사: ForestGameSession이 정확히 하나 필요합니다.";
        var game = games[0];
        if (game.player == null) errors.Add("Game Systems > GameSession > Player");
        if (game.view == null) errors.Add("Game Systems > GameSession > View");
        if (game.tool == null) errors.Add("Game Systems > GameSession > Tool");
        if (game.pickup == null && game.story == null) errors.Add("Game Systems > GameSession > Pickup");
        if (game.wallet == null) errors.Add("Game Systems > GameSession > Wallet");
        if (game.inventory == null) errors.Add("Game Systems > GameSession > Inventory");
        if (game.shop == null) errors.Add("Game Systems > GameSession > Shop");

        if (game.inventory != null && game.inventory.tool == null) errors.Add("Player > Inventory > Tool");
        if (game.shop != null && (game.shop.game == null || game.shop.wallet == null || game.shop.inventory == null))
            errors.Add("Tool Shop > Shop > Game / Wallet / Inventory");
        if (game.player != null)
        {
            var input = game.player.GetComponent<ForestPlayerInput>();
            if (input == null || input.game == null) errors.Add("Player > PlayerInput > Game");
        }
        if (game.tool != null)
        {
            var tool = game.tool;
            if (tool.interaction == null || tool.stroke == null || tool.presentation == null)
                errors.Add("Player > FirstPersonTool > Interaction / Stroke / Presentation");
            if (tool.interaction != null && tool.interaction.tool == null) errors.Add("Player > ToolInteraction > Tool");
            if (tool.stroke != null && tool.stroke.tool == null) errors.Add("Player > ToolStroke > Tool");
            if (tool.presentation != null && tool.presentation.tool == null) errors.Add("Player > ToolPresentation > Tool");
            if (tool.contactLimiter == null || tool.contactLimiter.tool == null) errors.Add("Player > ContactLimiter > Tool");
        }

        var ui = game.GetComponentInChildren<ForestGameUI>(true);
        if (ui == null) errors.Add("Game Systems > GameUI");
        else
        {
            if (ui.game == null) errors.Add("GameUI > Game");
            if (ui.hud == null || ui.hotbar == null || ui.shop == null || ui.menu == null)
                errors.Add("GameUI > HUD / Hotbar / Shop / Menu");
            if (ui.hud != null && ui.hud.ui == null) errors.Add("UI > HUD > UI");
            if (ui.hotbar != null && ui.hotbar.ui == null) errors.Add("UI > Hotbar > UI");
            if (ui.shop != null && ui.shop.ui == null) errors.Add("UI > Shop > UI");
            if (ui.menu != null && ui.menu.ui == null) errors.Add("UI > Menus > UI");
        }

        var registered = new HashSet<ForestWorkTree>(game.trees ?? new ForestWorkTree[0]);
        foreach (var target in FindInScene<ForestWorkTree>(scene))
        {
            if (target.behaviour == null) errors.Add(target.name + " > Behaviour");
            else if (target.behaviour.Kind != target.kind) errors.Add(target.name + " > Behaviour 종류와 Kind가 다릅니다");
            if (target.game == null) errors.Add(target.name + " > Game");
            if (target.workCollider == null) errors.Add(target.name + " > Work Collider");
            if (!registered.Contains(target)) errors.Add(target.name + " > GameSession의 Trees 배열에 등록하세요");
        }
        return errors.Count == 0 ? "OK" : "연결이 필요한 항목:\n" + string.Join("\n", errors);
    }

    private static T[] FindInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    }

    private static T Component<T>(GameObject owner, bool undo) where T : Component
    {
        var component = owner.GetComponent<T>();
        if (component != null) return component;
        return undo ? Undo.AddComponent<T>(owner) : owner.AddComponent<T>();
    }

    private static GameObject Child(Transform parent, string name, bool undo)
    {
        var existing = parent.Find(name);
        if (existing != null) return existing.gameObject;
        var child = new GameObject(name);
        if (undo) Undo.RegisterCreatedObjectUndo(child, UndoLabel);
        child.transform.SetParent(parent, false);
        return child;
    }

    private static void EnsureEditMode()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("재생을 종료한 뒤 연결 도구를 실행하세요.");
    }

    private static void Record(UnityEngine.Object target)
    {
        if (target != null) Undo.RecordObject(target, UndoLabel);
    }

    private static void Mark(UnityEngine.Object target)
    {
        if (target == null) return;
        EditorUtility.SetDirty(target);
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
}
