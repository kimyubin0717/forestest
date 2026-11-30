using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public class ForestOpeningTests
{
    private Scene scene;private GameObject root;private Component game,opening,narrative,player,elder;
    private Camera camera;private Renderer body,hands;
    private static Type T(string name)=>Type.GetType(name+", Assembly-CSharp",true);
    private static void Set(object o,string name,object value)=>o.GetType().GetField(name).SetValue(o,value);
    private static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name).Invoke(o,args);
    private static object Prop(object o,string name)=>o.GetType().GetProperty(name).GetValue(o);
    private GameObject Obj(string name){var o=new GameObject(name);o.transform.SetParent(root.transform);return o;}
    [SetUp]public void Setup()
    {
        scene=EditorSceneManager.NewPreviewScene();root=new GameObject("Opening regression");SceneManager.MoveGameObjectToScene(root,scene);
        game=root.AddComponent(T("ForestGameSession"));((Behaviour)game).enabled=false;
        player=Obj("Player").AddComponent(T("ForestPlayerController"));Set(game,"player",player);
        var view=player.gameObject.AddComponent(T("ForestFirstPersonView"));Set(game,"view",view);
        var tool=player.gameObject.AddComponent(T("ForestFirstPersonTool"));Set(game,"tool",tool);
        camera=Obj("Camera").AddComponent<Camera>();camera.transform.SetParent(player.transform);camera.transform.localPosition=new Vector3(0,1.6f,0);Set(tool,"viewCamera",camera);
        body=GameObject.CreatePrimitive(PrimitiveType.Sphere).GetComponent<Renderer>();body.transform.SetParent(player.transform);body.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
        Set(view,"worldBody",new[]{body});hands=GameObject.CreatePrimitive(PrimitiveType.Sphere).GetComponent<Renderer>();hands.transform.SetParent(camera.transform);
        elder=Obj("Elder").AddComponent(T("ForestNpc"));elder.transform.position=new Vector3(10,0,10);
        opening=root.AddComponent(T("ForestOpeningConversation"));Set(game,"opening",opening);Set(opening,"game",game);Set(opening,"elder",elder);
        var elderMark=Obj("Elder mark").transform;elderMark.position=new Vector3(0,0,2);Set(opening,"elderMark",elderMark);
        var cameraMark=Obj("Camera mark").transform;cameraMark.position=new Vector3(3,2,1);Set(opening,"cameraMark",cameraMark);
        var target=Obj("Look target").transform;target.position=new Vector3(0,1.6f,1);Set(opening,"lookTarget",target);
        narrative=root.AddComponent(T("ForestNarrative"));Set(game,"narrative",narrative);Set(narrative,"game",game);
    }
    [TearDown]public void Cleanup()=>EditorSceneManager.ClosePreviewScene(scene);
    private void Begin(){Call(narrative,"Show","opening",new[]{"나루: 안녕하세요","플레이어: 안녕하세요"},null,false);Call(opening,"Begin");}
    [Test]public void OpeningShowsFacesAndRestoresFirstPersonPresentation()
    {
        var elderPosition=elder.transform.position;var cameraPosition=camera.transform.localPosition;var cameraRotation=camera.transform.localRotation;float fov=camera.fieldOfView;
        Begin();Assert.That(Prop(opening,"Active"),Is.True);Assert.That(body.shadowCastingMode,Is.EqualTo(ShadowCastingMode.On));Assert.That(hands.enabled,Is.False);
        Assert.That(Vector3.Dot(player.transform.forward,elder.transform.forward),Is.LessThan(-.99f));
        Call(narrative,"Finish");Assert.That(Prop(game,"State").ToString(),Is.EqualTo("Playing"));Assert.That(Prop(opening,"Active"),Is.False);
        Assert.That(elder.transform.position,Is.EqualTo(elderPosition));Assert.That(camera.transform.localPosition,Is.EqualTo(cameraPosition));Assert.That(Quaternion.Angle(camera.transform.localRotation,cameraRotation),Is.LessThan(.001f));Assert.That(camera.fieldOfView,Is.EqualTo(fov));
        Assert.That(body.shadowCastingMode,Is.EqualTo(ShadowCastingMode.ShadowsOnly));Assert.That(hands.enabled,Is.True);
    }
    [Test]public void ReturningToTitleRestoresStagedResidentAndCamera()
    {
        var elderPosition=elder.transform.position;var cameraPosition=camera.transform.localPosition;Begin();Call(game,"ReturnToTitle");
        Assert.That(Prop(opening,"Active"),Is.False);Assert.That(elder.transform.position,Is.EqualTo(elderPosition));Assert.That(camera.transform.localPosition,Is.EqualTo(cameraPosition));
    }
    [Test]public void OpeningPagesRetainPreviousNextAndFinishBehavior()
    {
        Begin();Call(narrative,"Next");Assert.That(Prop(narrative,"Page"),Is.EqualTo(1));Call(narrative,"Previous");Assert.That(Prop(narrative,"Page"),Is.EqualTo(0));
        Call(narrative,"Next");Call(narrative,"Next");Assert.That(Prop(narrative,"Active"),Is.False);Assert.That(Prop(opening,"Active"),Is.False);
    }
}
