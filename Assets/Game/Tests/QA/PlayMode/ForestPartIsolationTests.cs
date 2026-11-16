using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ForestPartIsolationTests
{
    private Scene scene;private GameObject root;private Component game,ui;
    private static Type T(string name)=>Type.GetType(name+", Assembly-CSharp",true);
    private static object Call(object value,string name,params object[] args)=>value.GetType().GetMethod(name).Invoke(value,args);
    private static void Set(object value,string name,object data)=>value.GetType().GetField(name).SetValue(value,data);
    [SetUp]public void Setup()
    {
        scene=SceneManager.CreateScene("Part isolation "+Guid.NewGuid().ToString("N"));root=new GameObject("isolation harness");SceneManager.MoveGameObjectToScene(root,scene);
        game=root.AddComponent(T("ForestGameSession"));((Behaviour)game).enabled=false;
        ui=root.AddComponent(T("ForestGameUI"));((Behaviour)ui).enabled=false;
        game.GetType().GetProperty("State").SetValue(game,Enum.Parse(T("ForestGameSession+ScreenState"),"Playing"));
    }
    [UnityTearDown]public IEnumerator Cleanup(){UnityEngine.Object.DestroyImmediate(root);yield return SceneManager.UnloadSceneAsync(scene);}
    [Test]public void MapWorksWhenMarkerSystemIsDisabled()
    {
        var markers=(Behaviour)root.GetComponent(T("ForestNpcQuestMarkerSystem"));Assert.That(markers,Is.Not.Null);markers.enabled=false;
        var map=root.GetComponent(T("ForestVillageOverlay"));Call(map,"ToggleMap");Assert.That(map.GetType().GetProperty("MapOpen").GetValue(map),Is.True);
        Call(map,"ToggleMap");Assert.That(map.GetType().GetProperty("MapOpen").GetValue(map),Is.False);
    }
    [Test]public void MarkersWorkWhenMapIsRemoved()
    {
        UnityEngine.Object.DestroyImmediate(root.GetComponent(T("ForestVillageOverlay")));
        var progress=root.AddComponent(T("ForestQuestProgress"));Set(progress,"game",game);Set(game,"quests",progress);
        var person=new GameObject("test Naru");person.transform.SetParent(root.transform);var npc=person.AddComponent(T("ForestNpc"));Set(npc,"displayName","이장 나루");
        var system=root.GetComponent(T("ForestNpcQuestMarkerSystem"));Call(system,"EnsureMarkers");Call(system,"EnsureMarkers");
        var markers=person.GetComponentsInChildren(T("ForestNpcQuestMarker"),true);Assert.That(markers.Length,Is.EqualTo(1));Call(markers[0],"Refresh");
        Assert.That(person.GetComponentsInChildren<MeshRenderer>().Length,Is.GreaterThan(0));Assert.That(root.GetComponent(T("ForestVillageOverlay")),Is.Null);
    }
    [Test]public void MiningLightIsCreatedWithoutUIAndDoesNotDuplicate()
    {
        UnityEngine.Object.DestroyImmediate(ui);
        var tool=root.AddComponent(T("ForestFirstPersonTool"));((Behaviour)tool).enabled=false;
        var eye=new GameObject("test eye");eye.transform.SetParent(root.transform);var camera=eye.AddComponent<Camera>();camera.enabled=false;
        Set(tool,"viewCamera",camera);Set(game,"tool",tool);
        var ensure=T("ForestMiningLight").GetMethod("Ensure");ensure.Invoke(null,new object[]{game});ensure.Invoke(null,new object[]{game});
        Assert.That(eye.GetComponentsInChildren(T("ForestMiningLight")).Length,Is.EqualTo(1));Assert.That(root.GetComponent(T("ForestGameUI")),Is.Null);
    }
}
