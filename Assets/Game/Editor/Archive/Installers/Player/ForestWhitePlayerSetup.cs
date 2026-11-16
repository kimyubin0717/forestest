using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class ForestWhitePlayerSetup
{
    private const string Folder = "Assets/Game/WhiteBigWalk";
    public static string Apply()
    {
        var scene=SceneManager.GetActiveScene();
        if(Application.isPlaying||scene.isDirty||scene.path!="Assets/Scenes/Gameplay/ForestPlayground.unity")
            throw new InvalidOperationException("Use the saved gameplay scene; do not overwrite unsaved changes.");
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        foreach(string name in new[]{"WhiteBigWalkBody","WhiteBigWalkFirstPerson"}){
            string path="Assets/Generated/Blender/"+name+".fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation=true;importer.optimizeGameObjects=false;importer.motionNodeName="Root";
            var clips=importer.defaultClipAnimations;
            foreach(var clip in clips){clip.loopTime=!clip.name.EndsWith("Jump");clip.lockRootRotation=true;clip.lockRootHeightY=true;clip.lockRootPositionXZ=true;}
            importer.clipAnimations=clips;importer.SaveAndReimport();
        }
        var bodyController=Controller(false);var fpController=Controller(true);
        var temporary=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try{
            SceneManager.SetActiveScene(temporary);
            BuildModel("WhiteBigWalkBody",bodyController,"WhiteBigWalkCharacter");
            BuildModel("WhiteBigWalkFirstPerson",fpController,"WhiteBigWalkFirstPerson");
        }finally{SceneManager.SetActiveScene(scene);EditorSceneManager.CloseScene(temporary,true);}
        using(var scope=new PrefabUtility.EditPrefabContentsScope("Assets/Game/Prefabs/ForestPlayer.prefab"))Configure(scope.prefabContentsRoot);
        var player=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ForestPlayerController>(true)).Single();
        Configure(player.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return "White character, Generic skeletons, nine clips and runtime animation/grip applied to player prefab and gameplay scene.";
    }

    private static AnimationClip Clip(bool fp,string name)
    {
        string path="Assets/Generated/Blender/WhiteBigWalk"+(fp?"FirstPerson":"Body")+".fbx";
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(c=>c.name=="WBW_"+(fp?"FP_":"")+name);
    }

    private static AnimatorController Controller(bool fp)
    {
        string path=Folder+"/"+(fp?"FirstPerson":"Body")+".controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);if(controller!=null)return controller;
        controller=AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
        var machine=controller.layers[0].stateMachine;
        var locomotion=machine.AddState("Locomotion");machine.defaultState=locomotion;
        var tree=new BlendTree{name="Idle Walk Run",blendParameter="Speed",useAutomaticThresholds=false};
        AssetDatabase.AddObjectToAsset(tree,controller);tree.AddChild(Clip(fp,"Idle"),0);tree.AddChild(Clip(fp,"Walk"),3.5f);tree.AddChild(Clip(fp,"Run"),5.5f);locomotion.motion=tree;
        if(fp){
            controller.AddParameter("Equipped",AnimatorControllerParameterType.Bool);
            var hold=machine.AddState("Hold");hold.motion=Clip(true,"Hold");
            var equip=locomotion.AddTransition(hold);equip.hasExitTime=false;equip.duration=.08f;equip.AddCondition(AnimatorConditionMode.If,0,"Equipped");
            var stow=hold.AddTransition(locomotion);stow.hasExitTime=false;stow.duration=.08f;stow.AddCondition(AnimatorConditionMode.IfNot,0,"Equipped");
        }else{
            controller.AddParameter("Airborne",AnimatorControllerParameterType.Bool);controller.AddParameter("Wave",AnimatorControllerParameterType.Trigger);
            var jump=machine.AddState("Jump");jump.motion=Clip(false,"Jump");
            var takeoff=locomotion.AddTransition(jump);takeoff.hasExitTime=false;takeoff.duration=.08f;takeoff.AddCondition(AnimatorConditionMode.If,0,"Airborne");
            var land=jump.AddTransition(locomotion);land.hasExitTime=false;land.duration=.12f;land.AddCondition(AnimatorConditionMode.IfNot,0,"Airborne");
            var wave=machine.AddState("Wave");wave.motion=Clip(false,"Wave");
            var greet=locomotion.AddTransition(wave);greet.hasExitTime=false;greet.duration=.1f;greet.AddCondition(AnimatorConditionMode.If,0,"Wave");
            var finish=wave.AddTransition(locomotion);finish.hasExitTime=true;finish.exitTime=1;finish.duration=.1f;
        }
        return controller;
    }

    private static void BuildModel(string sourceName,AnimatorController controller,string name)
    {
        var root=new GameObject(name);
        try{
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Blender/"+sourceName+".fbx");
            var model=(GameObject)PrefabUtility.InstantiatePrefab(source);model.transform.SetParent(root.transform,false);
            // Preserve the approved Blender X coordinates through this exporter's mirrored axis conversion.
            model.transform.localScale=new Vector3(-1,1,1);
            var animator=model.GetComponent<Animator>();animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>()){
                renderer.updateWhenOffscreen=true;var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++){
                    var imported=materials[i];string path=Folder+"/"+imported.name+".mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name=imported.name;mat.SetColor("_BaseColor",imported.HasProperty("_BaseColor")?imported.GetColor("_BaseColor"):imported.color);mat.SetFloat("_Smoothness",.08f);AssetDatabase.CreateAsset(mat,path);}
                    materials[i]=mat;
                }
                renderer.sharedMaterials=materials;
            }
            PrefabUtility.SaveAsPrefabAsset(root,Folder+"/"+name+".prefab");
        }finally{UnityEngine.Object.DestroyImmediate(root);}
    }

    public static void Configure(GameObject root)
    {
        var player=root.GetComponent<ForestPlayerController>();var tool=root.GetComponent<ForestFirstPersonTool>();var view=root.GetComponent<ForestFirstPersonView>();
        if(player.visual!=null&&player.visual.name!="White Big Walk Body")player.visual.gameObject.SetActive(false);
        var body=root.transform.Find("White Big Walk Body");
        if(body==null){body=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/WhiteBigWalkCharacter.prefab"),root.transform)).transform;body.name="White Big Walk Body";}
        var fp=tool.viewCamera.transform.Find("White Big Walk First Person");
        if(fp==null){fp=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/WhiteBigWalkFirstPerson.prefab"),tool.viewCamera.transform)).transform;fp.name="White Big Walk First Person";}
        body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);fp.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        player.visual=body;view.worldBody=body.GetComponentsInChildren<Renderer>();
        foreach(var renderer in view.worldBody)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        var old=tool.toolPivot.Find("Two Hand View Model");if(old!=null)foreach(var r in old.GetComponentsInChildren<Renderer>(true))r.enabled=false;
        foreach(var r in fp.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach(var child in fp.GetComponentsInChildren<Transform>())child.gameObject.layer=2;
        var animation=root.GetComponent<ForestWhitePlayerAnimation>()??root.AddComponent<ForestWhitePlayerAnimation>();
        animation.player=player;animation.tool=tool;animation.bodyAnimator=body.GetComponentInChildren<Animator>();animation.firstPersonAnimator=fp.GetComponentInChildren<Animator>();
        var bones=fp.GetComponentsInChildren<Transform>();
        animation.leftUpperArm=bones.Single(t=>t.name=="L_UpperArm");animation.leftForearm=bones.Single(t=>t.name=="L_Forearm");animation.leftHand=bones.Single(t=>t.name=="L_Hand");
        animation.rightUpperArm=bones.Single(t=>t.name=="R_UpperArm");animation.rightForearm=bones.Single(t=>t.name=="R_Forearm");animation.rightHand=bones.Single(t=>t.name=="R_Hand");
        tool.armModel=fp;tool.armAnimator=animation.firstPersonAnimator;
        foreach(var component in new Component[]{player,tool,view,animation}){EditorUtility.SetDirty(component);if(PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);}
    }
}
