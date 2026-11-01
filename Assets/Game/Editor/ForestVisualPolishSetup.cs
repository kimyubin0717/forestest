using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestVisualPolishSetup
{
    private const string Folder = "Assets/Game/Prefabs/Polished";

    [MenuItem("Forest/Polish/Apply Models and Interface")]
    public static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (Application.isPlaying || scene.isDirty || scene.name != "ForestPlayground")
            throw new InvalidOperationException("Use the saved ForestPlayground scene in edit mode.");
        if (GameObject.Find("Forest Visual Polish 20261101") != null) return;
        var grip = UnityEngine.Object.FindFirstObjectByType<ForestTwoHandGrip>();
        var merchant = UnityEngine.Object.FindFirstObjectByType<ForestMerchant>();
        var ui = UnityEngine.Object.FindFirstObjectByType<ForestGameUI>();
        if (grip == null || merchant == null || ui == null) throw new InvalidOperationException("Missing gameplay references.");
        foreach (string n in new[] { "FW_WorkGlove", "FW_WorkSleeve", "FW_Robin", "FW_MerchantCounter", "FW_MerchantSign" })
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Blender/" + n + ".fbx") == null)
                throw new InvalidOperationException("Missing FBX: " + n);
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory("Assets/Game/Materials/Polished");
        AssetDatabase.Refresh();
        foreach (string n in new[] { "FW_WorkGlove", "FW_WorkSleeve", "FW_Robin", "FW_MerchantCounter", "FW_MerchantSign" }) BuildPrefab(n);
        foreach (var hand in new[] { grip.leftHand, grip.rightHand })
        {
            foreach (Transform t in hand) t.gameObject.SetActive(false);
            var instance = Spawn("FW_WorkGlove", hand, Vector3.zero);
            // Blender FBX conversion mirrors X; compensate before the existing left/right grip mirroring.
            instance.transform.localScale = new Vector3(-1, 1, 1);
            foreach (var r in instance.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        foreach (var arm in new[] { grip.leftForearm, grip.rightForearm })
        {
            arm.GetComponent<Renderer>().enabled = false;
            var instance = Spawn("FW_WorkSleeve", arm, Vector3.zero);
            foreach (var r in instance.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        foreach (var t in grip.leftHand.parent.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
        foreach (var r in merchant.GetComponentsInChildren<Renderer>()) if (r.name != "Shop Coin") r.enabled = false;
        Spawn("FW_Robin", merchant.transform, Vector3.zero);
        Spawn("FW_MerchantCounter", merchant.transform, new Vector3(0, 0, -.8f));
        var sign = Spawn("FW_MerchantSign", merchant.transform, new Vector3(1.8f, 0, -.65f));
        var postCollision = sign.AddComponent<BoxCollider>();
        postCollision.center = new Vector3(0, 1.1f, 0); postCollision.size = new Vector3(1.7f, 2.2f, .15f);
        ui.uiScale = .94f;
        EditorUtility.SetDirty(ui);
        PrefabUtility.SaveAsPrefabAssetAndConnect(grip.gameObject, "Assets/Game/Prefabs/ForestPlayer.prefab", InteractionMode.AutomatedAction);
        new GameObject("Forest Visual Polish 20261101");
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Verify();
    }

    private static void BuildPrefab(string name)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Blender/" + name + ".fbx");
        var root = new GameObject(name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
        model.transform.SetParent(root.transform, false);
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var imported = mats[i];
                string path = "Assets/Game/Materials/Polished/" + imported.name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.name = imported.name;
                    mat.SetColor("_BaseColor", imported.HasProperty("_BaseColor") ? imported.GetColor("_BaseColor") : imported.color);
                    mat.SetFloat("_Smoothness", imported.name.Contains("Brass") || imported.name.Contains("Steel") ? .35f : .13f);
                    mat.SetFloat("_Metallic", imported.name.Contains("Brass") || imported.name.Contains("Steel") ? .65f : 0);
                    mat.SetFloat("_Cull", 0);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mats[i] = mat;
            }
            renderer.sharedMaterials = mats;
        }
        PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static GameObject Spawn(string name, Transform parent, Vector3 position)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + name + ".prefab"));
        instance.transform.SetParent(parent, false); instance.transform.localPosition = position;
        return instance;
    }

    [MenuItem("Forest/Polish/Verify Models and Interface")]
    public static void Verify()
    {
        var grip = UnityEngine.Object.FindFirstObjectByType<ForestTwoHandGrip>();
        var merchant = UnityEngine.Object.FindFirstObjectByType<ForestMerchant>();
        var ui = UnityEngine.Object.FindFirstObjectByType<ForestGameUI>();
        if (grip == null || merchant == null || ui == null) throw new Exception("Gameplay references missing.");
        foreach (var hand in new[] { grip.leftHand, grip.rightHand })
            if (hand.Find("FW_WorkGlove") == null) throw new Exception("Glove missing.");
        foreach (var arm in new[] { grip.leftForearm, grip.rightForearm })
            if (arm.Find("FW_WorkSleeve") == null) throw new Exception("Sleeve missing.");
        foreach (var renderer in merchant.GetComponentsInChildren<Renderer>().Concat(grip.GetComponentsInChildren<Renderer>(true)))
            if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                foreach (var mat in renderer.sharedMaterials)
                    if (mat == null || mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader") throw new Exception("Invalid material: " + renderer.name);
        if (ui.inventoryPanel == null || ui.menu == null || ui.hud == null || ui.hotbar == null) throw new Exception("UI reference missing.");
        if (merchant.GetComponent<CapsuleCollider>() == null || merchant.transform.Find("Merchant Counter").GetComponent<BoxCollider>() == null)
            throw new Exception("Trade or counter collision missing.");
        Debug.Log("Forest polish: models, URP materials, hand references, trade collision and UI connections verified.");
    }
}
