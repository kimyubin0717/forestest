using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestControlsHelpTests
{
    private Scene scene;private GameObject root;private Component game,quests;
    private static Type T(string n)=>Type.GetType(n+", Assembly-CSharp",true);
    private static void Set(object o,string f,object v)=>o.GetType().GetField(f,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,v);
    private static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n).Invoke(o,a);
    private static object Prop(object o,string n)=>o.GetType().GetProperty(n).GetValue(o);
    [SetUp]public void Setup(){scene=EditorSceneManager.NewPreviewScene();root=new GameObject("Controls guide QA");SceneManager.MoveGameObjectToScene(root,scene);game=root.AddComponent(T("ForestGameSession"));quests=root.AddComponent(T("ForestQuestProgress"));Set(quests,"game",game);Set(game,"quests",quests);}
    [TearDown]public void Cleanup()=>EditorSceneManager.ClosePreviewScene(scene);
    [Test]public void PauseGuideReturnsToPauseAndAcknowledgementSurvivesSave()
    {
        Call(quests,"Record","controlsPrompt");Assert.That(Prop(quests,"NeedsControlsHelp"),Is.True);
        Call(game,"Pause");Call(game,"ShowHelp");Assert.That(Prop(game,"State").ToString(),Is.EqualTo("Help"));Assert.That(Prop(quests,"NeedsControlsHelp"),Is.False);
        Call(game,"CloseHelp");Assert.That(Prop(game,"State").ToString(),Is.EqualTo("Pause"));
        var saved=Call(quests,"Capture");Call(quests,"ResetProgress");Call(quests,"Restore",JsonUtility.FromJson(JsonUtility.ToJson(saved),saved.GetType()));Assert.That(Prop(quests,"NeedsControlsHelp"),Is.False);Assert.That(Call(quests,"Has","controlsViewed"),Is.True);
    }
    [Test]public void TitleGuideReturnsToTitleAndDoesNotAcknowledgeWorldTutorial()
    {
        Call(game,"ShowHelp");Call(game,"CloseHelp");Assert.That(Prop(game,"State").ToString(),Is.EqualTo("Title"));Assert.That(Call(quests,"Has","controlsViewed"),Is.False);
    }
    [Test]public void OpeningFinishPromptsButOrdinaryNarrativeDoesNot()
    {
        var opening=root.AddComponent(T("ForestOpeningConversation"));Set(opening,"game",game);Set(game,"opening",opening);
        var narrative=root.AddComponent(T("ForestNarrative"));Set(narrative,"game",game);Set(game,"narrative",narrative);
        Call(narrative,"Show","ordinary",new[]{"일반 이야기"},null,false);Call(narrative,"Finish");Assert.That(Prop(quests,"NeedsControlsHelp"),Is.False);
        Call(narrative,"Show","opening",new[]{"첫 대화"},null,false);Set(opening,"<Active>k__BackingField",true);Call(narrative,"Finish");Assert.That(Prop(quests,"NeedsControlsHelp"),Is.True);
        Call(game,"Pause");Call(game,"ShowHelp");Call(game,"CloseHelp");Call(game,"Resume");Assert.That(Prop(quests,"NeedsControlsHelp"),Is.False);
    }
}
