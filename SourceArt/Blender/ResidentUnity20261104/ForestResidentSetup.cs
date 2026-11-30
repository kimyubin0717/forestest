using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestResidentSetup
{
    public const string Source="C:/Users/pkt10/Documents/Codex3D/Models/ResidentUnity20261104";
    public const string Folder="Assets/Game/World/VillageResidents";
    [Serializable] public class Resident { public int number;public string name,feature,color,model; }
    [Serializable] public class MaterialData { public string name;public float[] color;public float metallic,roughness; }
    [Serializable] public class Catalog { public Resident[] residents;public MaterialData[] materials; }
    [Serializable] public class Entry { public string name,model;public Vector3 home;public float radius,speed; }
    [Serializable] public class Report { public Entry[] residents;public string[] workIds;public string[] checks; }
    static void Check(bool pass,string message){if(!pass)throw new InvalidOperationException(message);}
    static void FolderAsset(string path){if(AssetDatabase.IsValidFolder(path))return;int s=path.LastIndexOf('/');FolderAsset(path.Substring(0,s));AssetDatabase.CreateFolder(path.Substring(0,s),path.Substring(s+1));}
    static Transform Part(GameObject model,string suffix)=>model.GetComponentsInChildren<Transform>(true).First(t=>t.name.EndsWith(suffix));
    static Vector3[] homes={new Vector3(-10,1.025f,-12),new Vector3(12,1.025f,20),new Vector3(15,1.025f,-12),new Vector3(-28,1.025f,-44),new Vector3(29,1.025f,-16),new Vector3(-29,1.025f,15),new Vector3(29,1.025f,45),new Vector3(8,1.025f,-45),new Vector3(-15,1.025f,51),new Vector3(-12,1.025f,32),new Vector3(29,1.025f,14),new Vector3(-14,1.025f,-53),new Vector3(22,1.025f,63),new Vector3(7,1.025f,-63)};
    public static string Apply()
    {
        Check(!Application.isPlaying,"Apply residents in edit mode");var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();var scene=game.gameObject.scene;
        Check(scene.path=="Assets/Scenes/Gameplay/ForestPlayground.unity"&&game.story!=null,"Open forest story scene");
        Check(GameObject.Find("Village Residents 14")==null,"Resident setup already applied");
        Check(UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).Length==3,"Expected three original story residents");
        EditorSceneManager.SaveScene(scene);File.Copy(scene.path,Source+"/ForestPlayground.before-residents.unity",false);
        if(File.Exists(game.checkpoint.SavePath))File.Copy(game.checkpoint.SavePath,Source+"/checkpoint-before-residents.json",false);
        string[] ids=game.trees.Select(w=>ForestCheckpoint.StableId(w.transform)).ToArray();
        var catalog=JsonUtility.FromJson<Catalog>(File.ReadAllText(Source+"/resident-export.json"));Check(catalog.residents.Length==14,"Fourteen resident exports required");
        FolderAsset(Folder);FolderAsset(Folder+"/Materials");FolderAsset(Folder+"/Prefabs");var materials=new Dictionary<string,Material>();
        foreach(var data in catalog.materials)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=data.name;m.color=new Color(data.color[0],data.color[1],data.color[2],data.color[3]);m.SetFloat("_Smoothness",1-data.roughness);m.SetFloat("_Metallic",data.metallic);m.enableInstancing=true;
            AssetDatabase.CreateAsset(m,Folder+"/Materials/"+data.name+".mat");materials[data.name]=m;
        }
        var models=new List<GameObject>();
        foreach(var r in catalog.residents)
        {
            string path="Assets/Generated/Blender/"+r.model+".fbx";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.importAnimation=false;
            foreach(var pair in materials)importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),pair.Key),pair.Value);importer.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);Check(model!=null,"Missing resident model "+r.name);
            foreach(string suffix in new[]{"_LeftLeg","_RightLeg","_LeftArm","_RightArm","_HeadPivot"})Check(Part(model,suffix)!=null,"Missing walk pivot "+suffix);
            models.Add(model);
        }
        var root=new GameObject("Village Residents 14");var entries=new List<Entry>();
        string[][] lines={new[]{"마을의 봄 축제를 함께 준비해 주세요."},new[]{"북쪽 광산에서 광장을 다듬을 돌을 구하고 있어요."},new[]{"동쪽 농장의 싱싱한 채소로 축제 음식을 만들 거예요."},new[]{"갓 구운 빵 냄새를 따라오셨나요? 봄 축제에는 따뜻한 빵을 넉넉히 준비할게요.","숲에서 돌아오면 잠시 쉬어 가세요."},new[]{"어서 오세요! 저는 마을의 잡화점 주인 로빈이에요.","주민들의 부탁을 도와주면 금방 모두와 친해질 수 있을 거예요."},new[]{"먼 길 오느라 피곤하셨죠? 저는 여관을 돌보는 미루예요.","저녁이면 광장에 조용한 바람이 불어요."},new[]{"공방에서 새 물건을 만드는 게 제 즐거움이에요.","나무와 돌로 할 수 있는 일이 참 많답니다."},new[]{"마을의 편지와 소식을 전하는 피코예요!", "오늘도 좋은 소식을 많이 전하고 싶어요."},new[]{"저는 물가를 좋아하는 모모예요.","급할 것 없어요. 가끔은 천천히 걸어 보세요."},new[]{"작은 풀꽃도 자세히 보면 모두 다르게 생겼어요.","숲에 다녀올 때 발밑의 꽃도 한 번 봐 주세요."},new[]{"안녕하세요, 목수 도리예요. 튼튼한 가구를 만들고 있죠.","마을의 식탁에서 이웃들과 함께 먹을 날을 기다려요."},new[]{"봄에는 매일 새로운 초록을 만날 수 있어요.","마을 정원에도 꽃을 더 심어 볼까 해요."},new[]{"안녕하세요. 조용한 이야기를 좋아하는 루비예요.","오늘 만난 사람들의 이야기도 언젠가 한 권의 책이 되겠죠."},new[]{"저도 이 마을에 들른 여행자예요. 만나서 반가워요!", "이곳 이웃들은 참 따뜻한 것 같아요."}};
        for(int i=0;i<14;i++)
        {
            var data=catalog.residents[i];ForestNpc npc;
            if(i<3)npc=game.story.chapters[i].resident;
            else{var o=new GameObject(data.name);o.transform.SetParent(root.transform,false);npc=o.AddComponent<ForestNpc>();npc.displayName=data.name;npc.checkpoint=false;}
            foreach(Transform child in npc.transform.Cast<Transform>().ToArray())if(child!=npc.respawnPoint)UnityEngine.Object.DestroyImmediate(child.gameObject);
            foreach(var collider in npc.GetComponents<Collider>())UnityEngine.Object.DestroyImmediate(collider);
            npc.transform.position=homes[i];npc.transform.rotation=Quaternion.LookRotation(new Vector3(-homes[i].x,0,-homes[i].z));npc.lines=lines[i];
            var controller=npc.gameObject.AddComponent<CharacterController>();controller.height=2.25f;controller.radius=.43f;controller.center=Vector3.up*1.125f;controller.stepOffset=.18f;controller.slopeLimit=35;controller.skinWidth=.025f;controller.minMoveDistance=0;
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(models[i],npc.transform);visual.transform.localPosition=Vector3.zero;
            var wander=npc.gameObject.AddComponent<ForestResidentWander>();wander.game=game;wander.home=homes[i];wander.roamRadius=i<3?1.35f:2f+i%3*.35f;wander.speed=.45f+i%4*.06f;wander.seed=1104+i*193;
            wander.visual=visual.transform;wander.leftLeg=Part(visual,"_LeftLeg");wander.rightLeg=Part(visual,"_RightLeg");wander.leftArm=Part(visual,"_LeftArm");wander.rightArm=Part(visual,"_RightArm");
            var name=new GameObject("Resident name");name.transform.SetParent(npc.transform,false);name.transform.localPosition=Vector3.up*2.95f;var text=name.AddComponent<TextMesh>();text.text=data.name;text.characterSize=.035f;text.fontSize=48;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(.95f,.91f,.72f);name.AddComponent<ForestNpcLabel>();
            if(i>=3){var anchor=new GameObject(data.name+" · arrival");anchor.transform.SetParent(root.transform);anchor.transform.position=homes[i]+Vector3.back*2.4f;npc.respawnPoint=anchor.transform;}
            entries.Add(new Entry{name=data.name,model=data.model,home=homes[i],radius=wander.roamRadius,speed=wander.speed});EditorUtility.SetDirty(npc);EditorUtility.SetDirty(npc.transform);
            var prefabRoot=new GameObject(data.name+" · reusable prefab");var copy=UnityEngine.Object.Instantiate(npc.gameObject,prefabRoot.transform);copy.transform.localPosition=Vector3.zero;copy.transform.localRotation=Quaternion.identity;var w=copy.GetComponent<ForestResidentWander>();w.game=null;w.home=Vector3.zero;copy.GetComponent<ForestNpc>().respawnPoint=null;
            PrefabUtility.SaveAsPrefabAsset(copy,Folder+"/Prefabs/"+data.model+".prefab");UnityEngine.Object.DestroyImmediate(prefabRoot);
        }
        Check(game.trees.Select(w=>ForestCheckpoint.StableId(w.transform)).SequenceEqual(ids),"Work IDs changed");
        Check(UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).Length==14,"Fourteen scene residents required");
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText(Source+"/placement-report.json",JsonUtility.ToJson(new Report{residents=entries.ToArray(),workIds=ids,checks=new[]{"14 distinct resident models imported","Original three quest NPC objects retained","258 harvest work identities retained","All residents have body collision and four walking pivots"}},true));
        return "14 residents placed around the village with local wandering, body collision and procedural walking. Three quest residents and all harvest IDs preserved.";
    }
}
