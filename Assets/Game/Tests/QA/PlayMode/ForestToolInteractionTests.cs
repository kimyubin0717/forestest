#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ForestToolInteractionTests
{
    private const string Gameplay="Assets/Scenes/Gameplay/ForestPlayground.unity";
    private Scene scene,source;
    private bool opened;
    private GameObject root;
    private Component game,player,tool,view,inventory,limiter,authoredGame;
    private Mouse mouse,previousMouse;
    private Keyboard keyboard,previousKeyboard;
    private static Type T(string n)=>Type.GetType(n+", Assembly-CSharp",true);
    private static object Get(object o,string n)=>o.GetType().GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    private static void Set(object o,string n,object v)=>o.GetType().GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,v);
    private static object Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Invoke(o,args);
    private static object Prop(object o,string n)=>o.GetType().GetProperty(n).GetValue(o);
    private GameObject Obj(string n){var go=new GameObject(n);SceneManager.MoveGameObjectToScene(go,scene);go.transform.SetParent(root.transform);return go;}
    [UnitySetUp] public IEnumerator Setup()
    {
        source=SceneManager.GetSceneByPath(Gameplay);opened=!source.isLoaded;
        if(opened){yield return SceneManager.LoadSceneAsync(Gameplay,LoadSceneMode.Additive);source=SceneManager.GetSceneByPath(Gameplay);}
        var authored=source.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren(T("ForestGameSession"),true)).Cast<Component>().Single();
        authoredGame=authored;
        scene=SceneManager.CreateScene("ToolInputCheck-"+Guid.NewGuid().ToString("N"));root=new GameObject("Tool input check marker");SceneManager.MoveGameObjectToScene(root,scene);
        game=Obj("isolated session").AddComponent(T("ForestGameSession"));((Behaviour)game).enabled=false;
        var actor=UnityEngine.Object.Instantiate(((Component)Get(authored,"player")).gameObject,root.transform);
        foreach(var behaviour in actor.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
        foreach(var listener in actor.GetComponentsInChildren<AudioListener>(true))listener.enabled=false;
        foreach(var camera in actor.GetComponentsInChildren<Camera>(true))camera.enabled=false;
        player=actor.GetComponent(T("ForestPlayerController"));tool=actor.GetComponent(T("ForestFirstPersonTool"));view=actor.GetComponent(T("ForestFirstPersonView"));inventory=actor.GetComponent(T("ForestPlayerInventory"));limiter=actor.GetComponent(T("ForestToolContactLimiter"));
        actor.GetComponent<CharacterController>().enabled=false;
        foreach(var c in new[]{player,tool,view})Set(c,"game",game);
        Set(game,"player",player);Set(game,"tool",tool);Set(game,"view",view);Set(game,"inventory",inventory);
        Set(game,"wallet",Obj("wallet").AddComponent(T("ForestWallet")));Set(game,"resources",Obj("bag").AddComponent(T("ForestResourceInventory")));
        Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Playing"));
        foreach(int slot in new[]{0,1,2,3,5,6,7}){Assert.That(Call(inventory,"HasModel",slot),Is.True,"Authored tool model missing: "+slot);Call(inventory,"GrantTool",slot);}
        previousMouse=Mouse.current;previousKeyboard=Keyboard.current;mouse=InputSystem.AddDevice<Mouse>("Tool QA mouse");keyboard=InputSystem.AddDevice<Keyboard>("Tool QA keyboard");
        Pose(new Vector3(2000,0,2000),0);
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        if(view!=null)Call(view,"ReleaseCursor");
        if(mouse!=null)InputSystem.RemoveDevice(mouse);if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
        if(previousMouse!=null)previousMouse.MakeCurrent();if(previousKeyboard!=null)previousKeyboard.MakeCurrent();
        if(root!=null)UnityEngine.Object.DestroyImmediate(root);
        if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
        if(opened&&source.IsValid()&&source.isLoaded)yield return SceneManager.UnloadSceneAsync(source);
    }
    private void Pose(Vector3 feet,float pitch)
    {
        player.transform.SetPositionAndRotation(feet,Quaternion.identity);Set(view,"pitch",pitch);Call(view,"ApplyLookDelta",Vector2.zero);
        Call(limiter,"ResetContact");Call(tool,"UpdatePresentation");Physics.SyncTransforms();
    }
    private void Input(Vector2 delta,bool pressed=false)
    {
        Call(view,"CaptureCursor");
        try
        {
            var state=new MouseState{delta=delta};if(pressed)state=state.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(mouse,state);InputSystem.Update();
            Call(view,"Update");Call(Get(tool,"interaction"),"Tick");Call(tool,"UpdatePresentation");
            var drill=player.GetComponent(T("ForestPoweredDrill"));if(drill!=null)Call(drill,"Update");
        }
        finally{Call(view,"ReleaseCursor");}
    }
    private GameObject Target(int slot,string rules)
    {
        Call(inventory,"SelectSlot",slot);Pose(new Vector3(2000,0,2000),0);
        var held=(GameObject)Get(tool,"heldTool");var renderers=held.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        var target=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(target,scene);target.transform.SetParent(root.transform);
        target.transform.position=new Vector3(2000,bounds.center.y,bounds.max.z+.01f);target.transform.localScale=new Vector3(4,4,.15f);
        var work=target.AddComponent(T("ForestWorkTree"));Set(work,"game",game);Set(work,"workCollider",target.GetComponent<Collider>());Set(work,"visual",target);
        Set(work,"behaviour",target.AddComponent(T(rules)));Set(work,"requiredHits",2*(int)Prop(game,"Efficiency"));
        var yield=target.AddComponent(T("ForestResourceYield"));Set(yield,"amount",3);Set(yield,"directToInventory",true);
        Physics.SyncTransforms();return target;
    }
    [UnityTest] public IEnumerator ManualToolsDispatchMouseStrokesToCorrectWorkAndRewardOnce()
    {
        int[] slots={0,1,1,2,2,3,5};string[] rules={"ForestTreeWork","ForestOreWork","ForestDiggingWork","ForestFarmWork","ForestCropWork","ForestCarpentryWork","ForestTreeWork"};
        for(int i=0;i<slots.Length;i++)
        {
            int slot=slots[i];var target=Target(slot,rules[i]);var work=target.GetComponent(T("ForestWorkTree"));int jobs=(int)Prop(game,"CompletedJobs");
            Call(inventory,"SelectSlot",slot==0||slot==5?1:0);Input(new Vector2(0,-60));Assert.That(Prop(work,"Progress"),Is.EqualTo(0),"Wrong tool affected "+rules[i]);
            Call(inventory,"SelectSlot",slot);Pose(new Vector3(2000,0,2000),0);
            if(slot>=1&&slot<=3){Input(new Vector2(0,60));Assert.That(Prop(work,"Progress"),Is.EqualTo(0),"Raising overhead tool must not work");}
            Input(new Vector2(0,-60));int progress=(int)Prop(work,"Progress");Assert.That(progress,Is.EqualTo((int)Prop(game,"Efficiency")),"Mouse/contact path failed: slot "+slot+" "+rules[i]);
            Input(new Vector2(0,-60));Assert.That(Prop(work,"Progress"),Is.EqualTo(progress),"Same stroke rewarded twice");
            Input(new Vector2(0,60));Input(new Vector2(0,-60));Assert.That(Prop(work,"Completed"),Is.True,rules[i]+" did not complete");
            Assert.That(Prop(game,"CompletedJobs"),Is.EqualTo(jobs+1));int amount=(int)Call(Get(game,"resources"),"Count",Enum.ToObject(T("ForestResource"),0));
            Input(new Vector2(0,60));Input(new Vector2(0,-60));Assert.That(Call(Get(game,"resources"),"Count",Enum.ToObject(T("ForestResource"),0)),Is.EqualTo(amount));Assert.That(amount,Is.EqualTo((i+1)*3),"Completion did not deliver resource exactly once");
            UnityEngine.Object.DestroyImmediate(target);yield return null;
        }
    }
    [UnityTest] public IEnumerator MiningToolsReachGroundThroughMouseInput()
    {
        foreach(int slot in new[]{1,6,7})
        {
            var go=Obj("voxel ground "+slot);go.transform.position=new Vector3(2200+slot*40,0,2000);var world=go.AddComponent(T("ForestVoxelWorld"));Set(world,"game",game);Call(world,"Initialize");
            var origin=go.transform.position+new Vector3(8,20,8);RaycastHit hit;Assert.That(Physics.Raycast(origin,Vector3.down,out hit,30),Is.True);
            Call(inventory,"SelectSlot",slot);Pose(hit.point+Vector3.up*.03f,25);int before=((System.Collections.IDictionary)Get(Prop(world,"Field"),"Changes")).Count;
            for(int i=0;i<12;i++){Input(new Vector2(0,-60),slot>=6);if(((System.Collections.IDictionary)Get(Prop(world,"Field"),"Changes")).Count>before)break;yield return null;}
            if(slot>=6){yield return new WaitForSeconds(.5f);Input(Vector2.zero,true);}
            var camera=((Camera)Get(tool,"viewCamera")).transform;RaycastHit aimed;string detail="";
            if(Physics.Raycast(camera.position,camera.forward,out aimed,2.6f))
                foreach(var tip in ((GameObject)Get(tool,"heldTool")).GetComponentsInChildren<Transform>())if(tip.name.EndsWith("ContactTip"))detail=" aimed="+aimed.collider.name+" tipDistance="+Vector3.Distance(tip.position,aimed.point)+" contactDistance="+Vector3.Distance(tip.position,(Vector3)Prop(limiter,"ContactPoint"))+" tip="+tip.position+" contactPoint="+Prop(limiter,"ContactPoint");
            int after=((System.Collections.IDictionary)Get(Prop(world,"Field"),"Changes")).Count;
            Assert.That(after,Is.GreaterThan(before),"Standing tool cannot reach actual ground through input: slot "+slot+" pitch="+Get(view,"pitch")+" contact="+Prop(limiter,"ContactCollider")+detail);
            Input(Vector2.zero,false);Assert.That(((System.Collections.IDictionary)Get(Prop(world,"Field"),"Changes")).Count,Is.EqualTo(after),"Released/still tool adds work");
            go.SetActive(false);UnityEngine.Object.Destroy(go);yield return new WaitForSeconds(.5f);
        }
    }
    [UnityTest] public IEnumerator SolidWallBlocksManualToolFromWorkingTargetBehindIt()
    {
        var target=Target(1,"ForestOreWork");var work=target.GetComponent(T("ForestWorkTree"));
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(wall,scene);wall.transform.SetParent(root.transform);wall.transform.position=target.transform.position-Vector3.forward*.25f;wall.transform.localScale=new Vector3(4,4,.15f);target.transform.position+=Vector3.forward*.35f;
        Pose(new Vector3(2000,0,2000),0);Input(new Vector2(0,60));Input(new Vector2(0,-60));
        Assert.That(Prop(work,"Progress"),Is.EqualTo(0));yield return null;
    }
    [UnityTest] public IEnumerator PoweredDrillsRequireUnblockedTipTierButtonAndCooldown()
    {
        foreach(int slot in new[]{6,7})
        {
            Call(inventory,"SelectSlot",slot);Pose(new Vector3(2000,0,2000),0);
            var tip=((GameObject)Get(tool,"heldTool")).GetComponentsInChildren<Transform>().Single(t=>t.name.EndsWith("ContactTip"));
            var target=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(target,scene);target.transform.SetParent(root.transform);target.transform.position=tip.position+Vector3.forward*.15f;target.transform.localScale=new Vector3(4,4,.15f);
            var cell=target.AddComponent(T("ForestDigCell"));Set(cell,"game",game);Set(cell,"face",target);Set(cell,"requiredTier",5);Set(cell,"requiredHits",6);
            Physics.SyncTransforms();Input(Vector2.zero,true);Assert.That(Prop(cell,"Hits"),Is.EqualTo(0),"Low drill tier worked T5");
            Set(cell,"requiredTier",slot==6?3:4);yield return new WaitForSeconds(.5f);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(wall,scene);wall.transform.SetParent(root.transform);wall.transform.position=target.transform.position-Vector3.forward*.3f;wall.transform.localScale=new Vector3(4,4,.15f);Physics.SyncTransforms();Input(Vector2.zero,true);
            Assert.That(Prop(cell,"Hits"),Is.EqualTo(0),"Drill worked through a solid wall");UnityEngine.Object.DestroyImmediate(wall);
            Pose(new Vector3(2000,0,2000),0);yield return new WaitForSeconds(.5f);Input(Vector2.zero,false);Assert.That(Prop(cell,"Hits"),Is.EqualTo(0));
            int strength=slot==6?1:3,jobs=(int)Prop(game,"CompletedJobs");Input(Vector2.zero,true);Assert.That(Prop(cell,"Hits"),Is.EqualTo(strength),"Physical bit did not work: slot "+slot);
            Input(Vector2.zero,true);Assert.That(Prop(cell,"Hits"),Is.EqualTo(strength),"Cooldown allowed duplicate work");
            Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Pause"));yield return new WaitForSeconds(.5f);Input(Vector2.zero,true);Assert.That(Prop(cell,"Hits"),Is.EqualTo(strength));Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Playing"));
            for(int i=0;i<6&&!(bool)Prop(cell,"Completed");i++){yield return new WaitForSeconds(.5f);Input(Vector2.zero,true);}
            Assert.That(Prop(cell,"Completed"),Is.True);Assert.That(Prop(game,"CompletedJobs"),Is.EqualTo(jobs+1));Input(Vector2.zero,true);Assert.That(Prop(game,"CompletedJobs"),Is.EqualTo(jobs+1));UnityEngine.Object.DestroyImmediate(target);
        }
    }
    [UnityTest] public IEnumerator GroundFarmRequiresPickaxePreparationThenHoe()
    {
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(floor,scene);floor.transform.SetParent(root.transform);floor.transform.position=new Vector3(2000,-.5f,2000);floor.transform.localScale=new Vector3(20,1,20);
        var target=Obj("ground farm");target.transform.position=new Vector3(2000,0,2000.8f);var box=target.AddComponent<BoxCollider>();box.center=Vector3.up*.3f;box.size=new Vector3(2,.6f,2);
        var work=target.AddComponent(T("ForestWorkTree"));Set(work,"game",game);Set(work,"workCollider",box);Set(work,"visual",Obj("soil visual"));Set(work,"behaviour",target.AddComponent(T("ForestFarmWork")));Set(work,"needsShovelPreparation",true);Set(work,"requiredHits",2);
        Call(inventory,"SelectSlot",2);Pose(new Vector3(2000,.63f,2000),45);Input(new Vector2(0,60));Input(new Vector2(0,-60));Assert.That(Prop(work,"Progress"),Is.EqualTo(0));
        Call(inventory,"SelectSlot",1);Pose(new Vector3(2000,.63f,2000),45);
        for(int i=0;i<4&&!(bool)Prop(work,"Prepared");i++){Input(new Vector2(0,60));Input(new Vector2(0,-60));yield return null;}
        Assert.That(Prop(work,"Prepared"),Is.True,"Physical pickaxe failed to prepare soil");Assert.That(Prop(work,"Completed"),Is.False);
        Call(inventory,"SelectSlot",2);Pose(new Vector3(2000,.19f,2000),45);
        for(int i=0;i<4&&!(bool)Prop(work,"Completed");i++){Input(new Vector2(0,60));Input(new Vector2(0,-60));yield return null;}
        Assert.That(Prop(work,"Completed"),Is.True,"Physical hoe failed to cultivate prepared ground");
    }
    private void E()
    {
        Call(view,"CaptureCursor");try{InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));InputSystem.Update();Call(Get(tool,"interaction"),"Tick");InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();}finally{Call(view,"ReleaseCursor");}
    }
    [UnityTest] public IEnumerator ExcavatorMountsWithEAndRightMouseBucketDigsOncePerCooldown()
    {
        var go=Obj("bucket world");go.transform.position=new Vector3(2600,0,2000);var world=go.AddComponent(T("ForestVoxelWorld"));Set(world,"game",game);Call(world,"Initialize");
        RaycastHit ground;Assert.That(Physics.Raycast(go.transform.position+new Vector3(8,20,8),Vector3.down,out ground,30),Is.True);
        var original=((Array)Get(Get(authoredGame,"expedition"),"vehicles")).Cast<Component>().Single(v=>(int)Get(v,"kind")==1);
        var vehicleObject=UnityEngine.Object.Instantiate(original.gameObject,root.transform);foreach(var b in vehicleObject.GetComponentsInChildren<MonoBehaviour>(true))b.enabled=false;
        var vehicle=vehicleObject.GetComponent(T("ForestVehicle"));Set(vehicle,"game",game);vehicleObject.transform.rotation=Quaternion.identity;
        var bucket=(Transform)Get(vehicle,"bucket");var offset=bucket.position-vehicleObject.transform.position;
        var saved=Activator.CreateInstance(T("ForestVehicle+State"));Set(saved,"id",Get(vehicle,"vehicleId"));Set(saved,"owned",true);Set(saved,"position",ground.point-offset+Vector3.up*.2f);Set(saved,"rotation",Quaternion.identity);Call(vehicle,"Restore",saved);
        Pose(vehicleObject.transform.position+Vector3.left*2.5f,0);var camera=((Camera)Get(tool,"viewCamera")).transform;camera.LookAt(vehicleObject.transform.position+Vector3.up);Physics.SyncTransforms();
        E();Assert.That(Get(player,"vehicle"),Is.SameAs(vehicle),"E did not mount actual excavator");Assert.That(Call(game,"SelectSlot",0),Is.False,"Mounted rider equipped hand tool");
        int before=((System.Collections.IDictionary)Get(Prop(world,"Field"),"Changes")).Count;Input(Vector2.zero);InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));InputSystem.Update();Call(view,"CaptureCursor");try{Call(vehicle,"Update");}finally{Call(view,"ReleaseCursor");}
        int after=((System.Collections.IDictionary)Get(Prop(world,"Field"),"Changes")).Count;Assert.That(after,Is.GreaterThan(before),"Mouse bucket contact did not dig actual voxel terrain");
        Call(view,"CaptureCursor");try{Call(vehicle,"Update");}finally{Call(view,"ReleaseCursor");}Assert.That(((System.Collections.IDictionary)Get(Prop(world,"Field"),"Changes")).Count,Is.EqualTo(after),"Bucket cooldown failed");
        E();Assert.That(Get(player,"vehicle"),Is.Null,"E did not dismount on clear ground");Assert.That(player.GetComponent<CharacterController>().enabled,Is.True);
        yield return null;
    }
    [UnityTest] public IEnumerator HomeCannotBypassBlockedReturnOrWarpDuringMenus()
    {
        var go=Obj("Home return world");go.transform.position=new Vector3(2800,0,2000);var world=go.AddComponent(T("ForestVoxelWorld"));Set(world,"game",game);Call(world,"Initialize");
        var start=go.transform.position+new Vector3(8,6,8);Call(world,"Carve",start+Vector3.up*.7f,1.4f);Pose(start,0);
        var anchor=Obj("safe return").transform;anchor.position=go.transform.position+new Vector3(20,12,8);Set(world,"returnPoint",anchor);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(floor,scene);floor.transform.SetParent(root.transform);floor.transform.position=anchor.position-Vector3.up*.6f;floor.transform.localScale=new Vector3(4,1,4);
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(wall,scene);wall.transform.SetParent(root.transform);wall.transform.position=anchor.position+Vector3.up*.9f;wall.transform.localScale=Vector3.one*2;
        var mine=Obj("legacy return fallback").AddComponent(T("ForestSlopedMine"));Set(mine,"game",game);var entrance=Obj("legacy entrance").transform;entrance.position=anchor.position+Vector3.forward*3-Vector3.up*.15f;Set(mine,"entrance",entrance);
        var expedition=Obj("expedition").AddComponent(T("ForestExpedition"));Set(expedition,"mine",mine);Set(game,"expedition",expedition);
        var handler=player.GetComponent(T("ForestPlayerInput"));Set(handler,"game",game);string before=JsonUtility.ToJson(Call(world,"Capture"));Physics.SyncTransforms();
        Home(handler);Assert.That(player.transform.position,Is.EqualTo(start),"Home bypassed the blocked safe return through legacy fallback");
        wall.SetActive(false);Physics.SyncTransforms();
        foreach(string state in new[]{"Pause","Inventory","Record"}){Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),state));Home(handler);Assert.That(player.transform.position,Is.EqualTo(start),"Home moved player while "+state);}
        Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Playing"));Home(handler);Assert.That(player.transform.position,Is.EqualTo(anchor.position));Assert.That(JsonUtility.ToJson(Call(world,"Capture")),Is.EqualTo(before));
        var continuous=Obj("continuous fallback").AddComponent(T("ForestContinuousMine"));Set(continuous,"mine",mine);Set(continuous,"terrain",world);Set(mine,"continuousTerrain",continuous);
        var outside=anchor.position+Vector3.right*5;Pose(outside,0);wall.SetActive(true);Physics.SyncTransforms();Home(handler);Assert.That(player.transform.position,Is.EqualTo(outside),"Legacy entrance bypassed blocked destination");
        wall.SetActive(false);Physics.SyncTransforms();Home(handler);Assert.That(player.transform.position,Is.EqualTo(anchor.position));yield return null;
    }
    private void Home(Component handler)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Home));InputSystem.Update();Call(handler,"Update");InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();
    }
    [UnityTest] public IEnumerator DeepCheckpointPreparesCollisionBeforeGameplayResumes()
    {
        var checkpoint=Get(authoredGame,"checkpoint");Call(authoredGame,"StartGame");var actor=(Component)Get(authoredGame,"player");((Behaviour)actor).enabled=false;
        var mine=Get(Get(authoredGame,"expedition"),"mine");var world=Get(Get(mine,"continuousTerrain"),"terrain");var route=(Transform[])Get(mine,"route");var feet=route[45].position+Vector3.up*.15f;
        Call(world,"Carve",feet+Vector3.up,1.4f);Call(world,"PrepareLanding",feet);Call(actor,"ResetPosition",feet,Quaternion.identity);
        var saved=Call(checkpoint,"Capture","Deep collision QA",null);Call(actor,"ResetPosition",new Vector3(0,1,-20),Quaternion.identity);Call(world,"PrepareLanding",actor.transform.position);
        var args=new object[]{saved,null};Assert.That((bool)checkpoint.GetType().GetMethod("Apply").Invoke(checkpoint,args),Is.True,"Deep save rejected: "+args[1]);
        Assert.That(actor.transform.position,Is.EqualTo(feet));Physics.SyncTransforms();
        bool floor=((Component)world).GetComponentsInChildren<MeshCollider>().Any(c=>c.enabled&&c.Raycast(new Ray(feet+Vector3.up*.25f,Vector3.down),out var hit,1.5f));
        Assert.That(floor,Is.True,"Deep save resumed before the destination terrain colliders were streamed");yield return null;
    }
    [UnityTest] public IEnumerator ScenarioNewGameIntroAndSaveReloadKeepNpcHudAndIdsLinked()
    {
        Call(authoredGame,"BeginNewStory");var narrative=Get(authoredGame,"narrative");Assert.That(Prop(authoredGame,"State").ToString(),Is.EqualTo("Narrative"));var expected=(string[])Get(T("ForestScenario").GetProperty("Text").GetValue(null),"prologue");Assert.That(((string[])Prop(narrative,"Lines")),Is.EqualTo(expected));
        for(int i=0;i<expected.Length;i++)Call(narrative,"Next");Assert.That(Prop(authoredGame,"State").ToString(),Is.EqualTo("Playing"));
        var progress=Get(authoredGame,"quests");var actor=(Component)Get(authoredGame,"player");((Behaviour)actor).enabled=false;
        var naru=source.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren(T("ForestNpc"),true)).Cast<Component>().Single(n=>((string)Get(n,"displayName")).Contains("나루"));
        Call(actor,"ResetPosition",naru.transform.position+Vector3.right,Quaternion.identity);Call(Get(authoredGame,"view"),"CaptureCursor");Call(authoredGame,"OpenDialogue",naru);Assert.That(Call(progress,"Act","Q001"),Is.True);Call(narrative,"Finish");
        foreach(string name in new[]{"leader","ledger","equip"})Call(progress,"Record",name);
        var checkpoint=Get(authoredGame,"checkpoint");var snapshot=Call(checkpoint,"Capture","Scenario accepted QA",null);var chapters=(string[])Call(Get(authoredGame,"story"),"CaptureIds");
        var args=new object[]{snapshot,null};Assert.That((bool)checkpoint.GetType().GetMethod("Apply").Invoke(checkpoint,args),Is.True,args[1]?.ToString());Assert.That(Prop(authoredGame,"State").ToString(),Is.EqualTo("Playing"));Assert.That(Prop(narrative,"Active"),Is.False,"Load must not replay the prologue");
        Assert.That(Prop(progress,"TrackingTitle"),Is.EqualTo("빈집에 켜진 불"));Assert.That(Prop(progress,"Objective").ToString(),Does.Contain("완료 보고"));Assert.That(T("ForestVillageStory").GetMethod("Marker").Invoke(null,new object[]{authoredGame,naru}),Is.EqualTo("?"));
        Assert.That((string[])Call(Get(authoredGame,"story"),"CaptureIds"),Is.EqualTo(chapters));
        var residents=source.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren(T("ForestNpc"),true)).Cast<Component>().ToArray();Assert.That(residents.Length,Is.EqualTo(14));foreach(var resident in residents)Assert.That(((string[])Call(resident,"DialogueLines",authoredGame)).Length,Is.GreaterThan(0));yield return null;
    }
    [UnityTest] public IEnumerator ScenarioBothEndingOrdersSaveRestoreAndFailureRollbackRemainIndependent()
    {
        var checkpoint=Get(authoredGame,"checkpoint");var originalPath=Get(checkpoint,"verificationPath");string directory="C:/work/forest/Verification/StoryApplied20261116";System.IO.Directory.CreateDirectory(directory);
        try
        {
            foreach(bool bFirst in new[]{false,true})
            {
                Call(authoredGame,"StartGame");var actor=(Component)Get(authoredGame,"player");((Behaviour)actor).enabled=false;var expedition=Get(authoredGame,"expedition");var progress=Get(authoredGame,"quests");
                foreach(bool endingB in new[]{bFirst,!bFirst})
                {
                    var record=((Array)Get(expedition,"records")).Cast<Component>().Single(r=>(int)Get(r,"index")== (endingB?3:-1));Call(actor,"ResetPosition",record.transform.position-Vector3.up,Quaternion.identity);Call(Get(authoredGame,"view"),"CaptureCursor");
                    if(endingB){Call(expedition,"OpenRecord",3,true);Assert.That(Prop(authoredGame,"State").ToString(),Is.EqualTo("Record"));Call(authoredGame,"Resume");Assert.That(Prop(expedition,"EndingBSeen"),Is.False,"Closing a record cannot complete ending B");Call(Get(authoredGame,"view"),"CaptureCursor");Call(expedition,"OpenRecord",3,true);}
                    else{Call(Get(authoredGame,"wallet"),"Restore",0,0,0);Call(expedition,"OpenLedger",record);Assert.That(Prop(authoredGame,"State").ToString(),Is.EqualTo("Settlement"));}
                    string task=endingB?"B206":"A105";var before=JsonUtility.ToJson(Call(progress,"Capture"));string blocked=directory+"/blocked-save-target";System.IO.Directory.CreateDirectory(blocked);Set(checkpoint,"verificationPath",blocked);
                    Assert.That(Call(expedition,endingB?"CompleteRecord":"Settle"),Is.False);Assert.That(Prop(expedition,endingB?"EndingBSeen":"EndingASeen"),Is.False);Assert.That(JsonUtility.ToJson(Call(progress,"Capture")),Is.EqualTo(before),"Failed disk save must roll back quest completion too");
                    Set(checkpoint,"verificationPath",directory+"/ending-"+(bFirst?"BA":"AB")+"-"+(endingB?"B":"A")+".json");Assert.That(Call(expedition,endingB?"CompleteRecord":"Settle"),Is.True);Assert.That(Prop(authoredGame,"State").ToString(),Is.EqualTo("Success"));Assert.That(Get(Call(progress,"Get",task),"completed"),Is.True);
                    var saved=Prop(checkpoint,"Saved");var savedTasks=Get(saved,"quests");var entries=((Array)Get(savedTasks,"quests")).Cast<object>();Assert.That(Get(entries.Single(e=>(string)Get(e,"id")==task),"completed"),Is.True,"Ending and quest flag must commit in the same save");
                    var args=new object[]{saved,null};Assert.That((bool)checkpoint.GetType().GetMethod("Apply").Invoke(checkpoint,args),Is.True,args[1]?.ToString());Assert.That(Prop(authoredGame,"State").ToString(),Is.EqualTo("Playing"));Assert.That(Prop(Get(authoredGame,"narrative"),"Active"),Is.False);Assert.That(Get(Call(progress,"Get",task),"completed"),Is.True);
                }
                Assert.That(Prop(expedition,"EndingASeen"),Is.True);Assert.That(Prop(expedition,"EndingBSeen"),Is.True);
            }
        }
        finally{Set(checkpoint,"verificationPath",originalPath);string temp=directory+"/blocked-save-target.tmp";if(System.IO.File.Exists(temp))System.IO.File.Delete(temp);}
        yield return null;
    }
}
#endif