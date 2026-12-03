using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestEveningTests
{
    private Scene scene;private GameObject root;
    private static Type T(string name)=>Type.GetType(name+", Assembly-CSharp",true);
    private static object Call(object value,string name,params object[] args)=>value.GetType().GetMethod(name).Invoke(value,args);
    private static void Set(object value,string name,object data)=>value.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(value,data);
    private Component Add(string name)=>root.AddComponent(T(name));
    [SetUp]public void Setup(){scene=EditorSceneManager.NewPreviewScene();root=new GameObject("evening regression");SceneManager.MoveGameObjectToScene(root,scene);}
    [TearDown]public void Cleanup()=>EditorSceneManager.ClosePreviewScene(scene);
    [Test]public void ShovelCannotBeGrantedAndOldSelectionMigratesToPickaxe()
    {
        var inventory=Add("ForestPlayerInventory");var models=new GameObject[8];
        for(int i=0;i<models.Length;i++){models[i]=new GameObject("tool "+i);models[i].transform.SetParent(root.transform);}
        Set(inventory,"toolModels",models);Call(inventory,"GrantTool",4);Assert.That(Call(inventory,"HasTool",4),Is.False);
        var owned=new bool[8];owned[4]=true;Call(inventory,"Restore",owned,4,true,null);
        Assert.That(Call(inventory,"HasTool",1),Is.True);Assert.That(Call(inventory,"HasTool",4),Is.False);
        Assert.That(inventory.GetType().GetProperty("SelectedSlot").GetValue(inventory),Is.EqualTo(1));
        Assert.That(Call(inventory,"CanWork",Enum.Parse(T("ForestWorkTree+WorkKind"),"Digging")),Is.True);
        Assert.That(((bool[])Call(inventory,"CaptureOwned")).Length,Is.EqualTo(9));Assert.That(owned[4],Is.True,"Input save must not be mutated");   // 9 IDs since the 2026-12-02 watering can
    }
    [Test]public void TrimRemovesOnlyExteriorAndPreservesGenerationSamples()
    {
        var type=T("ForestVoxelField");var size=new Vector3Int(32,24,32);
        var old=Activator.CreateInstance(type,new object[]{73151,size,.5f,null});
        var trimmed=Activator.CreateInstance(type,new object[]{73151,size,.5f,null,6f,3f,default(Rect)});
        foreach(var position in new[]{new Vector3(8,7,8),new Vector3(8,3,2)})
        {Assert.That((float)Call(trimmed,"Sample",position),Is.LessThanOrEqualTo(0));Assert.That(Call(trimmed,"SampleForGeneration",position),Is.EqualTo(Call(old,"Sample",position)));}
        Assert.That((float)Call(trimmed,"Sample",new Vector3(8,3,8)),Is.GreaterThan(0));
        Assert.That((float)Call(trimmed,"Sample",new Vector3(8,1,2)),Is.GreaterThan(0),"Deep folded routes must retain their floor even in front of the surface entrance");
    }
    [Test]public void QuestMarksAreSolidMeshesWithDepthAndNoCanvas()
    {
        foreach(bool question in new[]{false,true})
        {
            var mesh=(Mesh)T("ForestNpcQuestMarker").GetMethod("BuildMesh").Invoke(null,new object[]{question});
            try{Assert.That(mesh.vertexCount,Is.GreaterThan(30));Assert.That(mesh.bounds.size.z,Is.GreaterThan(.08f));Assert.That(mesh.triangles.Length,Is.GreaterThan(60));}
            finally{UnityEngine.Object.DestroyImmediate(mesh);}
        }
        foreach(string name in new[]{"Available","Ready"})
        {var prefab=Resources.Load<GameObject>("QuestMarkers/"+name);Assert.That(prefab,Is.Not.Null);Assert.That(prefab.GetComponent<MeshRenderer>(),Is.Not.Null);Assert.That(prefab.GetComponentInChildren<Canvas>(),Is.Null);Assert.That(prefab.GetComponentInChildren<Collider>(),Is.Null);}
    }
    [Test]public void AcceptingTheNextQuestReplacesFestivalTrackingImmediately()
    {
        var game=Add("ForestGameSession");((Behaviour)game).enabled=false;
        var progress=Add("ForestQuestProgress");Set(progress,"game",game);Set(game,"quests",progress);
        var player=Add("ForestPlayerController");Set(game,"player",player);
        var story=Add("ForestStoryQuests");Set(story,"game",game);Set(game,"story",story);
        var chapter=Activator.CreateInstance(T("ForestStoryQuests+Chapter"));Set(chapter,"title","축제의 새 부탁");
        var npc=Add("ForestNpc");Set(npc,"displayName","이장 나루");Set(chapter,"resident",npc);
        var chapters=Array.CreateInstance(chapter.GetType(),1);chapters.SetValue(chapter,0);Set(story,"chapters",chapters);Call(story,"Restore",0,true);Call(progress,"TrackFestival");
        Assert.That(progress.GetType().GetProperty("TrackingTitle").GetValue(progress),Is.EqualTo("축제의 새 부탁"));
        game.GetType().GetProperty("State").SetValue(game,Enum.Parse(T("ForestGameSession+ScreenState"),"Dialogue"));game.GetType().GetProperty("ActiveNpc").SetValue(game,npc);
        Assert.That(Call(progress,"Act","Q001"),Is.True);Assert.That(progress.GetType().GetProperty("TrackingTitle").GetValue(progress),Is.EqualTo("빈집에 켜진 불"));
        foreach(string name in new[]{"leader","ledger","equip"})Call(progress,"Record",name);
        Assert.That(Call(progress,"Act","Q001"),Is.True);Set(npc,"displayName","목수 도리");
        Assert.That(Call(progress,"Act","Q002"),Is.True);Assert.That(progress.GetType().GetProperty("TrackingTitle").GetValue(progress),Is.EqualTo("처음 번 돈"));
        var saved=Call(progress,"Capture");Call(progress,"ResetProgress");Call(progress,"Restore",saved);
        Assert.That(progress.GetType().GetProperty("TrackingTitle").GetValue(progress),Is.EqualTo("처음 번 돈"));
    }
    [Test]public void FreshlyCutMeshHasCavityShading()
    {
        var field=Activator.CreateInstance(T("ForestVoxelField"),new object[]{1,new Vector3Int(32,24,32),.5f,null});Call(field,"Carve",new Vector3(8,10,8),1f,8,float.NegativeInfinity);
        var mesh=(Mesh)T("ForestVoxelMesher").GetMethod("Build").Invoke(null,new object[]{field,new Vector3Int(2,2,2),8});
        try
        {Assert.That(mesh.colors.Length,Is.EqualTo(mesh.vertexCount));float low=1,high=0;foreach(var color in mesh.colors){low=Mathf.Min(low,color.r);high=Mathf.Max(high,color.r);}Assert.That(high-low,Is.GreaterThan(.1f),"Cavity surfaces must differ from flat soil");}
        finally{UnityEngine.Object.DestroyImmediate(mesh);}
    }
    [Test]public void ExcavationColorsDistinguishCutAndUncutSoilWithoutChangingDensity()
    {
        var field=Activator.CreateInstance(T("ForestVoxelField"),new object[]{1,new Vector3Int(32,24,32),.5f,null});
        var point=new Vector3(8,10,8);float original=(float)Call(field,"Sample",point);
        Call(field,"Carve",point,1f,8,float.NegativeInfinity);
        Assert.That((float)Call(field,"SampleOriginal",point),Is.EqualTo(original));
        var mesh=(Mesh)T("ForestVoxelMesher").GetMethod("Build").Invoke(null,new object[]{field,new Vector3Int(2,2,2),8});
        try
        {
            bool cut=false,uncut=false;float cutShade=1;
            foreach(var color in mesh.colors)
            {
                if(color.g>.8f){cut=true;cutShade=Mathf.Min(cutShade,color.r);}
                if(color.g<.1f)uncut=true;
                Assert.That(color.r,Is.InRange(.249f,1.001f));
            }
            Assert.That(cut&&uncut,Is.True,"The same surface mesh must distinguish excavated soil from untouched soil");
            Assert.That(cutShade,Is.LessThan(.8f),"The cut needs visible concavity shading");
        }
        finally{UnityEngine.Object.DestroyImmediate(mesh);}
    }
    [Test]public void ExcavationColorsAgreeAcrossChunkSeams()
    {
        var field=Activator.CreateInstance(T("ForestVoxelField"),new object[]{42,new Vector3Int(16,24,16),.5f,null});
        Call(field,"Carve",new Vector3(4,10,4),1.1f,8,float.NegativeInfinity);
        var a=(Mesh)T("ForestVoxelMesher").GetMethod("Build").Invoke(null,new object[]{field,new Vector3Int(0,2,0),8});
        var b=(Mesh)T("ForestVoxelMesher").GetMethod("Build").Invoke(null,new object[]{field,new Vector3Int(1,2,0),8});
        try
        {
            int matched=0;var av=a.vertices;var bv=b.vertices;var ac=a.colors;var bc=b.colors;
            for(int i=0;i<av.Length;i++)if(Mathf.Abs(av[i].x-4)<.00001f)
                for(int j=0;j<bv.Length;j++)if((av[i]-bv[j]).sqrMagnitude<1e-10f)
                {Assert.That(Mathf.Abs(ac[i].r-bc[j].r)+Mathf.Abs(ac[i].g-bc[j].g),Is.LessThan(.001f));matched++;break;}
            Assert.That(matched,Is.GreaterThan(0));
        }
        finally{UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);}
    }
    [Test]public void TopViewMapUsesSquareNorthUpWorldBoundsAndARealImage()
    {
        var map=Resources.Load<Texture2D>("Maps/VillageTopView");Assert.That(map,Is.Not.Null);Assert.That(map.width,Is.GreaterThanOrEqualTo(1024));Assert.That(map.height,Is.EqualTo(map.width));
        var readable=new Texture2D(2,2);try
        {
            readable.LoadImage(System.IO.File.ReadAllBytes("Assets/Game/Resources/Maps/VillageTopView.png"));var colors=new System.Collections.Generic.HashSet<Color32>();
            for(int y=16;y<readable.height;y+=32)for(int x=16;x<readable.width;x+=32)colors.Add(readable.GetPixel(x,y));
            Assert.That(colors.Count,Is.GreaterThan(12),"The map must show actual landmarks, not an empty clear color");
        }finally{UnityEngine.Object.DestroyImmediate(readable);}

        var bounds=(Rect)T("ForestVillageOverlay").GetField("MapBounds").GetValue(null);Assert.That(bounds.width,Is.EqualTo(bounds.height));
        var projected=(Vector2)T("ForestVillageOverlay").GetMethod("MapPoint").Invoke(null,new object[]{new Vector3(0,0,167),bounds,new Rect(0,0,240,240)});
        Assert.That(projected.y,Is.LessThan(120));
    }
}
