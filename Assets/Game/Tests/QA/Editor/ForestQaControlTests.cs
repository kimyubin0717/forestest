using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestQaControlTests
{
    private Scene scene;private Component game,inventory,story;
    private static Type T(string name,string assembly="Assembly-CSharp")=>Type.GetType(name+", "+assembly,true);
    private static void Set(object o,string name,object value)=>o.GetType().GetField(name).SetValue(o,value);
    private static object Call(object o,string method,params object[] args)=>o.GetType().GetMethod(method).Invoke(o,args);
    private static bool Qa(string method,params object[] args)=>(bool)T("ForestQaWindow","Assembly-CSharp-Editor").GetMethod(method,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);
    [SetUp]public void Setup()
    {
        scene=EditorSceneManager.NewPreviewScene();var root=new GameObject("QA control check");SceneManager.MoveGameObjectToScene(root,scene);
        game=root.AddComponent(T("ForestGameSession"));inventory=root.AddComponent(T("ForestPlayerInventory"));Set(game,"inventory",inventory);
        var models=new GameObject[8];for(int i=0;i<8;i++){models[i]=new GameObject("model "+i);models[i].transform.SetParent(root.transform);}
        Set(inventory,"toolModels",models);game.GetType().GetProperty("State").SetValue(game,Enum.Parse(T("ForestGameSession+ScreenState"),"Pause"));
        story=root.AddComponent(T("ForestStoryQuests"));Set(game,"story",story);Set(story,"game",game);
        var chapters=Array.CreateInstance(T("ForestStoryQuests+Chapter"),3);for(int i=0;i<3;i++)chapters.SetValue(Activator.CreateInstance(T("ForestStoryQuests+Chapter")),i);Set(story,"chapters",chapters);
    }
    [TearDown]public void Cleanup()=>EditorSceneManager.ClosePreviewScene(scene);
    // Fixture has 8 models, so id 8 (watering can) has no model here and must be refused; saves hold 9 IDs since 2026-12-02.
    [Test]public void GrantChecksSlotAndPreservesNineOwnedIds()
    {
        Assert.That(Qa("GrantToolForQa",game,-1),Is.False);Assert.That(Qa("GrantToolForQa",game,8),Is.False);Assert.That(Qa("GrantToolForQa",game,9),Is.False);
        foreach(int id in new[]{0,1,6,7})Assert.That(Qa("GrantToolForQa",game,id),Is.True);
        var owned=(bool[])Call(inventory,"CaptureOwned");Assert.That(owned.Length,Is.EqualTo(9));Assert.That(owned[7],Is.True);Assert.That(owned[2],Is.False);
    }
    [Test]public void SkipMovesOnlyCurrentChapterWithoutRewardOrDelivery()
    {
        Call(story,"Restore",1,true);Assert.That(Qa("SkipQuestForQa",game),Is.True);
        Assert.That(story.GetType().GetProperty("Step").GetValue(story),Is.EqualTo(2));Assert.That(story.GetType().GetProperty("Accepted").GetValue(story),Is.False);
        Assert.That(Qa("SkipQuestForQa",game),Is.True);Assert.That(Qa("SkipQuestForQa",game),Is.False);
    }
    [Test]public void TitleScreenCannotGrantOrSkip()
    {
        game.GetType().GetProperty("State").SetValue(game,Enum.Parse(T("ForestGameSession+ScreenState"),"Title"));
        Assert.That(Qa("GrantToolForQa",game,1),Is.False);Assert.That(Qa("SkipQuestForQa",game),Is.False);
    }
}
