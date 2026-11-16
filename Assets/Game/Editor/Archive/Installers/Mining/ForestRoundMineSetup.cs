using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestRoundMineSetup
{
    public const string Source="C:/Users/pkt10/Documents/Codex3D/Models/RoundMine20261105";
    public const string Folder="Assets/Game/World/RoundMine";
    public static readonly Vector3 Center=new Vector3(0,1,179);
    [Serializable] public class Mat {public string name;public float[] color;}
    [Serializable] public class Layout {public string[] models;public Mat[] materials;public float[][] rocks,lamps;}
    static void Check(bool pass,string error){if(!pass)throw new InvalidOperationException(error);}
    static void FolderAsset(string path){if(AssetDatabase.IsValidFolder(path))return;int i=path.LastIndexOf('/');FolderAsset(path.Substring(0,i));AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));}
    public static string Apply()
    {
        Check(!Application.isPlaying,"Edit mode required");var g=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();var scene=g.gameObject.scene;
        Check(scene.path=="Assets/Scenes/Gameplay/ForestPlayground.unity"&&GameObject.Find("Rounded Mine Chamber")==null,"Open original story scene; mine setup must not already exist");
        var ores=g.trees.Where(t=>t.kind==ForestWorkTree.WorkKind.Ore).ToArray();Check(ores.Length==6,"Six original ore work owners required");
        var ids=g.trees.Select(t=>ForestCheckpoint.StableId(t.transform)).ToArray();EditorSceneManager.SaveScene(scene);File.Copy(scene.path,Source+"/ForestPlayground.before-round-mine.unity",false);
        const string pickPrefab="Assets/Props/Veresen/BasicTools/Prefabs/pickaxe.prefab";File.Copy(pickPrefab,Source+"/pickaxe.before.prefab",false);
        if(File.Exists(g.checkpoint.SavePath))File.Copy(g.checkpoint.SavePath,Source+"/checkpoint-before-mine.json",false);
        var layout=Newtonsoft.Json.JsonConvert.DeserializeObject<Layout>(File.ReadAllText(Source+"/mine-layout.json"));
        FolderAsset(Folder);FolderAsset(Folder+"/Materials");FolderAsset(Folder+"/Models");FolderAsset(Folder+"/Prefabs");
        var materials=new Dictionary<string,Material>();
        foreach(var data in layout.materials)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=data.name};m.SetColor("_BaseColor",new Color(data.color[0],data.color[1],data.color[2],1));m.SetFloat("_Smoothness",.10f);m.enableInstancing=true;
            if(data.name.Contains("Stone")||data.name.EndsWith("Floor"))
            {
                m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/World/NatureQuality/Textures/GraniteAlbedo.png"));m.SetColor("_BaseColor",new Color(data.color[0]*1.2f,data.color[1]*1.2f,data.color[2]*1.2f,1));
                m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/World/NatureQuality/Textures/GraniteNormal.png"));m.SetFloat("_BumpScale",.18f);m.EnableKeyword("_NORMALMAP");
            }
            if(data.name.EndsWith("Lamp")){m.SetColor("_EmissionColor",new Color(2.0f,1.13f,.30f));m.EnableKeyword("_EMISSION");}
            AssetDatabase.CreateAsset(m,Folder+"/Materials/"+data.name+".mat");materials.Add(data.name,m);
        }
        var root=new GameObject("Rounded Mine Chamber");root.transform.position=Center;
        foreach(string name in layout.models)
        {
            string path="Assets/Generated/Blender/"+name+".fbx";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.importAnimation=false;importer.isReadable=true;
            foreach(var m in materials)importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),m.Key),m.Value);importer.SaveAndReimport();
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);model.transform.localPosition=Vector3.zero;
            foreach(var f in model.GetComponentsInChildren<MeshFilter>(true))
            {
                f.gameObject.SetActive(true);f.GetComponent<Renderer>().enabled=true;f.gameObject.isStatic=true;
                if(f.sharedMesh.name.StartsWith("COL_"))f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            }
            PrefabUtility.SaveAsPrefabAsset(model,Folder+"/Prefabs/"+name+".prefab");
        }
        for(int i=0;i<layout.lamps.Length;i++)
        {
            var p=layout.lamps[i];var o=new GameObject("Mine lantern light "+i);o.transform.SetParent(root.transform,false);o.transform.localPosition=new Vector3(p[0],p[1],p[2]);
            var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.80f,.57f);l.intensity=i<6?12f:3.5f;l.range=i<6?17:10;l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForcePixel;
        }
        var fill=new GameObject("Mine soft ambient fill");fill.transform.SetParent(root.transform,false);fill.transform.localPosition=Vector3.up*6.5f;var fillLight=fill.AddComponent<Light>();fillLight.type=LightType.Point;fillLight.color=new Color(.75f,.82f,1);fillLight.intensity=25;fillLight.range=22;fillLight.shadows=LightShadows.None;fillLight.renderMode=LightRenderMode.ForcePixel;
        var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;pipeline.maxAdditionalLightsCount=8;EditorUtility.SetDirty(pipeline);
        GameObject.Find("COL_NorthMineTunnel").SetActive(false);GameObject.Find("Natural mine rock shell").SetActive(false);
        float[] yaws={24,135,260,77,190,312};var placements=new List<object>();
        for(int i=0;i<ores.Length;i++)
        {
            var w=ores[i];w.transform.position=Center+new Vector3(layout.rocks[i][0],0,layout.rocks[i][1]);w.transform.rotation=Quaternion.Euler(0,yaws[i],0);w.visual.transform.localScale=Vector3.one*.94f;
            w.visual.transform.localRotation=AssetDatabase.LoadAssetAtPath<GameObject>(ForestNatureQualitySetup.Folder+"/Prefabs/"+w.visual.name+".prefab").transform.localRotation;
            var renderers=w.visual.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);w.transform.position+=Vector3.up*(1.05f-bounds.min.y);
            w.prerequisite=null;w.needsShovelPreparation=false;w.ResetWork();EditorUtility.SetDirty(w);EditorUtility.SetDirty(w.transform);
            placements.Add(new{name=w.name,position=new[]{w.transform.position.x,w.transform.position.y,w.transform.position.z},saveId=ForestCheckpoint.StableId(w.transform)});
        }
        g.zones.First(z=>z.displayName.Contains("광산")).transform.position=Center;
        g.story.chapters[1].request="함께 앉을 광장을 다듬을 돌이 필요해요. 북쪽의 둥근 광산에서 곡괭이로 돌 6개를 캐서 가져다주세요.";EditorUtility.SetDirty(g.story);
        var original=g.inventory.toolModels[1].GetComponent<MeshFilter>().sharedMesh;
        var edited=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Source+"/pickaxe-edited.json"));var vertices=edited["vertices"].ToObject<float[][]>();var normals=edited["normals"].ToObject<float[][]>();
        var mesh=UnityEngine.Object.Instantiate(original);mesh.name="RM_Pickaxe_HeadVertical";var newVertices=vertices.Select(v=>new Vector3(v[0],v[1],v[2])).ToArray();
        Check(newVertices.Length==original.vertexCount,"Pickaxe topology changed");for(int i=93;i<newVertices.Length;i++)Check(newVertices[i].Equals(original.vertices[i]),"Handle vertex moved: "+i);
        mesh.vertices=newVertices;mesh.normals=normals.Select(v=>new Vector3(v[0],v[1],v[2])).ToArray();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/Models/PickaxeHeadVertical.asset");
        var prefab=PrefabUtility.LoadPrefabContents(pickPrefab);
        try{foreach(var f in prefab.GetComponentsInChildren<MeshFilter>(true))f.sharedMesh=mesh;foreach(var c in prefab.GetComponentsInChildren<MeshCollider>(true))c.sharedMesh=mesh;PrefabUtility.SaveAsPrefabAsset(prefab,pickPrefab);}finally{PrefabUtility.UnloadPrefabContents(prefab);}
        g.tool.pickaxeContactPoint=new Vector3(.39f,.48f,0);EditorUtility.SetDirty(g.tool);Physics.SyncTransforms();
        Check(g.inventory.toolModels[1].GetComponent<MeshFilter>().sharedMesh==mesh,"Scene did not inherit updated pickaxe geometry");
        Check(g.trees.Select(t=>ForestCheckpoint.StableId(t.transform)).SequenceEqual(ids),"Harvest save identities changed");
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText(Source+"/unity-setup.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{ores=placements,workIds=ids,pickaxeHandleVerticesUnchanged=65},Newtonsoft.Json.Formatting.Indented));
        return "Rounded mine, six original interactive ore rocks, lighting and head-only pickaxe rotation saved";
    }
}
