using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class ForestSceneSetup
{
    public const string ScenePath = "Assets/Scenes/Gameplay/ForestPlayground.unity";
    private const string EnvironmentPath = "Assets/Environment/FantasyForest";
    private const string CharacterPath = "Assets/Samples/HumanCrafting/Human Crafting Animations/Prefabs/Characters/HumanM_CrafterVillager.prefab";

    [MenuItem("Forest/Build Forest Playground")]
    public static void Build()
    {
        var current = SceneManager.GetActiveScene();
        if (current.isDirty) throw new InvalidOperationException("Save your current scene before creating the playground.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            throw new InvalidOperationException("ForestPlayground already exists; edit it instead of replacing it.");

        ConvertImportedMaterials();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var environment = new GameObject("Environment");
        var terrainDataPath = "Assets/Game/Terrain/ForestGround.asset";
        if (!AssetDatabase.CopyAsset(EnvironmentPath + "/Scenes/New Terrain.asset", terrainDataPath))
            throw new InvalidOperationException("Could not copy the forest terrain data.");
        var terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainDataPath);
        Vector3 spawn = new Vector3(17.5f, 0f, 28.3f);
        terrainData.treeInstances = terrainData.treeInstances.Where(t =>
            Vector2.Distance(new Vector2(t.position.x * terrainData.size.x, t.position.z * terrainData.size.z),
                new Vector2(spawn.x, spawn.z)) > 6f).ToArray();
        ClearSpawnGrass(terrainData, spawn, 1.4f);
        var ground = Terrain.CreateTerrainGameObject(terrainData);
        ground.name = "Forest Ground";
        ground.transform.SetParent(environment.transform);
        var terrain = ground.GetComponent<Terrain>();
        terrain.detailObjectDistance = 35f;
        terrain.treeDistance = 120f;
        terrain.drawInstanced = true;
        var terrainMaterial = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
        terrainMaterial.name = "Forest Terrain URP";
        AssetDatabase.CreateAsset(terrainMaterial, "Assets/Game/Materials/ForestTerrain.mat");
        terrain.materialTemplate = terrainMaterial;
        spawn.y = terrain.SampleHeight(spawn) + 0.08f;

        var actors = new GameObject("Characters");
        var player = new GameObject("Player");
        player.tag = "Player";
        player.layer = 2; // Ignore Raycast: exclude the player from ground and camera probes.
        player.transform.SetParent(actors.transform);
        player.transform.position = spawn;
        var body = player.AddComponent<CharacterController>();
        body.height = 1.8f;
        body.radius = 0.28f;
        body.center = new Vector3(0f, 0.9f, 0f);
        body.skinWidth = 0.025f;
        body.stepOffset = 0.3f;
        body.slopeLimit = 45f;
        body.minMoveDistance = 0f;
        var characterAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
        if (characterAsset == null) throw new InvalidOperationException("Character prefab missing.");
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(characterAsset);
        visual.name = "Human Visual";
        visual.transform.SetParent(player.transform, false);
        visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        foreach (var child in visual.GetComponentsInChildren<Transform>()) child.gameObject.layer = 2;
        foreach (var c in visual.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
        var animator = visual.GetComponent<Animator>();
        var idle = AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/HumanCrafting/Male/Idles/HumanM@Idle01.fbx")
            .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
        var animatorController = AnimatorController.CreateAnimatorControllerAtPath("Assets/Game/Animation/ForestPlayer.controller");
        var state = animatorController.layers[0].stateMachine.AddState("Idle");
        state.motion = idle;
        animatorController.layers[0].stateMachine.defaultState = state;
        animator.runtimeAnimatorController = animatorController;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        idle.SampleAnimation(visual, 0f);
        var controls = player.AddComponent<ForestPlayerController>();
        controls.visual = visual.transform;
        controls.inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        PrefabUtility.SaveAsPrefabAssetAndConnect(player, "Assets/Game/Prefabs/ForestPlayer.prefab", InteractionMode.AutomatedAction);

        var camera = Camera.main;
        camera.fieldOfView = 55f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 200f;
        camera.transform.position = spawn + new Vector3(0f, 2.4f, -4.83f);
        camera.transform.rotation = Quaternion.Euler(15f, 0f, 0f);
        var follow = camera.gameObject.AddComponent<ForestFollowCamera>();
        follow.target = player.transform;
        controls.movementCamera = camera.transform;
        PrefabUtility.RecordPrefabInstancePropertyModifications(controls);

        var lighting = new GameObject("Lighting");
        var sun = UnityEngine.Object.FindFirstObjectByType<Light>();
        sun.transform.SetParent(lighting.transform);
        sun.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
        sun.color = new Color(1f, 0.92f, 0.78f);
        sun.intensity = 1.5f;
        sun.shadows = LightShadows.Soft;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.76f, 0.85f);
        RenderSettings.ambientEquatorColor = new Color(0.43f, 0.54f, 0.39f);
        RenderSettings.ambientGroundColor = new Color(0.26f, 0.3f, 0.22f);
        RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(EnvironmentPath + "/Materials/skyMaterial.mat");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.66f, 0.76f, 0.68f);
        RenderSettings.fogDensity = 0.009f;
        var volumeObject = new GameObject("Global Volume");
        volumeObject.transform.SetParent(lighting.transform);
        var volume = volumeObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
        var spawnMarker = new GameObject("Player Spawn");
        spawnMarker.transform.position = spawn;
        spawnMarker.transform.SetParent(environment.transform);
        new GameObject("Props");
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Could not save playground.");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
            .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
        Selection.activeGameObject = player;
        SceneView.lastActiveSceneView?.Frame(new Bounds(spawn + Vector3.up, new Vector3(10f, 6f, 10f)), false);
        Debug.Log("[Forest Setup] Saved forest background and grounded player: " + ScenePath);
    }

    private static void ClearSpawnGrass(TerrainData data, Vector3 spawn, float radius)
    {
        for (int layer = 0; layer < data.detailPrototypes.Length; layer++)
        {
            int[,] density = data.GetDetailLayer(0, 0, data.detailWidth, data.detailHeight, layer);
            for (int z = 0; z < data.detailHeight; z++)
                for (int x = 0; x < data.detailWidth; x++)
                    if (Vector2.Distance(new Vector2(x * data.size.x / data.detailWidth, z * data.size.z / data.detailHeight),
                        new Vector2(spawn.x, spawn.z)) < radius) density[z, x] = 0;
            data.SetDetailLayer(0, 0, layer, density);
        }
        EditorUtility.SetDirty(data);
    }

    private static void ConvertImportedMaterials()
    {
        string[] roots = { "Assets/Environment/FantasyForest", "Assets/Characters", "Assets/Samples/HumanCrafting", "Assets/Props" };
        foreach (var guid in AssetDatabase.FindAssets("t:Material", roots))
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (material.shader == null || material.shader.name.StartsWith("Skybox/") ||
                material.shader.name.StartsWith("Universal Render Pipeline/")) continue;
            var texture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
            var scale = material.HasProperty("_MainTex") ? material.GetTextureScale("_MainTex") : Vector2.one;
            var offset = material.HasProperty("_MainTex") ? material.GetTextureOffset("_MainTex") : Vector2.zero;
            var color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
            color.a = 1f;
            bool foliage = material.name == "tree_branches" || material.name == "grassmesh";
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", scale);
            material.SetTextureOffset("_BaseMap", offset);
            material.SetColor("_BaseColor", color);
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.15f);
            if (foliage)
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.35f);
                material.SetFloat("_Cull", 0f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(material);
        }
        AssetDatabase.SaveAssets();
    }
}
