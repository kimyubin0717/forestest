using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestLifeProgressTests
{
    private Scene scene;private bool discoverable;private Component game,wallet,clock,plant,quests;
    private static Type T(string n)=>Type.GetType(n+", Assembly-CSharp",true);
    private static object Get(object o,string n)=>o.GetType().GetField(n).GetValue(o);
    private static void Set(object o,string n,object v)=>o.GetType().GetField(n).SetValue(o,v);
    private static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n).Invoke(o,a);
    [SetUp]public void Setup()
    {
        scene=EditorSceneManager.NewPreviewScene();var root=new GameObject("life progress checks");SceneManager.MoveGameObjectToScene(root,scene);
        game=root.AddComponent(T("ForestGameSession"));wallet=root.AddComponent(T("ForestWallet"));clock=root.AddComponent(T("ForestWorldClock"));Set(game,"wallet",wallet);Set(game,"clock",clock);Set(clock,"game",game);
        var crop=new GameObject("crop");SceneManager.MoveGameObjectToScene(crop,scene);var work=crop.AddComponent(T("ForestWorkTree"));Set(work,"game",game);plant=crop.AddComponent(T("ForestCropPlant"));
        quests=root.AddComponent(T("ForestQuestProgress"));Set(quests,"game",game);Set(game,"quests",quests);
    }
    [TearDown]public void Cleanup(){if(discoverable&&plant!=null)UnityEngine.Object.DestroyImmediate(plant.gameObject);discoverable=false;EditorSceneManager.ClosePreviewScene(scene);}
    private void MakeDiscoverable(){SceneManager.MoveGameObjectToScene(plant.gameObject,SceneManager.GetActiveScene());discoverable=true;}
    [Test]public void LegacyGrowingPlotMigratesToThirtySecondsWithoutCalendarGrowth()
    {
        var state=Activator.CreateInstance(T("ForestFarmProgress+PlotState"));Set(state,"phase",2);Set(state,"wateredDay",1);Call(plant,"RestoreGrowth",state);
        Assert.That(Get(Call(plant,"CaptureGrowth"),"remaining"),Is.EqualTo(30f));
        Call(clock,"Restore",4,8f);Call(plant,"AdvanceGrowth");Assert.That(Get(Call(plant,"CaptureGrowth"),"remaining"),Is.EqualTo(30f));
        Call(plant,"AdvanceSeconds",29f);Assert.That(Get(Call(plant,"CaptureGrowth"),"phase"),Is.EqualTo(2));
        Call(plant,"AdvanceSeconds",1f);Assert.That(Get(Call(plant,"CaptureGrowth"),"phase"),Is.EqualTo(3));
    }
    [Test]public void ThirtySecondTimerPreservesJsonStateAndRejectsInvalidElapsedTime()
    {
        var state=Activator.CreateInstance(T("ForestFarmProgress+PlotState"));Set(state,"phase",2);Call(plant,"RestoreGrowth",state);
        Call(plant,"AdvanceSeconds",10f);state=Call(plant,"CaptureGrowth");Assert.That(Get(state,"remaining"),Is.EqualTo(20f));
        string json=JsonUtility.ToJson(state);Call(plant,"RestoreGrowth",JsonUtility.FromJson(json,state.GetType()));
        Call(plant,"AdvanceSeconds",float.NaN);Call(plant,"AdvanceSeconds",-2f);
        Assert.That(JsonUtility.ToJson(Call(plant,"CaptureGrowth")),Is.EqualTo(json));
    }
    [Test]public void LegacyDebtHistoryDoesNotInventPastPayments()
    {
        Call(wallet,"Restore",25,800,7);Call(wallet,"RestoreHistory",new object[]{null});var history=Call(wallet,"CaptureHistory");
        Assert.That(Get(history,"known"),Is.False);Assert.That(Get(history,"baseline"),Is.EqualTo(800));Assert.That(Get(history,"repaid"),Is.EqualTo(0));
    }
    [Test]public void RepaymentAndIncomeRestoreWithoutCountingTwice()
    {
        Call(wallet,"ResetBalance");Assert.That(Call(wallet,"CreditSale",600),Is.True);Call(wallet,"RecordSale",Enum.ToObject(T("ForestResource"),0),600);Assert.That(Call(wallet,"Repay",500),Is.EqualTo(500));
        var history=Call(wallet,"CaptureHistory");string json=JsonUtility.ToJson(history);Call(wallet,"RestoreHistory",JsonUtility.FromJson(json,history.GetType()));Assert.That(JsonUtility.ToJson(Call(wallet,"CaptureHistory")),Is.EqualTo(json));
        Assert.That(Get(history,"repaid"),Is.EqualTo(500));Assert.That(((int[])Get(history,"income"))[0],Is.EqualTo(600));
    }
    [Test]public void TaskEventsAndIndependentIdsSurviveReload()
    {
        Call(quests,"Record","till");Call(quests,"Record","plant");Call(quests,"Record","water");Call(quests,"Record","grown");Call(quests,"Record","harvest");
        Assert.That(Call(quests,"CanComplete","Q003"),Is.True);Assert.That(Call(quests,"CanComplete","Q004"),Is.False);
        var saved=Call(quests,"Capture");string json=JsonUtility.ToJson(saved);Call(quests,"ResetProgress");Call(quests,"Restore",JsonUtility.FromJson(json,saved.GetType()));Assert.That(Call(quests,"CanComplete","Q003"),Is.True);
        Assert.That(((Array)Get(saved,"quests")).Length,Is.EqualTo(18));
    }
    [Test]public void FarmRejectsFutureWateringAndQuestRejectsDuplicateIds()
    {
        var farm=Activator.CreateInstance(T("ForestFarmProgress+State"));var plots=Array.CreateInstance(T("ForestFarmProgress+PlotState"),1);var plot=Activator.CreateInstance(T("ForestFarmProgress+PlotState"));Set(plot,"id","plot-1");Set(plot,"wateredDay",3);plots.SetValue(plot,0);Set(farm,"plots",plots);
        Assert.That(T("ForestFarmProgress").GetMethod("Valid").Invoke(null,new[]{farm}),Is.False);
        var state=Call(quests,"Capture");var entries=(Array)Get(state,"quests");Set(entries.GetValue(1),"id",Get(entries.GetValue(0),"id"));Assert.That(T("ForestQuestProgress").GetMethod("Valid").Invoke(null,new[]{state}),Is.False);
    }
    [Test]public void WorldSlotsUseDistinctClosedPaths()
    {
        var checkpoint=game.gameObject.AddComponent(T("ForestCheckpoint"));Set(checkpoint,"game",game);
        var path=checkpoint.GetType().GetMethod("PathForWorld",BindingFlags.Instance|BindingFlags.NonPublic);
        string first=(string)path.Invoke(checkpoint,new object[]{0,false});string second=(string)path.Invoke(checkpoint,new object[]{1,false});string third=(string)path.Invoke(checkpoint,new object[]{2,false});
        Assert.That(first,Is.Not.EqualTo(second));Assert.That(second,Is.Not.EqualTo(third));Assert.That(second,Does.Contain("forest-world-1"));Assert.That(third,Does.Contain("forest-world-2"));
        Assert.That(Call(checkpoint,"SelectWorld",-1),Is.False);Assert.That(Call(checkpoint,"SelectWorld",3),Is.False);
    }
    [Test]public void TreeCalendarAndOldTimerUseSavedClockDay()
    {
        var root=new GameObject("calendar tree");SceneManager.MoveGameObjectToScene(root,scene);var work=root.AddComponent(T("ForestWorkTree"));Set(work,"game",game);var tree=root.AddComponent(T("ForestTreeWork"));
        Call(clock,"Restore",100,8f);Call(tree,"MarkCut");Assert.That(tree.GetType().GetProperty("RegrowOnDay").GetValue(tree),Is.EqualTo(103));
        var state=Activator.CreateInstance(T("ForestCheckpoint+WorkState"));Set(state,"completed",true);Set(state,"renewRemaining",35f);Call(work,"RestoreState",state);
        Assert.That(tree.GetType().GetProperty("RegrowOnDay").GetValue(tree),Is.EqualTo(101),"Legacy remaining seconds migrate relative to loaded day, never day 1");
    }

    [Test]public void NestedInactiveCropUsesParentWorkAndSurvivesSave()
    {
        MakeDiscoverable();
        var child=new GameObject("Nested seasonal crop");child.transform.SetParent(plant.transform);
        var nested=child.AddComponent(T("ForestCropPlant"));child.SetActive(false);
        Assert.That(nested.GetType().GetProperty("Work").GetValue(nested),Is.SameAs(plant.GetComponent(T("ForestWorkTree"))));
        var farm=game.gameObject.AddComponent(T("ForestFarmProgress"));Set(farm,"game",game);
        var growth=Call(nested,"CaptureGrowth");Set(growth,"phase",2);Set(growth,"growth",1);Set(growth,"wateredDay",1);Call(nested,"RestoreGrowth",growth);
        var saved=Call(farm,"Capture");Assert.That(((Array)Get(saved,"plots")).Length,Is.EqualTo(2));
        string json=JsonUtility.ToJson(saved);Call(farm,"Restore",new object[]{null});Call(farm,"Restore",JsonUtility.FromJson(json,saved.GetType()));
        Assert.That(JsonUtility.ToJson(Call(farm,"Capture")),Is.EqualTo(json),"Hidden growth must not vanish from saves");
    }
    [Test]public void LegacyPlantedPlotCanBeWateredWithoutSeeds()
    {
        MakeDiscoverable();
        var farm=game.gameObject.AddComponent(T("ForestFarmProgress"));Set(farm,"game",game);
        var legacy=Call(farm,"Capture");
        var plot=((Array)Get(legacy,"plots")).GetValue(0);
        Set(plot,"phase",1);Set(plot,"growthVersion",2);
        string json=JsonUtility.ToJson(legacy).Insert(1,"\"seeds\":[0,0,5],");
        Call(farm,"Restore",JsonUtility.FromJson(json,legacy.GetType()));
        Assert.That(JsonUtility.ToJson(Call(farm,"Capture")),Does.Not.Contain("seeds"));
        Assert.That(Get(Call(plant,"CaptureGrowth"),"phase"),Is.EqualTo(0));
        game.GetType().GetProperty("State").GetSetMethod(true).Invoke(game, new[]{Enum.Parse(T("ForestGameSession+ScreenState"),"Playing")});
        Assert.That(Call(plant,"TryProductionWater",game,false),Is.True);
        Assert.That(Call(plant,"TryProductionWater",game,false),Is.False);
        Call(plant,"AdvanceSeconds",29f);
        Assert.That(Get(Call(plant,"CaptureGrowth"),"phase"),Is.EqualTo(2));
        Call(plant,"AdvanceSeconds",1f);
        Assert.That(Get(Call(plant,"CaptureGrowth"),"phase"),Is.EqualTo(3));
    }
    [Test]public void GrowingChildCropKeepsParentColliderAvailableForInteraction()
    {
        var child=new GameObject("Seasonal visual");child.transform.SetParent(plant.transform);
        var nested=child.AddComponent(T("ForestCropPlant"));var growth=Call(nested,"CaptureGrowth");Set(growth,"phase",2);Call(nested,"RestoreGrowth",growth);
        var seasons=game.gameObject.AddComponent(T("ForestSeasons"));Set(seasons,"clock",clock);Set(clock,"seasons",seasons);
        var work=plant.GetComponent(T("ForestWorkTree"));var collider=plant.gameObject.AddComponent<BoxCollider>();Set(work,"workCollider",collider);Set(work,"visual",child);
        var rules=plant.gameObject.AddComponent(T("ForestCropWork"));Set(rules,"plant",nested);Call(rules,"RefreshSeason");
        Assert.That(child.activeSelf,Is.False);Assert.That(collider.enabled,Is.True,"Growing and empty plots need an E target");
    }
}
