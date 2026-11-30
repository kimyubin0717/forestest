using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class ForestForwardGripSetup
{
    public const string Folder = "Assets/Game/Prefabs/ForwardGrip";
    public static string Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.isDirty || scene.name != "ForestPlayground")
            throw new InvalidOperationException("Use the saved gameplay scene in edit mode; preserve unsaved changes.");
        var live = scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ForestFirstPersonTool>(true)).Single();
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory("Assets/Game/Materials/ForwardGrip");
        AssetDatabase.Refresh();
        var previous = SceneManager.GetActiveScene();
        var temporary = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(temporary);
            foreach (string name in new[] {"FPG_LeftMitten", "FPG_RightMitten", "FPG_SimpleSleeve"}) BuildModel(name);
        }
        finally { SceneManager.SetActiveScene(previous); EditorSceneManager.CloseScene(temporary, true); }
        using (var scope = new PrefabUtility.EditPrefabContentsScope("Assets/Game/Prefabs/ForestPlayer.prefab"))
            Configure(scope.prefabContentsRoot.GetComponent<ForestFirstPersonTool>());
        Configure(live);
        foreach (var component in new Component[] {live,live.presentation,live.GetComponent<ForestTwoHandGrip>(),live.viewCamera})
        {
            EditorUtility.SetDirty(component);
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "Applied forward grip models to ForestPlayer.prefab and ForestPlayground; gameplay references preserved.";
    }

    private static void BuildModel(string name)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Blender/"+name+".fbx");
        if(source==null) throw new InvalidOperationException("Missing model: "+name);
        var root = new GameObject(name);
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.transform.SetParent(root.transform,false);
            model.transform.localScale = new Vector3(-1,1,1);
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var imported=materials[i];
                    string path="Assets/Game/Materials/ForwardGrip/"+imported.name+".mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(mat==null)
                    {
                        mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        mat.name=imported.name;
                        mat.SetColor("_BaseColor",imported.HasProperty("_BaseColor")?imported.GetColor("_BaseColor"):imported.color);
                        mat.SetFloat("_Smoothness",.08f);
                        AssetDatabase.CreateAsset(mat,path);
                    }
                    materials[i]=mat;
                }
                renderer.sharedMaterials=materials;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach(var child in root.GetComponentsInChildren<Transform>())child.gameObject.layer=2;
            PrefabUtility.SaveAsPrefabAsset(root,Folder+"/"+name+".prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    public static void Configure(ForestFirstPersonTool tool)
    {
        var rig=tool.GetComponent<ForestTwoHandGrip>();
        if(rig==null||tool.rightHand==null)throw new InvalidOperationException("Two-hand rig missing.");
        Replace(rig.leftHand,"FPG_LeftMitten");
        Replace(rig.rightHand,"FPG_RightMitten");
        Replace(rig.leftForearm,"FPG_SimpleSleeve");
        Replace(rig.rightForearm,"FPG_SimpleSleeve");
        rig.upperGrip=rig.lowerGrip=0;
        rig.leftArmOrigin=new Vector3(-.32f,-.53f,.15f);
        rig.rightArmOrigin=new Vector3(.32f,-.53f,.15f);
        tool.holdPosition=new Vector3(0,-.29f,.68f);
        tool.viewCamera.nearClipPlane=.03f;
        tool.rightHand.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        tool.presentation.twoHandGrip=rig;
        tool.presentation.ResetPose();
        tool.UpdatePresentation();
    }

    private static void Replace(Transform parent,string model)
    {
        if(parent.GetComponent<Renderer>()!=null)parent.GetComponent<Renderer>().enabled=false;
        foreach(Transform child in parent)child.gameObject.SetActive(child.name==model);
        if(parent.Find(model)!=null)return;
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+model+".prefab"),parent);
        instance.name=model;
        instance.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
    }
}
