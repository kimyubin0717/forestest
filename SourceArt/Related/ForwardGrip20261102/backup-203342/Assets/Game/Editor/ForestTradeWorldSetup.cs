using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestTradeWorldSetup
{
    public static string Apply()
    {
        var game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
        if (game == null || Application.isPlaying || game.gameObject.scene.isDirty) throw new InvalidOperationException("Use the saved gameplay scene in edit mode.");
        var all = UnityEngine.Object.FindObjectsByType<ForestWorkTree>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.gameObject.scene == game.gameObject.scene).ToArray();
        foreach (var cover in UnityEngine.Object.FindObjectsByType<ForestPreparationCover>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (cover.gameObject.scene != game.gameObject.scene) continue;
            cover.enabled = false;
            if (cover.cover != null) cover.cover.SetActive(false);
        }
        foreach (var target in all)
        {
            if (target.unlockObjects != null)
                foreach (var unlocked in target.unlockObjects)
                    if (unlocked != null) { if (target.preparationOnly) unlocked.transform.SetParent(target.transform.parent, true); unlocked.SetActive(true); }
            target.unlockObjects = new GameObject[0];
            target.prerequisite = null;
            if (target.preparationOnly) { target.gameObject.SetActive(false); continue; }
            if (target.needsShovelPreparation && target.preparedVisual != null)
            {
                if (target.visual != null) target.visual.SetActive(false);
                target.visual = target.preparedVisual; target.preparedVisual = null;
                target.visual.SetActive(true);
                var soilCollider = target.workCollider as BoxCollider;
                if (soilCollider != null) { soilCollider.center = new Vector3(0, .08f, 0); soilCollider.size = new Vector3(2, .16f, 2); }
            }
            target.needsShovelPreparation = false;
            target.reward = 0;
            if (target.behaviour is ForestCarpentryWork && target.GetComponent<ForestResourceYield>() == null)
            {
                var yield = target.gameObject.AddComponent<ForestResourceYield>(); yield.item = ForestResource.Wood; yield.amount = 3;
            }
            EditorUtility.SetDirty(target);
        }
        game.trees = all.Where(t => !t.preparationOnly).ToArray();
        var rig = game.tool.GetComponent<ForestTwoHandGrip>();
        rig.upperGrip = -.12f; rig.lowerGrip = -.12f;
        rig.leftArmOrigin = new Vector3(-.32f, -.43f, .06f); rig.rightArmOrigin = new Vector3(.32f, -.43f, .06f);
        game.tool.holdPosition = new Vector3(0f, -.28f, 1.10f);
        game.tool.MountHeldTool();
        PrefabUtility.SaveAsPrefabAssetAndConnect(game.player.gameObject, "Assets/Game/Prefabs/ForestPlayer.prefab", InteractionMode.AutomatedAction);
        foreach (var zone in game.zones)
        {
            if (zone == null) continue;
            if (zone.displayName.Contains("채광") || zone.displayName.Contains("광산")) zone.toolHint = "2 곡괭이 · 바로 입장 가능";
            else if (zone.displayName.Contains("농")) zone.toolHint = "3 괭이 · 바로 경작 및 수확";
            else if (zone.displayName.Contains("목공")) zone.toolHint = "4 망치 · 목재 획득";
        }
        foreach (var sign in UnityEngine.Object.FindObjectsByType<ForestDirectionSign>(FindObjectsSortMode.None))
            foreach (var route in sign.routes)
            {
                if (route.destination.Contains("광산")) route.purpose = "곡괭이로 채광 · 자원은 상인에게 판매";
                else if (route.destination.Contains("농")) route.purpose = "괭이로 경작 · 수확물 판매";
                else if (route.destination.Contains("목공")) route.purpose = "망치로 목공 · 목재 판매";
            }
        EditorUtility.SetDirty(game); EditorUtility.SetDirty(rig);
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene); EditorSceneManager.SaveScene(game.gameObject.scene); AssetDatabase.SaveAssets();
        return "Removed digging progression gates; mining cover open, foundation visible, farms direct hoe, carpentry drops wood. Updated player alignment and signs.";
    }
}
