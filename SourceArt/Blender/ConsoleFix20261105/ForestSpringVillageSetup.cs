using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestSpringVillageSetup
{
    public const string Source="C:/Users/pkt10/Documents/Codex3D/Models/SpringVillage20261104";
    const string Folder="Assets/Game/World/SpringVillage";
    [Serializable] class Palette { public Color color; }
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static void FolderAsset(string path)
    {
        if(AssetDatabase.IsValidFolder(path))return;
        int s=path.LastIndexOf('/');FolderAsset(path.Substring(0,s));AssetDatabase.CreateFolder(path.Substring(0,s),path.Substring(s+1));
    }
    static ForestWorkZone Zone(string name,Vector3 center,Transform parent,Color color)
    {
        var o=new GameObject(name);o.transform.SetParent(parent);o.transform.position=center;
        var z=o.AddComponent<ForestWorkZone>();z.displayName=name;z.radius=78;z.color=color;return z;
    }
    static GameObject Primitive(PrimitiveType type,string name,Transform parent,Vector3 local,Vector3 scale,Material material)
    {
        var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=local;o.transform.localScale=scale;
        o.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());return o;
    }
    static Material Material(string name,Color color)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.color=color;m.SetFloat("_Smoothness",.15f);return m;
    }
    static void Label(Transform parent,string name,string text,Vector3 position,Color color)
    {
        var o=new GameObject(name);o.transform.SetParent(parent);o.transform.position=position;
        var t=o.AddComponent<TextMesh>();t.text=text;t.characterSize=.075f;t.fontSize=72;t.anchor=TextAnchor.MiddleCenter;t.color=color;
        var template=ForestDirectionSignSetup.TextMaterial();if(template!=null){o.GetComponent<MeshRenderer>().sharedMaterial=template;t.font=Resources.Load<Font>("Fonts/NanumGothic-Regular");}
    }
    public static string Apply()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        Require(!Application.isPlaying&&scene.path=="Assets/Scenes/Gameplay/ForestPlayground.unity","Open forest gameplay in Edit mode");
        Require(GameObject.Find("Spring Village and Three Districts")==null,"Spring village already applied");
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();Require(game!=null&&game.trees.Length==272,"Expected original connected world");
        EditorSceneManager.SaveScene(scene);File.Copy(scene.path,Source+"/ForestPlayground.before-spring.unity",false);
        if(File.Exists(game.checkpoint.SavePath))File.Copy(game.checkpoint.SavePath,Source+"/checkpoint-before-spring.json",false);
        FolderAsset(Folder);FolderAsset(Folder+"/Materials");FolderAsset(Folder+"/Textures");
        string asset="Assets/Generated/Blender/SpringVillageWorld.fbx";
        AssetDatabase.ImportAsset(asset,ImportAssetOptions.ForceSynchronousImport);
        var importer=(ModelImporter)AssetImporter.GetAtPath(asset);importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.isReadable=true;
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(asset);
        var materials=new Dictionary<string,Material>();
        foreach(var original in model.GetComponentsInChildren<MeshRenderer>(true).SelectMany(x=>x.sharedMaterials).Where(x=>x!=null).GroupBy(x=>x.name).Select(x=>x.First()))
        {
            var m=Material(original.name,original.color);m.SetFloat("_Cull",0);
            string shortName=m.name.Substring(3);
            string texture=shortName.StartsWith("Roof")?"roof_tiles":shortName=="Honey"||shortName=="Timber"||shortName=="Bark"?"medieval_wood":shortName=="Stone"||shortName=="Rock"?"medieval_blocks_02":null;
            if(texture!=null)
            {
                var normal=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/World/MedievalDistricts/Textures/"+texture+"_nor_gl.jpg");
                m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",.3f);m.EnableKeyword("_NORMALMAP");
            }
            if(shortName.Contains("Grass")||shortName=="Meadow")
            {
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/SpringGrass.png");
                if(tex!=null){m.SetTexture("_BaseMap",tex);m.color=Color.white;}
            }
            AssetDatabase.CreateAsset(m,Folder+"/Materials/"+m.name+".mat");materials.Add(m.name,m);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),m.name),m);
        }
        importer.SaveAndReimport();
        var world=new GameObject("Spring Village and Three Districts");Undo.RegisterCreatedObjectUndo(world,"Spring village remake");
        model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(asset));model.transform.SetParent(world.transform,false);
        foreach(var mf in model.GetComponentsInChildren<MeshFilter>())
        {
            mf.gameObject.isStatic=true;
            if(mf.name.StartsWith("COL_"))mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
        }
        var layout=new GameObject("Spring Story Gameplay");
        var forest=Zone("서쪽 숲",new Vector3(-150,1,0),layout.transform,new Color(.42f,.75f,.24f));forest.toolHint="1 도끼 · 목재를 주워 주민에게";
        var mine=Zone("북쪽 광산",new Vector3(0,1,175),layout.transform,new Color(.65f,.74f,.82f));mine.toolHint="2 곡괭이 · 돌을 주워 주민에게";
        var farm=Zone("동쪽 농장",new Vector3(150,1,0),layout.transform,new Color(.96f,.79f,.3f));farm.toolHint="3 괭이 · 채소 수확";
        var village=Zone("봄빛 마을",new Vector3(0,1,0),layout.transform,new Color(.96f,.72f,.57f));village.radius=80;village.toolHint="주민 대화 · 퀘스트 수락과 전달 · 저장";
        var retained=game.trees.Where(w=>w.kind==ForestWorkTree.WorkKind.Tree||w.kind==ForestWorkTree.WorkKind.Ore||w.GetComponent<ForestCropWork>()!=null).ToArray();
        int ti=0,oi=0,ci=0;
        var treeBark=Material("Spring Tree Bark",new Color(.42f,.28f,.13f));AssetDatabase.CreateAsset(treeBark,Folder+"/Materials/SpringTreeBark.mat");
        var treeGreen=Material("Spring Tree Leaves",new Color(.26f,.55f,.10f));AssetDatabase.CreateAsset(treeGreen,Folder+"/Materials/SpringTreeLeaves.mat");
        foreach(var w in retained)
        {
            w.prerequisite=null;w.needsShovelPreparation=false;w.preparationOnly=false;w.transform.localScale=Vector3.one;w.enabled=true;w.gameObject.SetActive(true);w.requiredHits=w.kind==ForestWorkTree.WorkKind.Soil?3:6;
            if(w.kind==ForestWorkTree.WorkKind.Tree)
            {
                w.transform.SetParent(forest.transform,true);int row=ti/15,column=ti%15;
                float x=-211+column*8.1f,z=-59+row*10.5f;if(Mathf.Abs(z)<6)z+=z<0?-8:8;
                w.transform.position=new Vector3(x,1,z);ti++;
                if(w.visual!=null)UnityEngine.Object.DestroyImmediate(w.visual);
                var vis=new GameObject("Spring Tree Canopy");vis.transform.SetParent(w.transform,false);w.visual=vis;
                float radius=.38f+ti%3*.055f,height=4.8f+ti%4*.45f;
                Primitive(PrimitiveType.Cylinder,"Visible trunk",vis.transform,new Vector3(0,height/2,0),new Vector3(radius*2,height/2,radius*2),treeBark);
                for(int k=0;k<3;k++)Primitive(PrimitiveType.Sphere,"Fresh foliage "+k,vis.transform,new Vector3((k-1)*.65f,height-.3f+k*.65f,0),new Vector3(3.2f,2.6f,3.1f),treeGreen);
                foreach(var collider in w.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(collider);
                var trunk=w.gameObject.AddComponent<CapsuleCollider>();trunk.radius=radius;trunk.height=height;trunk.center=Vector3.up*(height/2);w.workCollider=trunk;
            }
            else if(w.kind==ForestWorkTree.WorkKind.Ore)
            {
                w.transform.SetParent(mine.transform,true);w.transform.position=new Vector3(oi%2==0?-4.4f:4.4f,1,165+oi/2*10);oi++;
            }
            else
            {
                w.transform.SetParent(farm.transform,true);w.transform.position=new Vector3(112+ci%12*7.8f,1,-36+ci/12*14);ci++;
            }
            w.transform.localScale=Vector3.one;w.ResetWork();EditorUtility.SetDirty(w);
        }
        var npcs=UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).ToList();Require(npcs.Count==2,"Expected two resident templates");
        var third=UnityEngine.Object.Instantiate(npcs[0].gameObject).GetComponent<ForestNpc>();npcs.Add(third);
        string[] names={"이장 나루","석공 단","농부 봄"};Vector3[] positions={new Vector3(-10,1,-12),new Vector3(12,1,20),new Vector3(15,1,-12)};
        for(int i=0;i<3;i++)
        {
            var npc=npcs[i];npc.transform.SetParent(layout.transform,true);npc.transform.position=positions[i];npc.name=names[i];npc.displayName=names[i];npc.checkpoint=true;
            var anchor=new GameObject(names[i]+" · 저장 위치");anchor.transform.SetParent(layout.transform);anchor.transform.position=positions[i]+Vector3.back*2.4f;anchor.transform.rotation=Quaternion.identity;npc.respawnPoint=anchor.transform;
            npc.lines=new[]{"봄 축제를 준비하고 있어요. 퀘스트를 수락하고 수확물을 가져다주세요."};
            var label=npc.GetComponent<ForestNpcLabel>();if(label!=null)EditorUtility.SetDirty(label);
        }
        // Extract retained gameplay before removing all superseded world roots.
        game.trees=retained;game.zones=new[]{forest,mine,farm,village};game.pickup=null;
        foreach(var root in scene.GetRootGameObjects())
        {
            if(root==world||root==layout||root==game.gameObject||root.GetComponentInChildren<ForestPlayerController>(true)!=null||root.GetComponentsInChildren<Light>(true).Any(l=>l.type==LightType.Directional))continue;
            UnityEngine.Object.DestroyImmediate(root);
        }
        var story=game.gameObject.AddComponent<ForestStoryQuests>();game.story=story;story.game=game;
        story.chapters=new[]{
            new ForestStoryQuests.Chapter{title="1장 · 축제의 첫 손길",resident=npcs[0],destination=forest,item=ForestResource.Wood,amount=6,request="봄 축제에 쓸 긴 식탁을 만들고 싶어요. 서쪽 숲에서 목재 6개를 모아 주실래요? 도끼로 나무를 베고 떨어진 아이템을 주워 주세요.",thanks="목재 덕분에 식탁을 만들 수 있겠어요! 다음은 석공 단에게 가 보세요."},
            new ForestStoryQuests.Chapter{title="2장 · 광장의 약속",resident=npcs[1],destination=mine,item=ForestResource.Stone,amount=6,request="함께 앉을 광장을 다듬을 돌이 필요해요. 북쪽 광산 터널에서 곡괭이로 돌 6개를 캐서 가져다주세요.",thanks="튼튼한 광장이 완성될 거예요. 마지막으로 농부 봄의 축제 음식을 도와주세요."},
            new ForestStoryQuests.Chapter{title="3장 · 함께 나누는 봄",resident=npcs[2],destination=farm,item=ForestResource.Carrot,amount=3,request="이웃들과 나눌 따뜻한 채소 수프를 끓일 거예요. 동쪽 농장에서 괭이로 당근 3개를 수확해서 가져다주세요.",thanks="재료가 모두 모였어요! 봄 축제의 주인공은 우리 마을의 새로운 이웃, 당신이에요."}
        };
        for(int i=0;i<4;i++)
        {
            var o=new GameObject("Mine warm light "+i);o.transform.SetParent(layout.transform);o.transform.position=new Vector3(0,5.8f,158+i*10);var light=o.AddComponent<Light>();light.type=LightType.Point;light.range=15;light.intensity=3;light.color=new Color(1,.83f,.57f);
        }
        Label(layout.transform,"Village directions","북 ↑ 광산\n서 ← 숲     농장 → 동\n남 ↓ 봄 들판",new Vector3(8,3,0),new Color(.21f,.31f,.18f));
        game.wallet.initialDebt=0;game.clock.startingHour=10;game.clock.secondsPerDay=2400;
        if(game.clock.sun!=null){game.clock.sun.intensity=1.5f;game.clock.sun.color=new Color(1,.97f,.89f);}
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=200;RenderSettings.fogEndDistance=600;RenderSettings.fogColor=new Color(.67f,.84f,.93f);RenderSettings.ambientLight=new Color(.65f,.75f,.69f);
        if(RenderSettings.skybox!=null){var sky=new Material(RenderSettings.skybox);sky.name="Spring blue sky";if(sky.HasProperty("_SkyTint"))sky.SetColor("_SkyTint",new Color(.44f,.69f,.85f));if(sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",1.15f);AssetDatabase.CreateAsset(sky,Folder+"/SpringSky.mat");RenderSettings.skybox=sky;}
        game.player.ResetPosition(new Vector3(0,1.12f,-19),Quaternion.identity);
        PrefabUtility.RecordPrefabInstancePropertyModifications(game.player.transform);
        Require(retained.Length==258&&ti==180&&oi==6&&ci==72,"All retained work targets must be in the three districts");
        EditorUtility.SetDirty(game);EditorUtility.SetDirty(game.wallet);EditorUtility.SetDirty(game.clock);EditorUtility.SetDirty(story);
        PrefabUtility.SaveAsPrefabAsset(world,Folder+"/SpringVillageWorld.prefab");
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=world;SceneView.lastActiveSceneView?.Frame(new Bounds(new Vector3(0,10,0),new Vector3(155,50,170)),false);
        return "Spring village saved: 13 exteriors, north mine / west forest / east farm, 258 work targets, 3 residents and 3 story chapters. Old construction, excavation, trading and world scenery removed.";
    }
}
