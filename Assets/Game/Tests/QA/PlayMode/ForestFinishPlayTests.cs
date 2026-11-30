using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public class ForestFinishPlayTests
{
    private Scene scene;
    private GameObject root;
    private Component game,player,vehicle,expedition,wallet,view;
    private CursorLockMode cursor;
    private bool visible;
    private static Type T(string n)=>Type.GetType(n+", Assembly-CSharp",true);
    private static void Set(object o,string n,object v)=>o.GetType().GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,v);
    private static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n).Invoke(o,a);
    private static object Prop(object o,string n)=>o.GetType().GetProperty(n).GetValue(o);
    private GameObject Obj(string n){var go=new GameObject(n);SceneManager.MoveGameObjectToScene(go,scene);go.transform.SetParent(root.transform);return go;}
    private Component Add(string n){var c=Obj(n).AddComponent(T(n));((Behaviour)c).enabled=false;return c;}
    [SetUp]public void Setup()
    {
        cursor=Cursor.lockState;visible=Cursor.visible;
        scene=SceneManager.CreateScene("Vehicle slot check "+Guid.NewGuid().ToString("N"));root=new GameObject("Vehicle slot QA");SceneManager.MoveGameObjectToScene(root,scene);
        var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.transform.SetParent(root.transform);ground.transform.position=new Vector3(2000,-.5f,2000);ground.transform.localScale=new Vector3(30,1,30);
        game=Add("ForestGameSession");player=Add("ForestPlayerController");player.transform.position=new Vector3(2000,.06f,2000);player.gameObject.layer=2;
        view=player.gameObject.AddComponent(T("ForestFirstPersonView"));var tool=player.gameObject.AddComponent(T("ForestFirstPersonTool"));var inventory=player.gameObject.AddComponent(T("ForestPlayerInventory"));
        foreach(var b in player.GetComponents<MonoBehaviour>())b.enabled=false;
        Set(game,"player",player);Set(game,"view",view);Set(game,"tool",tool);Set(game,"inventory",inventory);Set(player,"game",game);Set(view,"game",game);Set(tool,"game",game);
        wallet=Add("ForestWallet");Set(game,"wallet",wallet);Call(wallet,"Restore",6000,10000,0);
        expedition=Add("ForestExpedition");Set(game,"expedition",expedition);Set(expedition,"game",game);
        vehicle=Add("ForestVehicle");Set(vehicle,"game",game);Set(vehicle,"vehicleId","forest-bicycle");Set(vehicle,"price",3000);Set(vehicle,"startsOwned",true);
        Set(vehicle,"initialPosition",new Vector3(2010,.06f,2000));Set(vehicle,"collisionCenter",Vector3.up*.85f);Set(vehicle,"collisionExtents",new Vector3(.4f,.7f,.7f));
        var controller=vehicle.GetComponent<CharacterController>();controller.center=Vector3.up*.8f;controller.height=1.6f;controller.radius=.3f;
        var seat=Obj("seat").transform;seat.SetParent(vehicle.transform,false);seat.localPosition=Vector3.up*.8f;Set(vehicle,"seat",seat);Call(vehicle,"ResetVehicle");
        var array=Array.CreateInstance(T("ForestVehicle"),1);array.SetValue(vehicle,0);Set(expedition,"vehicles",array);Call(expedition,"SelectVehicle","forest-bicycle");
        Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Playing"));Call(view,"CaptureCursor");Physics.SyncTransforms();
    }
    [TearDown]public void Cleanup()
    {
        if(vehicle!=null)Call(vehicle,"ReleaseRider",false);UnityEngine.Object.DestroyImmediate(root);
        if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
        Cursor.lockState=cursor;Cursor.visible=visible;
    }
    [Test]public void PurchasedVehicleChargesOnceAndSelectsSlot()
    {
        Set(vehicle,"startsOwned",false);Call(vehicle,"ResetVehicle");Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Shop"));
        var merchant=Add("ForestMerchant");((Behaviour)merchant).enabled=true;merchant.transform.position=player.transform.position;
        Set(game,"<ActiveMerchant>k__BackingField",merchant);
        Assert.That(Call(vehicle,"Buy"),Is.True);Assert.That(Prop(wallet,"Money"),Is.EqualTo(3000));
        Assert.That(Prop(expedition,"SelectedVehicle"),Is.SameAs(vehicle));Assert.That(Call(vehicle,"Buy"),Is.False);Assert.That(Prop(wallet,"Money"),Is.EqualTo(3000));
    }
    [Test]public void SummonMountAndToggleDismountUseActualPhysics()
    {
        Assert.That(Prop(game,"CanControl"),Is.True,"Game cursor must be captured for gameplay");
        Assert.That(Call(expedition,"ToggleVehicle"),Is.True);
        Assert.That(player.GetType().GetField("vehicle").GetValue(player),Is.SameAs(vehicle));
        Assert.That(Vector3.Distance(vehicle.transform.position,new Vector3(2000,.06f,2000)),Is.LessThan(4));
        Assert.That(Call(expedition,"ToggleVehicle"),Is.True);
        Assert.That(player.GetType().GetField("vehicle").GetValue(player),Is.Null);
        Assert.That(player.GetComponent<CharacterController>().enabled,Is.True);
    }
    [Test]public void BlockedSummonAndMenuDoNotTeleportOrMount()
    {
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.transform.SetParent(root.transform);block.transform.position=player.transform.position+Vector3.up;block.transform.localScale=new Vector3(15,3,15);Physics.SyncTransforms();
        var before=vehicle.transform.position;
        Assert.That(Call(vehicle,"TrySummon"),Is.False);Assert.That(vehicle.transform.position,Is.EqualTo(before));
        Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Pause"));
        Assert.That(Call(expedition,"ToggleVehicle"),Is.False);Assert.That(vehicle.transform.position,Is.EqualTo(before));
    }
    [Test]public void LoadingBlocksGameplayButAllowsSavedRiderRestore()
    {
        var loading=T("ForestGameUI").GetField("<Loading>k__BackingField",BindingFlags.Static|BindingFlags.NonPublic);
        Assert.That(loading,Is.Not.Null);
        player.transform.position=vehicle.transform.position+Vector3.left*2;
        loading.SetValue(null,true);
        try
        {
            Assert.That(Prop(game,"CanControl"),Is.False);Assert.That(Call(vehicle,"TryMount"),Is.False);
            Assert.That(Call(vehicle,"RestoreMount"),Is.True,"Loading must restore saved rider before input is enabled");
        }
        finally{loading.SetValue(null,false);}
    }
    [Test]public void InteractionEIsNotASecondDialogueAdvancePath()
    {
        var npc=Add("ForestNpc");Set(npc,"lines",new[]{"첫 문장","둘째 문장"});
        Set(game,"<ActiveNpc>k__BackingField",npc);Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Dialogue"));
        var prior=Keyboard.current;var keyboard=InputSystem.AddDevice<Keyboard>("Dialogue QA");
        try
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));InputSystem.Update();
            var tool=(Component)game.GetType().GetField("tool").GetValue(game);var interaction=tool.GetComponent(T("ForestToolInteraction"));
            Call(interaction,"Tick");Assert.That(Prop(game,"DialogueLine"),Is.EqualTo(0),"E must go through the UI reveal/advance gate only");
        }
        finally{InputSystem.RemoveDevice(keyboard);if(prior!=null)prior.MakeCurrent();}
    }
}
