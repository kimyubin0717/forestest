using System;
using System.Collections;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ForestVoxelPlayTests
{
    private static Type T(string name)=>Type.GetType(name+", Assembly-CSharp",true);
    private static object Call(object o,string method,params object[] args)=>o.GetType().GetMethod(method).Invoke(o,args);
    private static object Get(object o,string name)=>o.GetType().GetField(name).GetValue(o);
    private static void Set(object o,string name,object value)=>o.GetType().GetField(name).SetValue(o,value);
    [UnityTest]public IEnumerator MainMineUsesContinuousGroundAndLocalBrush()
    {
        const string path="Assets/Scenes/Gameplay/ForestPlayground.unity";var source=SceneManager.GetSceneByPath(path);bool opened=!source.isLoaded;
        if(opened){yield return SceneManager.LoadSceneAsync(path,LoadSceneMode.Additive);source=SceneManager.GetSceneByPath(path);}
        var test=SceneManager.CreateScene("ContinuousMainMineCheck",new CreateSceneParameters(LocalPhysicsMode.Physics3D));AsyncOperation cleanup=null;
        try
        {
            Component mine=null;foreach(var root in source.GetRootGameObjects()){mine=root.GetComponentInChildren(T("ForestSlopedMine"),true);if(mine!=null)break;}Assert.That(mine,Is.Not.Null);
            var copy=UnityEngine.Object.Instantiate(mine.gameObject);SceneManager.MoveGameObjectToScene(copy,test);foreach(var b in copy.GetComponentsInChildren<MonoBehaviour>(true))b.enabled=false;
            var continuous=copy.GetComponentInChildren(T("ForestContinuousMine"),true);Assert.That(continuous,Is.Not.Null,"Main scene still uses legacy slabs");
            var world=Get(continuous,"terrain");Set(world,"loadDistance",1000f);Call(world,"Initialize");Assert.That(Get(world,"depthGated"),Is.True);
            var original=(Component)Get(continuous,"mine");foreach(var cell in (Array)Get(original,"cells"))
            {Assert.That(((GameObject)Get(cell,"face")).activeSelf,Is.False);foreach(var collider in ((Component)cell).GetComponentsInChildren<Collider>(true))Assert.That(collider.enabled,Is.False);}
            var route=(Transform[])Get(original,"route");var point=route[10].position+Vector3.up*1.2f;var field=world.GetType().GetProperty("Field").GetValue(world);var local=((Component)world).transform.InverseTransformPoint(point);
            float far=(float)Call(field,"Sample",local+Vector3.right*3);
            Assert.That(Call(world,"Dig",point,.9f,5),Is.True);Assert.That((float)Call(field,"Sample",local),Is.LessThan(0));Assert.That((float)Call(field,"Sample",local+Vector3.right*3),Is.EqualTo(far),"Whole slab or neighboring ground removed");
            Assert.That(Call(world,"Dig",point,.9f,1),Is.False,"Low tier can dig deep earth");yield return null;
        }
        finally{cleanup=SceneManager.UnloadSceneAsync(test);if(opened)SceneManager.UnloadSceneAsync(source);}
        yield return cleanup;
    }
    [UnityTest]public IEnumerator SafeReturnRejectsWallsAndPreservesExcavation()
    {
        var scene=SceneManager.CreateScene("FreeMiningReturnCheck",new CreateSceneParameters(LocalPhysicsMode.Physics3D));AsyncOperation cleanup=null;
        try
        {
            var root=new GameObject("return check world");SceneManager.MoveGameObjectToScene(root,scene);var world=root.AddComponent(T("ForestVoxelWorld"));Call(world,"Initialize");
            var systems=new GameObject("return check session");SceneManager.MoveGameObjectToScene(systems,scene);var game=(Behaviour)systems.AddComponent(T("ForestGameSession"));game.enabled=false;Set(world,"game",game);
            var player=new GameObject("return check player");SceneManager.MoveGameObjectToScene(player,scene);var controller=(Behaviour)player.AddComponent(T("ForestPlayerController"));controller.enabled=false;Set(game,"player",controller);
            player.transform.position=new Vector3(8,8,8);Call(world,"Carve",new Vector3(8,8,8),1.1f);string before=JsonUtility.ToJson(Call(world,"Capture"));
            var anchor=new GameObject("safe point");SceneManager.MoveGameObjectToScene(anchor,scene);anchor.transform.position=new Vector3(-2,11,8);Set(world,"returnPoint",anchor.transform);
            var platform=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(platform,scene);platform.transform.position=anchor.transform.position-Vector3.up*.3f;platform.transform.localScale=new Vector3(3,.2f,3);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(wall,scene);wall.transform.position=anchor.transform.position+Vector3.up*.9f;wall.transform.localScale=Vector3.one*2;Physics.SyncTransforms();
            Assert.That(Call(world,"ReturnToSafety"),Is.False);Assert.That(player.transform.position,Is.EqualTo(new Vector3(8,8,8)));
            wall.SetActive(false);Physics.SyncTransforms();Assert.That(Call(world,"ReturnToSafety"),Is.True);Assert.That(player.transform.position,Is.EqualTo(anchor.transform.position));
            Assert.That(JsonUtility.ToJson(Call(world,"Capture")),Is.EqualTo(before),"Returning must preserve excavated state");yield return null;
        }
        finally{cleanup=SceneManager.UnloadSceneAsync(scene);}
        yield return cleanup;
    }
    [UnityTest]public IEnumerator ExistingMineOpenedRouteHasFloorAndAllowsRoundTrip()
    {
        const string path="Assets/Scenes/Gameplay/ForestPlayground.unity";
        var source=SceneManager.GetSceneByPath(path);bool opened=!source.isLoaded;
        if(opened){yield return SceneManager.LoadSceneAsync(path,LoadSceneMode.Additive);source=SceneManager.GetSceneByPath(path);}
        var test=SceneManager.CreateScene("ExistingMineCollisionCheck",new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        AsyncOperation cleanup=null;
        try
        {
            Component mine=null;
            foreach(var root in source.GetRootGameObjects()){var found=root.GetComponentInChildren(T("ForestSlopedMine"),true);if(found!=null){mine=found;break;}}
            Assert.That(mine,Is.Not.Null);
            var copy=UnityEngine.Object.Instantiate(mine.gameObject);SceneManager.MoveGameObjectToScene(copy,test);
            foreach(var behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
            foreach(var cell in copy.GetComponentsInChildren(T("ForestDigCell"),true))Call(cell,"Restore",(int)Get(cell,"requiredHits"));
            var copied=copy.GetComponent(T("ForestSlopedMine"));var route=(Transform[])Get(copied,"route");Assert.That(route.Length,Is.GreaterThan(1));
            var continuous=Get(copied,"continuousTerrain");
            if(continuous!=null)
            {
                var terrain=Get(continuous,"terrain");Set(terrain,"loadDistance",1000f);Call(terrain,"Initialize");
                var legacyCells=(Array)Get(copied,"cells");var cleared=new int[legacyCells.Length];for(int i=0;i<cleared.Length;i++)cleared[i]=(int)Get(legacyCells.GetValue(i),"requiredHits");
                Call(continuous,"ImportClearedLegacyRoute",cleared);
            }
            // The entrance joins the existing surface floor outside the mine root.
            foreach(var root in source.GetRootGameObjects())foreach(var collider in root.GetComponentsInChildren<Collider>())
            {
                if(collider.transform.IsChildOf(mine.transform)||!(collider.name.StartsWith("COL_SpringTerrain_")||collider.name=="COL_RM_WalkableFloor"))continue;
                if(!collider.bounds.Intersects(new Bounds(route[0].position,Vector3.one*8)))continue;
                var floorCopy=UnityEngine.Object.Instantiate(collider.gameObject);floorCopy.transform.SetPositionAndRotation(collider.transform.position,collider.transform.rotation);floorCopy.transform.localScale=collider.transform.lossyScale;SceneManager.MoveGameObjectToScene(floorCopy,test);
            }
            var player=new GameObject("authored mine capsule");SceneManager.MoveGameObjectToScene(player,test);var cc=player.AddComponent<CharacterController>();
            cc.height=1.8f;cc.radius=.28f;cc.center=Vector3.up*.9f;cc.stepOffset=.3f;cc.skinWidth=.03f;cc.minMoveDistance=0;
            player.transform.position=route[0].position+Vector3.up*.12f;Physics.SyncTransforms();
            var physics=test.GetPhysicsScene();
            for(int direction=0;direction<2;direction++)
            for(int k=1;k<route.Length;k++)
            {
                int from=direction==0?k-1:route.Length-k;int to=direction==0?k:route.Length-k-1;
                var a=route[from].position;var b=route[to].position;float length=Vector3.Distance(a,b);int steps=Mathf.CeilToInt(length/.08f);
                for(int i=1;i<=steps;i++)
                {
                    var expected=Vector3.Lerp(a,b,i/(float)steps);
                    bool hasFloor=physics.Raycast(expected+Vector3.up*.7f,Vector3.down,out var floor,2);
                    string detail="";
                    if(!hasFloor)foreach(var root in source.GetRootGameObjects())foreach(var c in root.GetComponentsInChildren<Collider>())
                        if(c.Raycast(new Ray(expected+Vector3.up*3,Vector3.down),out var h,8))detail+=" | "+c.name+" y="+h.point.y;
                    Assert.That(hasFloor,Is.True,"Authored mine floor hole segment="+from+" to="+to+" t="+i/(float)steps+" expected="+expected+" source hits="+detail);
                    var delta=expected-player.transform.position;delta.y=0;cc.Move(Vector3.ClampMagnitude(delta,.1f)+Vector3.down*.04f);
                }
                var nearby=new Collider[32];int overlaps=physics.OverlapCapsule(player.transform.position+Vector3.up*.35f,player.transform.position+Vector3.up*1.45f,.4f,nearby);string blockers=string.Join(" | ",nearby.Take(overlaps).Select(c=>c.name+" at "+c.transform.position));
                Assert.That(Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),new Vector2(b.x,b.z)),Is.LessThan(.55f),"Authored mine capsule stuck at waypoint "+to+" direction="+direction+" actual="+player.transform.position+" target="+b+" blockers="+blockers);
                Assert.That(player.transform.position.y,Is.GreaterThan(b.y-.8f),"Authored mine fall at waypoint "+to);
            }
            yield return null;
        }
        finally{cleanup=SceneManager.UnloadSceneAsync(test);if(opened)SceneManager.UnloadSceneAsync(source);}
        yield return cleanup;
    }
    [UnityTest]public IEnumerator PlayerCapsuleCanWalkTunnelAcrossChunkSeamsAndReturn()
    {
        var scene=SceneManager.CreateScene("FreeMiningCapsuleCheck",new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        AsyncOperation unload=null;
        try
        {
            var root=new GameObject("tunnel collision world");SceneManager.MoveGameObjectToScene(root,scene);var world=root.AddComponent(T("ForestVoxelWorld"));Call(world,"Initialize");
            for(float x=2;x<=14;x+=.5f)Call(world,"Carve",new Vector3(x,6,8),1.15f);
            var physics=scene.GetPhysicsScene();Physics.SyncTransforms();
            for(float x=2.5f;x<=13.5f;x+=.25f)
            {
                Assert.That(physics.Raycast(new Vector3(x,6.1f,8),Vector3.down,out var floor,3),Is.True,"Floor hole at x="+x);
                Assert.That(floor.point.y,Is.InRange(4.5f,5.2f),"Unexpected floor seam at x="+x);
                Assert.That(physics.Raycast(new Vector3(x,6,8),Vector3.forward,out var wall,2),Is.True,"Side wall hole at x="+x);
                Assert.That(physics.Raycast(new Vector3(x,6,8),Vector3.up,out var ceiling,2),Is.True,"Ceiling hole at x="+x);
            }
            var player=new GameObject("1.8m player collision capsule");SceneManager.MoveGameObjectToScene(player,scene);
            var controller=player.AddComponent<CharacterController>();controller.height=1.8f;controller.radius=.28f;controller.center=Vector3.up*.9f;controller.stepOffset=.3f;controller.skinWidth=.03f;controller.minMoveDistance=0;
            player.transform.position=new Vector3(2.5f,5.1f,8);Physics.SyncTransforms();
            for(int i=0;i<160;i++)controller.Move(new Vector3(.06875f,-.04f,0));
            Assert.That(player.transform.position.x,Is.GreaterThan(13),"Player stuck during forward tunnel traversal");
            Assert.That(player.transform.position.y,Is.GreaterThan(4.5f),"Player fell through chunk seam");
            for(int i=0;i<160;i++)controller.Move(new Vector3(-.06875f,-.04f,0));
            Assert.That(player.transform.position.x,Is.LessThan(3),"Player cannot return through tunnel");
            // Press into a wall, then reverse: a contact must not permanently trap the capsule.
            for(int i=0;i<30;i++)controller.Move(new Vector3(0,-.03f,.1f));
            float pressed=player.transform.position.z;
            for(int i=0;i<20;i++)controller.Move(new Vector3(0,-.03f,-.04f));
            Assert.That(player.transform.position.z,Is.LessThan(pressed-.4f),"Wall contact traps player on reversal");
            yield return null;
        }
        finally{unload=SceneManager.UnloadSceneAsync(scene);}
        yield return unload;
    }
    [UnityTest]public IEnumerator FullBagOreAndTerrainSurviveRuntimeReload()
    {
        var scene=SceneManager.CreateScene("FreeMiningRuntimeCheck",new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        var definition=ScriptableObject.CreateInstance(T("ForestVoxelOreDefinition"));
        AsyncOperation unload=null;
        try
        {
            var systems=new GameObject("isolated mining game");SceneManager.MoveGameObjectToScene(systems,scene);
            var game=(Behaviour)systems.AddComponent(T("ForestGameSession"));game.enabled=false;
            var bag=systems.AddComponent(T("ForestResourceInventory"));Set(game,"resources",bag);Set(game,"wallet",systems.AddComponent(T("ForestWallet")));
            var root=new GameObject("runtime voxel world");SceneManager.MoveGameObjectToScene(root,scene);var world=root.AddComponent(T("ForestVoxelWorld"));Set(world,"game",game);
            Set(definition,"probability",1f);Set(definition,"depthRange",new Vector2(.6f,12));
            var definitions=Array.CreateInstance(T("ForestVoxelOreDefinition"),1);definitions.SetValue(definition,0);Set(world,"oreTypes",definitions);Call(world,"Initialize");
            yield return null;
            var state=Call(world,"Capture");var ore=((Array)Get(state,"ores")).GetValue(0);var point=(Vector3)Get(ore,"position");int id=(int)Get(ore,"id");
            Assert.That(Call(world,"Carve",point+Vector3.right*.7f,.75f),Is.True);
            var resourceType=T("ForestResource");Call(bag,"Add",Enum.ToObject(resourceType,0),36*64);
            Assert.That(Call(world,"HitOre",id,1),Is.False);
            for(int i=0;i<3;i++)Assert.That(Call(world,"HitOre",id,2),Is.True);
            var broken=Call(world,"Capture");var savedOre=((Array)Get(broken,"ores")).GetValue(id);
            Assert.That((int)Get(savedOre,"remaining"),Is.EqualTo(3),"Full bag keeps all rewards in world state");
            Assert.That(Call(world,"HitOre",id,2),Is.False,"One ore cannot pay twice");
            var another=((Array)Get(broken,"ores")).GetValue(1);int secondId=(int)Get(another,"id");var secondPoint=(Vector3)Get(another,"position");Call(world,"Carve",secondPoint+Vector3.right*.7f,.75f);
            Component oreTarget=null;foreach(var candidate in root.GetComponentsInChildren(T("ForestVoxelOre")))if((int)Get(candidate,"id")==secondId)oreTarget=candidate;
            Assert.That(oreTarget,Is.Not.Null);var densityState=Call(world,"Capture");Set(densityState,"ores",null);string densityBefore=JsonUtility.ToJson(densityState);
            var contacts=new Collider[]{oreTarget.GetComponent<Collider>(),root.GetComponentInChildren<MeshCollider>()};
            Assert.That(T("ForestVoxelMining").GetMethod("WorkBucket").Invoke(null,new object[]{game,contacts,secondPoint}),Is.True);
            densityState=Call(world,"Capture");Set(densityState,"ores",null);Assert.That(JsonUtility.ToJson(densityState),Is.EqualTo(densityBefore),"Bucket ore contact must not carve surrounding terrain");
            broken=Call(world,"Capture");
            string json=JsonUtility.ToJson(broken);Call(world,"Initialize");Call(world,"Restore",JsonUtility.FromJson(json,broken.GetType()));
            Assert.That(JsonUtility.ToJson(Call(world,"Capture")),Is.EqualTo(json));
            Call(bag,"Remove",Enum.ToObject(resourceType,0),64);
            var collector=new GameObject("ore recovery player");SceneManager.MoveGameObjectToScene(collector,scene);var player=(Behaviour)collector.AddComponent(T("ForestPlayerController"));player.enabled=false;Set(game,"player",player);collector.transform.position=(Vector3)Get(savedOre,"position");
            game.GetType().GetField("<State>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(game,Enum.Parse(T("ForestGameSession+ScreenState"),"Playing"));
            int totalBefore=((Array)Get(Call(world,"Capture"),"ores")).Cast<object>().Sum(o=>(int)Get(o,"remaining"));
            world.GetType().GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(world,null);
            var recovered=((Array)Get(Call(world,"Capture"),"ores")).GetValue(id);Assert.That((int)Get(recovered,"remaining"),Is.EqualTo(0),"Freed bag space did not recover the saved broken ore");
            int totalAfter=((Array)Get(Call(world,"Capture"),"ores")).Cast<object>().Sum(o=>(int)Get(o,"remaining"));
            var item=Get(definition,"item");int collected=(int)Call(bag,"Count",item);Assert.That(collected+totalAfter,Is.EqualTo(totalBefore),"Ore quantity lost or duplicated during recovery");
            world.GetType().GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(world,null);Assert.That(Call(bag,"Count",item),Is.EqualTo(collected),"Recovered ore rewarded twice");
            var invalid=JsonUtility.FromJson(json,broken.GetType());Set(invalid,"worldId","other-world");Assert.That(Call(world,"CanRestore",invalid),Is.False);
            // Cubes are drawn, a smooth surface collides (by design): every visible chunk must still have a collider.
            foreach(var collider in root.GetComponentsInChildren<MeshCollider>())if(collider.GetComponent<MeshFilter>().sharedMesh.vertexCount>0)Assert.That(collider.sharedMesh!=null&&collider.sharedMesh.vertexCount>0,Is.True,"Visible chunk without collision");
            Assert.That(scene.GetPhysicsScene().Raycast(new Vector3(6,14,6),Vector3.down,out var hit,20),Is.True,"Cooked collider is live in isolated physics scene");
        }
        finally{UnityEngine.Object.Destroy(definition);unload=SceneManager.UnloadSceneAsync(scene);}
        yield return unload;
    }
    [UnityTest, Timeout(120000)]
    public IEnumerator RepeatedExcavationReportsCostAndPreservesSave()
    {
        var scene=SceneManager.CreateScene("MiningStressCheck",new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        AsyncOperation cleanup=null;
        try
        {
            var root=new GameObject("stress voxel world");SceneManager.MoveGameObjectToScene(root,scene);
            var world=root.AddComponent(T("ForestVoxelWorld"));Call(world,"Initialize");
            yield return null;
            long memoryBefore=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            var costs=new System.Collections.Generic.List<double>();var frames=new System.Collections.Generic.List<float>();
            int changed=0;var timer=new System.Diagnostics.Stopwatch();
            for(int y=0;y<3;y++)for(int z=0;z<8;z++)for(int x=0;x<8;x++)
            {
                int before=(int)world.GetType().GetProperty("RebuildCount").GetValue(world);
                timer.Restart();bool edited=(bool)Call(world,"Dig",new Vector3(2.5f+x*1.4f,3+y*2,2.5f+z*1.4f),.8f,5);
                timer.Stop();costs.Add(timer.Elapsed.TotalMilliseconds);if(edited)changed++;
                int rebuilt=(int)world.GetType().GetProperty("RebuildCount").GetValue(world)-before;
                Assert.That(rebuilt,Is.LessThanOrEqualTo(8),"A local brush rebuilt unrelated chunks");
                yield return null;frames.Add(Time.unscaledDeltaTime*1000);
            }
            Assert.That(changed,Is.GreaterThan(100),"Stress run must change terrain, not repeatedly hit empty air");
            costs.Sort();frames.Sort();timer.Restart();var state=Call(world,"Capture");string json=JsonUtility.ToJson(state);timer.Stop();double saveMs=timer.Elapsed.TotalMilliseconds;
            Assert.That(Call(world,"CanRestore",state),Is.True);
            timer.Restart();Call(world,"Restore",JsonUtility.FromJson(json,state.GetType()));timer.Stop();double restoreMs=timer.Elapsed.TotalMilliseconds;
            Assert.That(JsonUtility.ToJson(Call(world,"Capture")),Is.EqualTo(json));
            foreach(var collider in root.GetComponentsInChildren<MeshCollider>())
                if(collider.GetComponent<MeshFilter>().sharedMesh.vertexCount>0)
                    Assert.That(collider.sharedMesh!=null&&collider.sharedMesh.vertexCount>0,Is.True,"Visible chunk without collision after restore");
            yield return null;
            Debug.Log("MINING_STRESS platform="+Application.platform+" editor="+Application.isEditor+" attempts="+costs.Count+" changed="+changed+
                " editMedianMs="+costs[costs.Count/2]+" editP95Ms="+costs[Mathf.CeilToInt(costs.Count*.95f)-1]+" editMaxMs="+costs.Last()+
                " isolatedFrameP95Ms="+frames[Mathf.CeilToInt(frames.Count*.95f)-1]+" jsonBytes="+System.Text.Encoding.UTF8.GetByteCount(json)+
                " captureJsonMs="+saveMs+" restoreMs="+restoreMs+" allocatedBefore="+memoryBefore+" allocatedAfter="+UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong());
        }
        finally{cleanup=SceneManager.UnloadSceneAsync(scene);}
        yield return cleanup;
    }

    [UnityTest] public IEnumerator FiniteWorldSideWallsSurviveBoundaryExcavation()
    {
        var scene=SceneManager.CreateScene("MiningBoundaryCheck",new CreateSceneParameters(LocalPhysicsMode.Physics3D));AsyncOperation cleanup=null;
        try
        {
            var root=new GameObject("protected finite mine");SceneManager.MoveGameObjectToScene(root,scene);var world=root.AddComponent(T("ForestVoxelWorld"));
            foreach(int seed in new[]{73151,17,99})
            {
            Set(world,"seed",seed);Call(world,"Initialize");
            var centers=new[]{new Vector3(.75f,6,8),new Vector3(15.25f,6,8),new Vector3(8,6,.75f),new Vector3(8,6,15.25f)};
            var directions=new[]{Vector3.left,Vector3.right,Vector3.back,Vector3.forward};
            for(int i=0;i<centers.Length;i++)
            {
                Call(world,"Carve",centers[i],1.5f);Physics.SyncTransforms();
                Assert.That(scene.GetPhysicsScene().Raycast(centers[i],directions[i],out var hit,3),Is.True,"Excavation opened the finite world boundary "+directions[i]);
            }
            var saved=Call(world,"Capture");var entries=(Array)Get(saved,"density");var legacy=Array.CreateInstance(T("ForestVoxelWorld+DensityChange"),entries.Length+1);Array.Copy(entries,legacy,entries.Length);
            var edge=Activator.CreateInstance(T("ForestVoxelWorld+DensityChange"));Set(edge,"key",(int)Call(world.GetType().GetProperty("Field").GetValue(world),"Key",new Vector3Int(1,12,16)));Set(edge,"density",-2f);legacy.SetValue(edge,entries.Length);var ordered=legacy.Cast<object>().OrderBy(o=>(int)Get(o,"key")).ToArray();for(int n=0;n<ordered.Length;n++)legacy.SetValue(ordered[n],n);Set(saved,"density",legacy);
            Assert.That(Call(world,"CanRestore",saved),Is.True,"Existing edge-edit save was rejected");string json=JsonUtility.ToJson(saved);Call(world,"Restore",saved);Assert.That(JsonUtility.ToJson(Call(world,"Capture")),Is.EqualTo(json));
            Assert.That(scene.GetPhysicsScene().Raycast(centers[0],Vector3.left,out var restoredWall,3),Is.True,"Old save reopened the side wall");
            }
            yield return null;
        }
        finally{cleanup=SceneManager.UnloadSceneAsync(scene);}
        yield return cleanup;
    }
    [UnityTest] public IEnumerator AllDepthBoundariesClampLargeBrushesAndRejectLowerTiers()
    {
        var scene=SceneManager.CreateScene("MiningTierBoundaryCheck",new CreateSceneParameters(LocalPhysicsMode.Physics3D));AsyncOperation cleanup=null;
        try
        {
            var root=new GameObject("depth boundary world");SceneManager.MoveGameObjectToScene(root,scene);var world=root.AddComponent(T("ForestVoxelWorld"));Set(world,"cells",new Vector3Int(32,64,32));Set(world,"depthGated",true);Set(world,"surfaceY",30f);Call(world,"Initialize");var field=world.GetType().GetProperty("Field").GetValue(world);
            var depths=new[]{3f,7f,13f,20f};
            for(int i=0;i<depths.Length;i++)
            {
                var boundary=new Vector3(8,30-depths[i],8);var below=boundary-Vector3.up*.25f;int lower=i+1;
                Assert.That(Call(world,"RequiredTier",boundary),Is.EqualTo(lower+1));string before=JsonUtility.ToJson(Call(world,"Capture"));
                Assert.That(Call(world,"Dig",below,1.5f,lower),Is.False);Assert.That(JsonUtility.ToJson(Call(world,"Capture")),Is.EqualTo(before));
                float far=(float)Call(field,"Sample",boundary+Vector3.right*4);Assert.That(Call(world,"Dig",boundary+Vector3.up*.25f,1.5f,lower),Is.True);
                Assert.That((float)Call(field,"Sample",below),Is.GreaterThan(0),"Large low-tier brush crossed depth "+depths[i]);Assert.That((float)Call(field,"Sample",boundary+Vector3.right*4),Is.EqualTo(far));
                Assert.That(Call(world,"Dig",below,1f,lower+1),Is.True);Assert.That((float)Call(field,"Sample",below),Is.LessThan(0));
            }
            yield return null;
        }
        finally{cleanup=SceneManager.UnloadSceneAsync(scene);}
        yield return cleanup;
    }
    [UnityTest] public IEnumerator InvalidMiningInputAndSaveCannotMutateTerrain()
    {
        var scene=SceneManager.CreateScene("MiningInvalidInputCheck",new CreateSceneParameters(LocalPhysicsMode.Physics3D));AsyncOperation cleanup=null;
        try
        {
            var root=new GameObject("validation world");SceneManager.MoveGameObjectToScene(root,scene);var world=root.AddComponent(T("ForestVoxelWorld"));Call(world,"Initialize");Call(world,"Carve",new Vector3(8,6,8),1f);string before=JsonUtility.ToJson(Call(world,"Capture"));
            foreach(float radius in new[]{float.NaN,float.PositiveInfinity,-1f,0f,.1f,4.1f})Assert.That(Call(world,"Carve",new Vector3(8,6,8),radius),Is.False);
            Assert.That(Call(world,"Carve",new Vector3(float.NaN,6,8),1f),Is.False);Assert.That(Call(world,"Dig",new Vector3(8,6,8),1f,0),Is.False);Assert.That(Call(world,"Dig",new Vector3(8,6,8),1f,6),Is.False);
            var state=Call(world,"Capture");var entries=(Array)Get(state,"density");Set(entries.GetValue(0),"key",int.MaxValue);Assert.That(Call(world,"CanRestore",state),Is.False);
            var exception=Assert.Throws<TargetInvocationException>(()=>Call(world,"Restore",state));Assert.That(exception.InnerException,Is.TypeOf<ArgumentException>());Assert.That(JsonUtility.ToJson(Call(world,"Capture")),Is.EqualTo(before));yield return null;
        }
        finally{cleanup=SceneManager.UnloadSceneAsync(scene);}
        yield return cleanup;
    }

    [UnityTest]public IEnumerator ExcavatorUpdatesMeshesAcrossFramesAndResetClearsPendingWork()
    {
        var scene=SceneManager.CreateScene("Bucket mesh budget "+Guid.NewGuid().ToString("N"),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        AsyncOperation unload=null;
        try
        {
            var root=new GameObject("Bucket world");SceneManager.MoveGameObjectToScene(root,scene);
            var world=root.AddComponent(T("ForestVoxelWorld"));((Behaviour)world).enabled=false;
            Set(world,"cells",new Vector3Int(32,24,32));Set(world,"spacing",.5f);Set(world,"loadDistance",24f);
            Call(world,"Initialize");
            int before=(int)world.GetType().GetProperty("RebuildCount").GetValue(world);
            Assert.That(Call(world,"Dig",new Vector3(8,6,8),4f,5),Is.EqualTo(true));
            Assert.That(world.GetType().GetProperty("RebuildCount").GetValue(world),Is.EqualTo(before),"Bucket input must not rebuild dozens of meshes synchronously");
            var pending=world.GetType().GetProperty("PendingGeometryCount");
            Assert.That((int)pending.GetValue(world),Is.GreaterThan(0));
            var update=world.GetType().GetMethod("UpdateEditedMeshes",BindingFlags.Instance|BindingFlags.NonPublic);
            var visible = root.GetComponentsInChildren<MeshFilter>().ToDictionary(filter => filter, filter => filter.sharedMesh);
            var collisions = root.GetComponentsInChildren<MeshCollider>().ToDictionary(collider => collider, collider => collider.sharedMesh);
            int waitingFrames = 0;
            for(int frame=0;frame<200&&(int)pending.GetValue(world)>0;frame++)
            {
                update.Invoke(world,null);
                if ((int)pending.GetValue(world) > 0)
                {
                    waitingFrames++;
                    Assert.That(visible.All(entry => entry.Key.sharedMesh == entry.Value), Is.True, "Old walls stay visible until the whole cut is ready");
                    Assert.That(collisions.All(entry => entry.Key.sharedMesh == entry.Value), Is.True, "Old collision stays in place while the new geometry is built");
                }
                yield return null;
            }
            Assert.That(waitingFrames, Is.GreaterThan(0), "The brush is still prepared across frames");
            Assert.That((int)pending.GetValue(world),Is.EqualTo(0));
            Physics.SyncTransforms();
            Assert.That(scene.GetPhysicsScene().Raycast(new Vector3(8,6,8),Vector3.down,out var floor,6),Is.True,"Budgeted collision must leave a real floor");
            Assert.That(floor.point.y,Is.InRange(1.5f,3f));
            Call(world,"Dig",new Vector3(11,6,8),4f,5);
            Assert.That((int)pending.GetValue(world),Is.GreaterThan(0));
            Call(world,"Initialize");
            Assert.That((int)pending.GetValue(world),Is.EqualTo(0),"New runs cannot consume mesh work from the old density field");
        }
        finally{unload=SceneManager.UnloadSceneAsync(scene);}
        yield return unload;
    }

    [UnityTest]public IEnumerator SecretRoomPresentationDoesNotImplicitlySkipAndRestoresThePlayerCamera()
    {
        var scene=SceneManager.CreateScene("Discovery film "+Guid.NewGuid().ToString("N"));AsyncOperation unload=null;
        var cinematic=T("ForestMineCinematic");
        try
        {
            var root=new GameObject("Player camera");SceneManager.MoveGameObjectToScene(root,scene);
            var player=root.AddComponent<Camera>();player.transform.position=new Vector3(1,2,3);
            var film=(Camera)cinematic.GetMethod("Begin").Invoke(null,new object[]{player});
            SceneManager.MoveGameObjectToScene(film.gameObject,scene);
            Assert.That(cinematic.GetProperty("Active").GetValue(null),Is.EqualTo(true));
            Assert.That(cinematic.GetProperty("SkipRequested").GetValue(null),Is.EqualTo(false),"Reduced motion must never mean skip the discovery story");
            Assert.That((float)cinematic.GetField("Letterbox").GetValue(null),Is.GreaterThan(0));
            cinematic.GetMethod("ShowFilm").Invoke(null,null);Assert.That(player.enabled,Is.False);Assert.That(film.enabled,Is.True);
            cinematic.GetMethod("Shake").Invoke(null,new object[]{1f});
            bool reduced=(bool)T("ForestAccessibility").GetProperty("ReducedMotion").GetValue(null);
            if(reduced)Assert.That(film.transform.position,Is.EqualTo(player.transform.position),"Accessibility disables shaking, while retaining the scene");
            cinematic.GetMethod("RequestSkip").Invoke(null,null);Assert.That(cinematic.GetProperty("SkipRequested").GetValue(null),Is.EqualTo(true));
            cinematic.GetMethod("End").Invoke(null,null);Assert.That(player.enabled,Is.True);
            Assert.That(cinematic.GetProperty("Active").GetValue(null),Is.EqualTo(false));yield return null;
            Assert.That(film==null,Is.True);
        }
        finally{cinematic.GetMethod("End").Invoke(null,null);unload=SceneManager.UnloadSceneAsync(scene);}
        yield return unload;
    }

}
