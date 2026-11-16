#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestQaVehicleTimeTests
{
    private Scene scene;
    private GameObject root;
    private Component vehicle;
    private static Type T(string name)=>Type.GetType(name+", Assembly-CSharp",true);
    private static void Set(object obj,string field,object value)=>obj.GetType().GetField(field,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(obj,value);
    private GameObject Obj(string name){var obj=new GameObject(name);SceneManager.MoveGameObjectToScene(obj,scene);obj.transform.SetParent(root.transform);return obj;}
    private GameObject Cube(Vector3 position,Vector3 scale){var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(obj,scene);obj.transform.SetParent(root.transform);obj.transform.position=position;obj.transform.localScale=scale;return obj;}
    private void Advance(Vector2 input,float dt)=>vehicle.GetType().GetMethod("AdvanceDrive",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(vehicle,new object[]{input,dt});
    [SetUp]public void Setup()
    {
        scene=SceneManager.CreateScene("ForestQA Vehicle "+Guid.NewGuid().ToString("N"));root=new GameObject("QA vehicle marker");SceneManager.MoveGameObjectToScene(root,scene);
        Cube(new Vector3(2000,-.5f,2000),new Vector3(100,1,100));
        var game=Obj("QA session").AddComponent(T("ForestGameSession"));((Behaviour)game).enabled=false;
        var player=Obj("QA rider").AddComponent(T("ForestPlayerController"));player.gameObject.layer=2;((Behaviour)player).enabled=false;player.GetComponent<CharacterController>().enabled=false;
        Set(game,"player",player);Set(player,"game",game);
        vehicle=Obj("QA vehicle").AddComponent(T("ForestVehicle"));((Behaviour)vehicle).enabled=false;Set(vehicle,"game",game);Set(player,"vehicle",vehicle);
        vehicle.transform.position=new Vector3(2000,.15f,2000);
        var controller=vehicle.GetComponent<CharacterController>();controller.height=1.6f;controller.radius=.3f;controller.center=Vector3.up*.8f;
        Set(vehicle,"collisionCenter",Vector3.up*.85f);Set(vehicle,"collisionExtents",new Vector3(.3f,.7f,.65f));
        Physics.SyncTransforms();
    }
    [TearDown]public void Cleanup(){UnityEngine.Object.DestroyImmediate(root);if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);}
    [TestCase(0,1)] [TestCase(0,5)] [TestCase(0,10)] [TestCase(0,30)] [TestCase(0,60)]
    [TestCase(1,1)] [TestCase(1,5)] [TestCase(1,10)] [TestCase(1,30)] [TestCase(1,60)]
    public void Vehicle_OneSecondDistancePreservesSpeedAtFrameRate(int kind,int fps)
    {
        Set(vehicle,"kind",Enum.ToObject(T("ForestVehicle+VehicleKind"),kind));
        var start=vehicle.transform.position;for(int i=0;i<fps;i++)Advance(Vector2.up,1f/fps);
        float expected=kind==0?5.5f*1.7f:3.5f*.7f;
        Assert.That(vehicle.transform.position.z-start.z,Is.EqualTo(expected).Within(.08f),"Actual vehicle physics path with injected frame delta; no native cursor capture");
    }
    [Test]public void Vehicle_LowFrameDeltaCannotTunnelThroughThinWall()
    {
        Cube(new Vector3(2000,1.5f,2002),new Vector3(6,3,.1f));Physics.SyncTransforms();
        for(int i=0;i<10;i++)Advance(Vector2.up,.2f);
        Assert.That(vehicle.transform.position.z,Is.InRange(2000.1f,2001.5f));
    }
    [Test]public void Vehicle_InvalidTimeAndNonFiniteInputDoNotMove()
    {
        var start=vehicle.transform.position;
        foreach(float dt in new[]{float.NaN,float.PositiveInfinity,-1f,0f,1e20f})Advance(Vector2.up,dt);
        Advance(new Vector2(float.NaN,1),.2f);Advance(new Vector2(0,float.PositiveInfinity),.2f);
        Assert.That(vehicle.transform.position,Is.EqualTo(start));
    }
}
#endif
