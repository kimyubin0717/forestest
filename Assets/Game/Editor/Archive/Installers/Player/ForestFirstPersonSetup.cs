using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

public static class ForestFirstPersonSetup
{
    private const string Character = "Assets/Samples/HumanCrafting/Human Crafting Animations/Prefabs/Characters/HumanM_CrafterVillager.prefab";
    private const string Axe = "Assets/Props/Veresen/BasicTools/Prefabs/axe.prefab";
    [MenuItem("Forest/Apply First Person")]
    public static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (Application.isPlaying || scene.isDirty || scene.name != "ForestPlayground")
            throw new InvalidOperationException("Open the saved ForestPlayground scene in edit mode first.");
        var player = UnityEngine.Object.FindFirstObjectByType<ForestPlayerController>();
        if (player.GetComponent<ForestFirstPersonTool>() != null) return;
        var camera = Camera.main;
        var follow = camera.GetComponent<ForestFollowCamera>();
        if (follow != null) follow.enabled = false;
        var body = player.GetComponentsInChildren<Renderer>();
        var visual = player.GetComponentInChildren<Animator>();
        visual.transform.localRotation = Quaternion.identity;
        player.firstPerson = true;
        var eye = new GameObject("Eye Pivot").transform;
        eye.SetParent(player.transform, false);
        eye.localPosition = new Vector3(0, 1.6f, 0);
        camera.transform.SetParent(eye, false);
        camera.transform.localPosition = Vector3.zero;
        camera.transform.localRotation = Quaternion.identity;
        camera.fieldOfView = 70;
        camera.nearClipPlane = 0.03f;
        player.movementCamera = camera.transform;
        var view = player.gameObject.AddComponent<ForestFirstPersonView>();
        var tool = player.gameObject.AddComponent<ForestFirstPersonTool>();
        view.player = player.transform; view.cameraPivot = eye; view.worldBody = body; view.tool = tool;
        tool.view = view; tool.viewCamera = camera; tool.player = player;
        var pivot = new GameObject("Tool Pivot").transform;
        pivot.SetParent(camera.transform, false); pivot.localPosition = tool.holdPosition;
        tool.toolPivot = pivot;
        var arm = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Character));
        arm.name = "First Person Arm"; arm.transform.SetParent(pivot, false);
        var animator = arm.GetComponentInChildren<Animator>();
        var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var upper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        foreach (var renderer in arm.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var source = renderer.sharedMesh;
            var mesh = UnityEngine.Object.Instantiate(source);
            var bones = renderer.bones;
            var weights = mesh.boneWeights;
            Func<int, bool> belongs = index => index >= 0 && index < bones.Length && bones[index] != null && (bones[index] == upper || bones[index].IsChildOf(upper));
            Func<int, bool> keep = index => {
                var w = weights[index];
                float total = (belongs(w.boneIndex0) ? w.weight0 : 0) + (belongs(w.boneIndex1) ? w.weight1 : 0) + (belongs(w.boneIndex2) ? w.weight2 : 0) + (belongs(w.boneIndex3) ? w.weight3 : 0);
                return total > 0.5f;
            };
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var triangles = mesh.GetTriangles(sub);
                var filtered = new System.Collections.Generic.List<int>();
                for (int i = 0; i < triangles.Length; i += 3)
                    if (keep(triangles[i]) && keep(triangles[i+1]) && keep(triangles[i+2]))
                    { filtered.Add(triangles[i]); filtered.Add(triangles[i+1]); filtered.Add(triangles[i+2]); }
                mesh.SetTriangles(filtered, sub);
            }
            if (!AssetDatabase.IsValidFolder("Assets/Game/Models")) AssetDatabase.CreateFolder("Assets/Game", "Models");
            string meshPath = AssetDatabase.GenerateUniqueAssetPath("Assets/Game/Models/FirstPersonRightArm.asset");
            AssetDatabase.CreateAsset(mesh, meshPath);
            renderer.sharedMesh = mesh; renderer.updateWhenOffscreen = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        foreach (var renderer in arm.GetComponentsInChildren<MeshRenderer>()) renderer.enabled = false;
        foreach (var collider in arm.GetComponentsInChildren<Collider>()) collider.enabled = false;
        foreach (var child in arm.GetComponentsInChildren<Transform>()) child.gameObject.layer = 2;
        var controller = AnimatorController.CreateAnimatorControllerAtPath("Assets/Game/Animation/FirstPersonArms.controller");
        var machine = controller.layers[0].stateMachine;
        var hold = machine.AddState("Hold");
        hold.motion = Clip("Assets/Animations/HumanCrafting/Masked Poses/HumanM@ObjectGripShoulder01_R.fbx");
        machine.defaultState = hold;
        var work = machine.AddState("ManualWork");
        work.motion = Clip("Assets/Animations/HumanCrafting/Male/Work/Mining/HumanM@MiningOneHand01_R - Wall.fbx");
        controller.AddLayer("Hand Grip");
        var layers = controller.layers;
        layers[1].defaultWeight = 1;
        layers[1].avatarMask = AssetDatabase.LoadAssetAtPath<AvatarMask>("Assets/Characters/KevinIglesias/Human Animations/Models/Avatar Masks/Hands/Human Hand Right Mask.mask");
        var grip = layers[1].stateMachine.AddState("Grip");
        grip.motion = Clip("Assets/Animations/HumanCrafting/Masked Poses/Human@HandsClosed01.fbx");
        layers[1].stateMachine.defaultState = grip;
        controller.layers = layers;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        tool.armModel = arm.transform; tool.armAnimator = animator; tool.rightHand = hand;
        var held = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Axe));
        held.name = "Held Axe"; held.transform.SetParent(pivot, false);
        held.transform.localScale = Vector3.one * 0.65f;
        foreach (var child in held.GetComponentsInChildren<Transform>()) child.gameObject.layer = 2;
        tool.heldTool = held;
        var hud = player.gameObject.AddComponent<ForestControlsHUD>(); hud.view = view; hud.tool = tool;
        pivot.gameObject.SetActive(false);
        var pickup = new GameObject("Axe Pickup");
        var props = GameObject.Find("Props");
        if (props != null) pickup.transform.SetParent(props.transform);
        var position = player.transform.position + player.transform.forward * 2.1f;
        position.y = Terrain.activeTerrain.SampleHeight(position) + Terrain.activeTerrain.transform.position.y + 1.25f;
        pickup.transform.position = position;
        pickup.AddComponent<ForestToolPickup>();
        var hitbox = pickup.AddComponent<BoxCollider>(); hitbox.size = new Vector3(0.65f, 1.1f, 0.45f);
        var pickupModel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Axe));
        pickupModel.transform.SetParent(pickup.transform, false); pickupModel.transform.localRotation = Quaternion.Euler(0, 90, 0);
        var stand = GameObject.CreatePrimitive(PrimitiveType.Cube); stand.name = "Tool Stand";
        stand.transform.SetParent(pickup.transform, false); stand.transform.localPosition = new Vector3(0,-0.8f,0);
        stand.transform.localScale = new Vector3(0.6f,0.9f,0.4f);
        PrefabUtility.SaveAsPrefabAssetAndConnect(player.gameObject, "Assets/Game/Prefabs/ForestPlayer.prefab", InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
    }
    private static AnimationClip Clip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(x => !x.name.StartsWith("__preview"));
    }
}
