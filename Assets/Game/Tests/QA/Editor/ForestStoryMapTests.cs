using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestStoryMapTests
{
    private Scene scene;private Component game,progress,naru,dori;
    private static Type T(string n)=>Type.GetType(n+", Assembly-CSharp",true);
    private static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n).Invoke(o,a);
    private static void Set(object o,string n,object value)=>o.GetType().GetField(n).SetValue(o,value);
    private string Marker(Component npc)=>(string)T("ForestVillageStory").GetMethod("Marker").Invoke(null,new object[]{game,npc});
    [SetUp]public void Setup()
    {
        scene=EditorSceneManager.NewPreviewScene();var root=new GameObject("story map tests");SceneManager.MoveGameObjectToScene(root,scene);game=root.AddComponent(T("ForestGameSession"));progress=root.AddComponent(T("ForestQuestProgress"));Set(progress,"game",game);Set(game,"quests",progress);
        var a=new GameObject("Naru");SceneManager.MoveGameObjectToScene(a,scene);naru=a.AddComponent(T("ForestNpc"));Set(naru,"displayName","이장 나루");
        var b=new GameObject("Dori");SceneManager.MoveGameObjectToScene(b,scene);dori=b.AddComponent(T("ForestNpc"));Set(dori,"displayName","목수 도리");
    }
    [TearDown]public void Cleanup()=>EditorSceneManager.ClosePreviewScene(scene);
    [Test]public void NextResidentUnlocksOnlyAfterPreviousConversationQuest()
    {
        Assert.That(Marker(naru),Is.EqualTo("!"));Assert.That(Marker(dori),Is.Empty);
        var first=Call(progress,"Get","Q001");Set(first,"accepted",true);Set(first,"completed",true);Assert.That(Marker(dori),Is.EqualTo("!"));
    }
    [Test]public void ReadyReportQuestionMarkTakesPriority()
    {
        var first=Call(progress,"Get","Q001");Set(first,"accepted",true);Set(first,"completed",true);var task=Call(progress,"Get","Q002");Set(task,"accepted",true);
        foreach(string e in new[]{"woodwork","woodcollected","woodsale"})Call(progress,"Record",e);
        Assert.That(Marker(dori),Is.EqualTo("?"));Assert.That(Marker(naru),Is.Not.EqualTo("?"));
    }
    [Test]public void AcceptedLegacyTasksRemainVisibleAfterReload()
    {
        var task=Call(progress,"Get","Q003");Set(task,"accepted",true);var saved=Call(progress,"Capture");Call(progress,"ResetProgress");Call(progress,"Restore",saved);Assert.That(Call(progress,"Hidden","Q003"),Is.False);
    }
    [Test]public void EveryTaskHasKnownOwnerAndAcyclicPrerequisites()
    {
        var ids=(string[])T("ForestQuestProgress").GetField("Ids").GetValue(null);var story=T("ForestVillageStory");
        foreach(string id in ids)
        {
            Assert.That(story.GetMethod("Owner").Invoke(null,new object[]{id}),Is.Not.Empty);string current=id;
            for(int n=0;current!="";n++){Assert.That(n,Is.LessThan(ids.Length));current=(string)story.GetMethod("Prerequisite").Invoke(null,new object[]{current});if(current!="")Assert.That(ids,Does.Contain(current));}
        }
    }
    [Test]public void MapIsNorthUpAndClampsOutsidePoints()
    {
        var map=T("ForestVillageOverlay").GetMethod("MapPoint");var bounds=new Rect(-100,-50,200,200);var area=new Rect(0,0,200,100);
        Assert.That((Vector2)map.Invoke(null,new object[]{new Vector3(0,0,150),bounds,area}),Is.EqualTo(new Vector2(100,0)));
        Assert.That((Vector2)map.Invoke(null,new object[]{new Vector3(-1000,0,-1000),bounds,area}),Is.EqualTo(new Vector2(0,100)));
    }
    [Test]public void LowTierBrushCannotCrossDepthBoundary()
    {
        var root=new GameObject("depth gate");SceneManager.MoveGameObjectToScene(root,scene);var world=root.AddComponent(T("ForestVoxelWorld"));Set(world,"depthGated",true);Set(world,"surfaceY",10f);
        Assert.That(Call(world,"RequiredTier",new Vector3(8,8,8)),Is.EqualTo(1));Assert.That(Call(world,"RequiredTier",new Vector3(8,6,8)),Is.EqualTo(2));Assert.That(Call(world,"Dig",new Vector3(8,6,8),1f,1),Is.False);
        var fieldType=T("ForestVoxelField");var field=Activator.CreateInstance(fieldType,new object[]{1,new Vector3Int(32,24,32),.5f,null});
        fieldType.GetMethod("Carve").Invoke(field,new object[]{new Vector3(8,7,8),1.1f,8,7f});Assert.That((float)Call(field,"Sample",new Vector3(8,6.5f,8)),Is.GreaterThan(0));Assert.That((float)Call(field,"Sample",new Vector3(8,7.5f,8)),Is.LessThan(0));
        Assert.That((float)Call(field,"Sample",new Vector3(12,7.5f,8)),Is.GreaterThan(0),"Unrelated ground remains after one hit");
    }
}
