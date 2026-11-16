using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestLifeProgressTests
{
    private Scene scene;private Component game,wallet,clock,plant,quests;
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
    [TearDown]public void Cleanup()=>EditorSceneManager.ClosePreviewScene(scene);
    [Test]public void AWateringAdvancesOnlyOneGrowthDayEvenAfterSeveralDays()
    {
        var state=Activator.CreateInstance(T("ForestFarmProgress+PlotState"));Set(state,"phase",2);Set(state,"wateredDay",1);Set(state,"lastDay",1);Call(plant,"RestoreGrowth",state);
        Call(clock,"Restore",3,8f);Call(plant,"AdvanceGrowth");var actual=Call(plant,"CaptureGrowth");Assert.That(Get(actual,"growth"),Is.EqualTo(1));
        Call(plant,"AdvanceGrowth");Assert.That(Get(Call(plant,"CaptureGrowth"),"growth"),Is.EqualTo(1));
        Call(clock,"Restore",4,8f);Call(plant,"AdvanceGrowth");Assert.That(Get(Call(plant,"CaptureGrowth"),"growth"),Is.EqualTo(1),"No water means no additional growth");
    }
    [Test]public void ThreeWateredDaysProduceMatureCropAndPreserveJsonState()
    {
        var state=Activator.CreateInstance(T("ForestFarmProgress+PlotState"));Set(state,"phase",2);
        for(int day=1;day<=3;day++){Set(state,"lastDay",day);Set(state,"wateredDay",day);Call(plant,"RestoreGrowth",state);Call(clock,"Restore",day+1,8f);state=Call(plant,"CaptureGrowth");}
        Assert.That(Get(state,"phase"),Is.EqualTo(3));Assert.That(Get(state,"growth"),Is.EqualTo(3));
        string json=JsonUtility.ToJson(state);Call(plant,"RestoreGrowth",JsonUtility.FromJson(json,state.GetType()));Assert.That(JsonUtility.ToJson(Call(plant,"CaptureGrowth")),Is.EqualTo(json));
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
}
