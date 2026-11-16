using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class ForestQuestMarkerSetup
{
    [MenuItem("Forest/NPC/Rebuild quest marker models only")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play mode before rebuilding marker assets.");
        BuildMarker(false);BuildMarker(true);AssetDatabase.SaveAssets();
    }
    private static void BuildMarker(bool question)
    {
        const string folder="Assets/Game/Resources/QuestMarkers";Directory.CreateDirectory(folder);
        string name=question?"Ready":"Available";var mesh=ForestNpcQuestMarker.BuildMesh(question);
        string meshPath=folder+"/"+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if(saved==null){saved=mesh;AssetDatabase.CreateAsset(saved,meshPath);}else{EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);}
        string matPath=folder+"/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,matPath);}
        var color=question?new Color(.28f,.75f,1):new Color(1,.72f,.08f);
        material.SetColor("_BaseColor",color);material.SetColor("_EmissionColor",color*.45f);material.EnableKeyword("_EMISSION");material.SetFloat("_Smoothness",.45f);EditorUtility.SetDirty(material);
        var model=new GameObject(name+" quest model");model.transform.localScale=Vector3.one*.65f;
        try{model.AddComponent<MeshFilter>().sharedMesh=saved;var renderer=model.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;PrefabUtility.SaveAsPrefabAsset(model,folder+"/"+name+".prefab");}
        finally{UnityEngine.Object.DestroyImmediate(model);}
    }
}
