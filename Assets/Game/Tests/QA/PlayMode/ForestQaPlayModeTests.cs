#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ForestQaPlayModeTests
{
    private Scene scene;
    private GameObject root;
    private Keyboard keyboard,previous;
    private InputActionAsset actions;
    private float previousCaptureDelta;
    private static Type T(string name)=>Type.GetType(name+", Assembly-CSharp",true);
    private static object Call(object obj,string method,params object[]args)=>obj.GetType().GetMethod(method,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Invoke(obj,args);
    private static void Set(object obj,string field,object value)=>obj.GetType().GetField(field,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(obj,value);
    private static object Get(object obj,string property)=>obj.GetType().GetProperty(property).GetValue(obj);
    private GameObject Obj(string name){var obj=new GameObject(name);SceneManager.MoveGameObjectToScene(obj,scene);obj.transform.SetParent(root.transform);return obj;}
    private GameObject Cube(string name,Vector3 position,Vector3 scale)
    {var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;SceneManager.MoveGameObjectToScene(obj,scene);obj.transform.SetParent(root.transform);obj.transform.position=position;obj.transform.localScale=scale;return obj;}
    [SetUp]public void Setup(){previousCaptureDelta=Time.captureDeltaTime;Time.captureDeltaTime=1f/60f;scene=SceneManager.CreateScene("ForestQA Play "+Guid.NewGuid().ToString("N"));root=new GameObject("QA Play Marker");SceneManager.MoveGameObjectToScene(root,scene);previous=Keyboard.current;}
    [TearDown]public void Cleanup(){Time.captureDeltaTime=previousCaptureDelta;if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(previous!=null)previous.MakeCurrent();if(root!=null)UnityEngine.Object.DestroyImmediate(root);if(actions!=null)UnityEngine.Object.DestroyImmediate(actions);if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);}
    private Component Player()
    {
        Cube("QA ground",new Vector3(1000,-.5f,1000),new Vector3(30,1,30));
        keyboard=InputSystem.AddDevice<Keyboard>("ForestQA Virtual Keyboard");
        actions=ScriptableObject.CreateInstance<InputActionAsset>();var map=actions.AddActionMap("Player");
        var move=map.AddAction("Move",InputActionType.Value);move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
        map.AddAction("Jump",InputActionType.Button,"<Keyboard>/space");map.AddAction("Sprint",InputActionType.Button,"<Keyboard>/leftShift");
        var obj=Obj("QA player");obj.SetActive(false);obj.layer=2;obj.transform.position=new Vector3(1000,.1f,1000);
        var controller=obj.AddComponent<CharacterController>();controller.height=1.8f;controller.radius=.28f;controller.center=Vector3.up*.9f;
        var player=obj.AddComponent(T("ForestPlayerController"));Set(player,"inputActions",actions);Set(player,"movementCamera",Obj("QA direction").transform);obj.SetActive(true);
        var runtime=(InputActionAsset)player.GetType().GetField("runtimeActions",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(player);runtime.devices=new InputDevice[]{keyboard};
        return player;
    }
    [UnityTest]public IEnumerator Player_WalkSprintAndJumpUseRealUpdateAndPhysics()
    {
        var player=Player();for(int i=0;i<6;i++)yield return null;
        var start=player.transform.position;float time=Time.time;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
        while(Time.time-time<.4f)yield return null;
        float walk=(player.transform.position.z-start.z)/(Time.time-time);Assert.That(walk,Is.InRange(3.0f,4.0f));
        start=player.transform.position;time=Time.time;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));
        while(Time.time-time<.4f)yield return null;
        float sprint=(player.transform.position.z-start.z)/(Time.time-time);Assert.That(sprint,Is.InRange(5.0f,6.0f));
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));float floor=player.transform.position.y;
        yield return null;yield return null;InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        time=Time.time;while(Time.time-time<.15f)yield return null;
        Assert.That(player.transform.position.y,Is.GreaterThan(floor+.05f));Assert.That((bool)Get(player,"IsGrounded"),Is.False);
    }
    [UnityTest]public IEnumerator Player_WallStopsActualMovementInput()
    {
        var player=Player();Cube("QA wall",new Vector3(1000,1,1001),new Vector3(5,3,.3f));Physics.SyncTransforms();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));float time=Time.time;while(Time.time-time<.5f)yield return null;
        Assert.That(player.transform.position.z,Is.LessThan(1000.7f));Assert.That(player.transform.position.y,Is.GreaterThan(-.1f));
    }
    [Test]public void Pickup_FullBagRemainderAndRepeatedCollectionAreSafe()
    {
        var game=Obj("QA session").AddComponent(T("ForestGameSession"));((Behaviour)game).enabled=false;
        var bag=Obj("QA bag").AddComponent(T("ForestResourceInventory"));Set(game,"resources",bag);
        var item=Enum.ToObject(T("ForestResource"),0);Call(bag,"Add",item,2303);
        var pickup=T("ForestResourcePickup").GetMethod("Spawn").Invoke(null,new object[]{game,item,3,new Vector3(1000,0,1000),null});
        Assert.That(Call(pickup,"TryCollect"),Is.EqualTo(1));Assert.That(pickup.GetType().GetField("amount").GetValue(pickup),Is.EqualTo(2));
        Call(bag,"Remove",item,2);Assert.That(Call(pickup,"TryCollect"),Is.EqualTo(2));Assert.That(Call(pickup,"TryCollect"),Is.EqualTo(0));
    }
    private Component[] Drops()=>UnityEngine.Object.FindObjectsByType(T("ForestResourcePickup"),FindObjectsSortMode.None).Cast<Component>().Where(c=>c.gameObject.scene==scene).ToArray();
    private Component InventoryScreen(out Component bag)
    {
        var player=Player();var game=Obj("QA session").AddComponent(T("ForestGameSession"));((Behaviour)game).enabled=false;
        Set(game,"player",player);Set(player,"game",game);Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Inventory"));
        bag=Obj("QA bag").AddComponent(T("ForestResourceInventory"));Set(game,"resources",bag);Call(bag,"Add",Enum.ToObject(T("ForestResource"),0),2);
        var ui=Obj("QA UI").AddComponent(T("ForestGameUI"));((Behaviour)ui).enabled=false;Set(ui,"game",game);
        var panel=Obj("QA inventory panel").AddComponent(T("ForestInventoryUI"));((Behaviour)panel).enabled=false;Set(panel,"ui",ui);return panel;
    }
    [Test]public void Regression_InventoryDropMustNotAppearInsideSolidWall()
    {
        var panel=InventoryScreen(out var bag);Cube("QA protected wall",new Vector3(1000,1,1001.8f),new Vector3(4,4,2));Physics.SyncTransforms();
        Assert.That(Call(panel,"DropOne",0),Is.False);Assert.That(Call(bag,"Count",Enum.ToObject(T("ForestResource"),0)),Is.EqualTo(2));
        Assert.That(Drops().Length,Is.EqualTo(0));
    }
    [Test]public void InventoryDrop_EmptyGroundCreatesExactlyOneAndRepeatedDropStopsAtZero()
    {
        var panel=InventoryScreen(out var bag);Physics.SyncTransforms();Assert.That(Call(panel,"DropOne",0),Is.True);
        Assert.That(Call(bag,"Count",Enum.ToObject(T("ForestResource"),0)),Is.EqualTo(1));
        var drop=Drops().Single();
        var floor=(Vector3)Get(drop,"FloorPosition");Assert.That(floor.z,Is.EqualTo(1001.8f).Within(.01f));Assert.That(floor.y,Is.InRange(.05f,.12f));
        Assert.That(Call(panel,"DropOne",0),Is.True);Assert.That(Call(panel,"DropOne",0),Is.False);
        Assert.That(Call(bag,"Count",Enum.ToObject(T("ForestResource"),0)),Is.EqualTo(0));
        Assert.That(Drops().Length,Is.EqualTo(2));
    }
    [Test]public void InventoryDrop_NoGroundPreservesBag()
    {
        var panel=InventoryScreen(out var bag);UnityEngine.Object.DestroyImmediate(root.GetComponentsInChildren<Transform>().First(t=>t.name=="QA ground").gameObject);Physics.SyncTransforms();
        Assert.That(Call(panel,"DropOne",0),Is.False);Assert.That(Call(bag,"Count",Enum.ToObject(T("ForestResource"),0)),Is.EqualTo(2));
    }
    [TestCase(6,"MT14_HandDrill_T3")] [TestCase(7,"MT14_BlastDrill_T4")]
    public void Regression_DrillLimiterMustActuallySeparateDrillMeshFromWall(int slot,string prefabName)
    {
        var game=Obj("QA session").AddComponent(T("ForestGameSession"));((Behaviour)game).enabled=false;
        var actor=Obj("QA tool actor");var inventory=actor.AddComponent(T("ForestPlayerInventory"));Set(game,"inventory",inventory);
        inventory.GetType().GetField("<SelectedSlot>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(inventory,slot);
        var tool=actor.AddComponent(T("ForestFirstPersonTool"));var limiter=actor.AddComponent(T("ForestToolContactLimiter"));
        Set(tool,"game",game);Set(tool,"contactLimiter",limiter);Set(limiter,"tool",tool);
        var camera=Obj("QA camera").AddComponent<Camera>();camera.enabled=false;camera.transform.position=new Vector3(1000,2,1000);Set(tool,"viewCamera",camera);
        var pivot=Obj("QA tool pivot").transform;pivot.SetParent(camera.transform,false);pivot.localPosition=new Vector3(0,-.29f,.68f);
        Set(tool,"toolPivot",pivot);Set(tool,"rightHand",Obj("QA handle").transform);
        var wrapper=Obj("QA held drill");wrapper.transform.SetParent(actor.transform);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/World/SlopedMine/Prefabs/"+prefabName+".prefab");
        var model=UnityEngine.Object.Instantiate(prefab,wrapper.transform);model.transform.localRotation=Quaternion.Euler(0,180,0)*prefab.transform.localRotation;
        Set(tool,"heldTool",wrapper);Call(tool,"MountHeldTool");
        Assert.That(Vector3.Distance(wrapper.transform.position,camera.transform.TransformPoint(new Vector3(.23f,-.3f,.52f))),Is.LessThan(.001f),"Unobstructed hold pose is preserved");
        var renderers=wrapper.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        var wall=Cube("QA wall",new Vector3(bounds.center.x,bounds.center.y,bounds.max.z-.04f),new Vector3(2,2,.12f));Physics.SyncTransforms();
        Assert.That(wall.GetComponent<Collider>().bounds.Contains(camera.transform.position),Is.False,"Fixture leaves camera outside the wall");
        for(int i=0;i<5;i++){pivot.localPosition=new Vector3(0,-.29f,.68f);pivot.localRotation=Quaternion.identity;Call(limiter,"Resolve",pivot.position,pivot.rotation);}
        // Design since 2026-11-23 (user): arms and tool keep their screen pose; a wall is reported as contact, not pushed out.
        Assert.That(wrapper.GetComponentsInChildren<MeshCollider>().Length,Is.GreaterThan(0));
        Assert.That(Vector3.Distance(wrapper.transform.position,camera.transform.TransformPoint(new Vector3(.23f,-.3f,.52f))),Is.LessThan(.001f),"Drill left its screen pose at the wall");
        Assert.That((bool)Get(limiter,"Blocked"),Is.True,"Drill touching the wall must report contact");
        Assert.That(Get(limiter,"ContactCollider"),Is.SameAs(wall.GetComponent<Collider>()));
    }
    [Test]public void Regression_AdminTeleportMustReleaseMountedVehicle()
    {
        var player=Player();var ground=root.GetComponentsInChildren<Transform>().First(t=>t.name=="QA ground");ground.name="COL_SpringTerrain_QA";
        var game=Obj("QA session").AddComponent(T("ForestGameSession"));((Behaviour)game).enabled=false;Set(game,"player",player);Set(player,"game",game);
        Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Pause"));
        var clock=Obj("QA clock").AddComponent(T("ForestWorldClock"));((Behaviour)clock).enabled=false;Set(game,"clock",clock);
        var vehicle=Obj("QA mounted bicycle").AddComponent(T("ForestVehicle"));((Behaviour)vehicle).enabled=false;Set(vehicle,"game",game);
        var seat=Obj("QA seat").transform;seat.position=new Vector3(1000,1,1000);Set(vehicle,"seat",seat);Set(player,"vehicle",vehicle);player.GetComponent<CharacterController>().enabled=false;
        var qaType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("ForestQaWindow")).First(t=>t!=null);
        var window=ScriptableObject.CreateInstance(qaType);Set(window,"game",game);
        try
        {
            Physics.SyncTransforms();Call(window,"Teleport",new Vector2(1003,1000));
            Assert.That(player.transform.position.x,Is.EqualTo(1003).Within(.01f),"Teleport handler reached destination");
            Call(vehicle,"LateUpdate");
            Assert.That(player.GetType().GetField("vehicle").GetValue(player),Is.Null,"Admin teleport leaves rider attached; FollowRider returns to seat while player CharacterController has been enabled");
        }
        finally{Set(window,"game",null);UnityEngine.Object.DestroyImmediate(window);}
    }
}
#endif
