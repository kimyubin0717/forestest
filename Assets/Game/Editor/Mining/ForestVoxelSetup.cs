using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ForestVoxelSetup
{
    public const string Folder="Assets/Game/World/FreeMining";
    public const string ScenePath="Assets/Scenes/Tests/ForestFreeMining.unity";
    [MenuItem("Forest/Mining/Run changed-part EditMode QA")]
    public static void ChangedEditQa()
    {
        SessionState.SetString("ForestTestResult","followup-edit");SessionState.SetBool("ForestFreeMiningTest",true);ForestVoxelTestCallbacks.Register();
        ForestVoxelTestCallbacks.Api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(new UnityEditor.TestTools.TestRunner.Api.Filter{testMode=UnityEditor.TestTools.TestRunner.Api.TestMode.EditMode,assemblyNames=new[]{"ForestQA.EditMode"}}));
    }
    [MenuItem("Forest/Mining/Run changed-part PlayMode QA")]
    public static void ChangedPlayQa()
    {
        SessionState.SetString("ForestTestResult","followup-play");SessionState.SetBool("ForestFreeMiningTest",true);ForestVoxelTestCallbacks.Register();
        ForestVoxelTestCallbacks.Api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(new UnityEditor.TestTools.TestRunner.Api.Filter{testMode=UnityEditor.TestTools.TestRunner.Api.TestMode.PlayMode,assemblyNames=new[]{"ForestQA.PlayMode"}}));
    }
    [MenuItem("Forest/Mining/Connect free mining region")]
    public static void ConnectMine()
    {
        var game=MainGame();var scene=game.gameObject.scene;bool dirty=scene.isDirty;
        if(scene.GetRootGameObjects().Any(g=>g.name=="Free Mining Region")){Debug.Log("Free mining region already exists");return;}
        SceneManager.SetActiveScene(scene);var root=new GameObject("Free Mining Region");Undo.RegisterCreatedObjectUndo(root,"Connect free mining region");
        var world=root.AddComponent<ForestVoxelWorld>();world.worldId="free-mine";world.cells=new Vector3Int(64,64,64);world.game=game;world.observer=game.player.transform;world.loadDistance=14;
        world.transform.position=new Vector3(40,-35,130);world.soil=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Soil.mat");world.rock=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Rock.mat");
        var items=new[]{ForestResource.Coal,ForestResource.IronOre,ForestResource.CopperOre,ForestResource.GoldOre,ForestResource.Crystal,ForestResource.Diamond};
        var definitions=new ForestVoxelOreDefinition[items.Length];
        for(int i=0;i<items.Length;i++)
        {
            string path=Folder+"/Region_"+items[i]+".asset";var d=AssetDatabase.LoadAssetAtPath<ForestVoxelOreDefinition>(path);
            if(d==null){d=ScriptableObject.CreateInstance<ForestVoxelOreDefinition>();d.oreId=items[i].ToString();d.displayName=ForestResourceInventory.Name(items[i]);d.item=items[i];d.probability=.12f;d.depthRange=new Vector2(i<3?1:12,30);d.requiredTier=i<3?2:i==4?3:4;d.salePrice=i<3?80:180;d.prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/World/SlopedMine/Prefabs/Drop_"+items[i]+".prefab");AssetDatabase.CreateAsset(d,path);}definitions[i]=d;
        }
        world.oreTypes=definitions;
        var field=new ForestVoxelField(world.seed,world.cells,world.spacing);float y=world.transform.position.y+field.Surface(1,16);
        var platform=GameObject.CreatePrimitive(PrimitiveType.Cube);platform.name="Free mine landing platform";platform.transform.SetParent(root.transform);platform.transform.position=new Vector3(38,y-.125f,146);platform.transform.localScale=new Vector3(4,.25f,6);platform.GetComponent<Renderer>().sharedMaterial=world.rock;
        var landing=new GameObject("Free mine landing").transform;landing.SetParent(root.transform);landing.position=new Vector3(38,y+.12f,146);landing.rotation=Quaternion.Euler(0,90,0);
        var entrance=game.expedition.mine.entrance;var back=new GameObject("Free mine surface return").transform;back.SetParent(root.transform);back.position=entrance.position-entrance.forward*3+Vector3.up*.15f;back.rotation=entrance.rotation;world.returnPoint=back;
        void Portal(string name,Vector3 position,Transform target,bool returning)
        {
            var board=GameObject.CreatePrimitive(PrimitiveType.Cube);board.name=name;board.transform.SetParent(root.transform);board.transform.position=position+Vector3.up*1.15f;board.transform.localScale=new Vector3(.9f,1.5f,.15f);board.GetComponent<Renderer>().sharedMaterial=world.rock;
            var portal=board.AddComponent<ForestMinePortal>();portal.game=game;portal.world=world;portal.destination=target;portal.returning=returning;
        }
        Portal("Free mining entrance",back.position+Vector3.right*2.8f,landing,false);
        Portal("Return to surface",new Vector3(36.5f,y,146),back,true);
        var zone=root.AddComponent<ForestWorkZone>();zone.displayName="자유 채굴 광산";zone.radius=35;zone.toolHint="곡괭이·드릴 · Home 안전 귀환";
        game.zones=game.zones.Concat(new[]{zone}).ToArray();EditorUtility.SetDirty(game);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
        if(!dirty)EditorSceneManager.SaveScene(scene);Debug.Log("Connected independent underground free mining region without deleting existing terrain or mine; prior dirty="+dirty);
    }
    private static ForestGameSession MainGame()
    {
        const string path="Assets/Scenes/Gameplay/ForestPlayground.unity";var scene=SceneManager.GetSceneByPath(path);
        if(!scene.isLoaded)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
        return scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ForestGameSession>(true)).Single();
    }
    [MenuItem("Forest/Mining/Connect remaining life systems")]
    public static void ConnectLife()
    {
        var game=MainGame();
        var scene=game.gameObject.scene;bool dirty=scene.isDirty;Undo.RecordObject(game,"Connect life progress");Undo.RecordObject(game.wallet,"Set new world starting debt");
        game.EnsureProgress();game.wallet.initialMoney=0;game.wallet.initialDebt=10000;
        EditorUtility.SetDirty(game);EditorUtility.SetDirty(game.wallet);EditorSceneManager.MarkSceneDirty(scene);
        if(!dirty)EditorSceneManager.SaveScene(scene);
        Debug.Log("Connected life progress and new-world starting debt; prior unsaved scene state="+dirty);
    }
    [MenuItem("Forest/Mining/Run focused life progress tests")]
    public static void LifeTests()
    {
        SessionState.SetString("ForestTestResult","life-progress");SessionState.SetBool("ForestFreeMiningTest",true);ForestVoxelTestCallbacks.Register();
        ForestVoxelTestCallbacks.Api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(new UnityEditor.TestTools.TestRunner.Api.Filter{testMode=UnityEditor.TestTools.TestRunner.Api.TestMode.EditMode,testNames=new[]{"ForestLifeProgressTests"}}));
    }
    [MenuItem("Forest/Mining/Run focused QA control tests")]
    public static void QaTests()
    {
        SessionState.SetString("ForestTestResult","qa-controls");
        SessionState.SetBool("ForestFreeMiningTest",true);ForestVoxelTestCallbacks.Register();
        ForestVoxelTestCallbacks.Api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(new UnityEditor.TestTools.TestRunner.Api.Filter{testMode=UnityEditor.TestTools.TestRunner.Api.TestMode.EditMode,testNames=new[]{"ForestQaControlTests"}}));
    }
    [MenuItem("Forest/Mining/Run focused PlayMode test")]
    public static void PlayTest()
    {
        SessionState.SetString("ForestTestResult","play-results");
        SessionState.SetBool("ForestFreeMiningTest",true);ForestVoxelTestCallbacks.Register();
        ForestVoxelTestCallbacks.Api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(new UnityEditor.TestTools.TestRunner.Api.Filter{testMode=UnityEditor.TestTools.TestRunner.Api.TestMode.PlayMode,testNames=new[]{"ForestVoxelPlayTests"}}));
    }
    [MenuItem("Forest/Mining/Create independent free mining scene")]
    public static void CreateScene()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop play mode first");
        if(File.Exists(ScenePath))throw new InvalidOperationException("Test scene already exists; open it without recreating assets");
        var source=MainGame();
        var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);Directory.CreateDirectory(Folder);Directory.CreateDirectory("Assets/Scenes/Tests");
            var soil=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.36f,.22f,.12f)};
            var rock=new Material(soil){color=new Color(.35f,.36f,.38f)};
            AssetDatabase.CreateAsset(soil,Folder+"/Soil.mat");AssetDatabase.CreateAsset(rock,Folder+"/Rock.mat");
            var iron=ScriptableObject.CreateInstance<ForestVoxelOreDefinition>();iron.prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/World/SlopedMine/Prefabs/Drop_IronOre.prefab");
            iron.probability=.85f;iron.depthRange=new Vector2(.7f,12);AssetDatabase.CreateAsset(iron,Folder+"/Iron.asset");
            var systems=new GameObject("Free mining test systems");var game=systems.AddComponent<ForestGameSession>();
            game.wallet=systems.AddComponent<ForestWallet>();game.resources=systems.AddComponent<ForestResourceInventory>();
            game.market=systems.AddComponent<ForestMarket>();game.clock=systems.AddComponent<ForestWorldClock>();game.shop=systems.AddComponent<ForestShop>();
            var player=UnityEngine.Object.Instantiate(source.player.gameObject);player.name="ForestPlayer · isolated mining test";
            SceneManager.MoveGameObjectToScene(player,scene);
            game.player=player.GetComponent<ForestPlayerController>();game.view=player.GetComponent<ForestFirstPersonView>();game.tool=player.GetComponent<ForestFirstPersonTool>();game.inventory=player.GetComponent<ForestPlayerInventory>();
            foreach(var component in player.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if(component==null)continue;var field=component.GetType().GetField("game");if(field!=null&&field.FieldType==typeof(ForestGameSession))field.SetValue(component,game);
            }
            game.shop.game=game;game.shop.inventory=game.inventory;game.shop.wallet=game.wallet;game.shop.sellPrices=(int[])source.shop.sellPrices.Clone();
            game.clock.game=game;
            player.transform.SetPositionAndRotation(new Vector3(8,11,8),Quaternion.identity);
            var world=new GameObject("Free mining density world").AddComponent<ForestVoxelWorld>();world.game=game;world.observer=game.player.transform;world.soil=soil;world.rock=rock;world.oreTypes=new[]{iron};
            var driver=systems.AddComponent<ForestVoxelTestDriver>();driver.game=game;driver.world=world;
            var light=new GameObject("Test sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.4f;light.transform.rotation=Quaternion.Euler(45,-30,0);
            // Keep test checkpoint IO entirely separate from the user's production saves.
            game.checkpoint=systems.AddComponent<ForestCheckpoint>();game.checkpoint.game=game;
            typeof(ForestCheckpoint).GetField("verificationPath",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game.checkpoint,Path.Combine(Application.temporaryCachePath,"forest-free-mining-checkpoint.json"));
            EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
            Debug.Log("Created independent free mining scene: "+ScenePath);
        }
        finally{EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(original);}
    }
    [MenuItem("Forest/Mining/Verify independent scene wiring")]
    public static void VerifyScene()
    {
        var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        try
        {
            var game=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ForestGameSession>()).Single();
            foreach(var component in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)))
            {
                if(component==null)continue;
                var serialized=new SerializedObject(component);var property=serialized.GetIterator();
                while(property.Next(true))
                {
                    if(property.propertyType!=SerializedPropertyType.ObjectReference)continue;
                    var value=property.objectReferenceValue;
                    if(value is ForestGameSession)property.objectReferenceValue=game;
                    else if(value is Component c&&c.gameObject.scene.IsValid()&&c.gameObject.scene!=scene)property.objectReferenceValue=null;
                    else if(value is GameObject g&&g.scene.IsValid()&&g.scene!=scene)property.objectReferenceValue=null;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            game.clock.game=game;
            var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ForestVoxelWorld>()).Single();world.Initialize();
            game.market.ResetMarket(73151);game.wallet.ResetBalance();game.inventory.ResetInventory();
            if(world.oreTypes[0].prefab==null)throw new Exception("Existing iron prefab missing");
            if(game.shop.SalePrice(ForestResource.IronOre)!=world.oreTypes[0].salePrice)throw new Exception("Ore sale price connection failed");
            world.Carve(new Vector3(8,10,8),.8f);
            var snapshot=game.checkpoint.Capture("isolated verification");
            if(!ForestCheckpoint.Validate(snapshot)||!ForestVoxelWorld.Matches(game,snapshot.voxelWorlds))throw new Exception("Checkpoint integration invalid");
            var path=Path.Combine(Application.temporaryCachePath,"forest-free-mining-verification.json");
            if(!ForestCheckpoint.TryWrite(path,snapshot,out string error)||!ForestCheckpoint.TryRead(path,out var read,out error)||!ForestVoxelWorld.Matches(game,read.voxelWorlds))throw new Exception("Checkpoint disk round trip: "+error);
            // Save only the authored test scene, without generated runtime meshes and ore objects.
            UnityEngine.Object.DestroyImmediate(world.gameObject);
            world=new GameObject("Free mining density world").AddComponent<ForestVoxelWorld>();world.game=game;world.observer=game.player.transform;
            world.soil=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Soil.mat");world.rock=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Rock.mat");world.oreTypes=new[]{AssetDatabase.LoadAssetAtPath<ForestVoxelOreDefinition>(Folder+"/Iron.asset")};
            game.GetComponent<ForestVoxelTestDriver>().world=world;
            var platform=scene.GetRootGameObjects().FirstOrDefault(r=>r.name=="Safe return platform");
            if(platform==null){platform=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(platform,scene);platform.name="Safe return platform";platform.transform.position=new Vector3(-2,10,8);platform.transform.localScale=new Vector3(4,.5f,4);}
            var anchor=platform.transform.Find("Safe return point")?.gameObject??new GameObject("Safe return point");if(anchor.transform.parent==null){SceneManager.MoveGameObjectToScene(anchor,scene);anchor.transform.SetParent(platform.transform);}anchor.transform.position=new Vector3(-2,10.36f,8);anchor.transform.rotation=Quaternion.Euler(0,90,0);world.returnPoint=anchor.transform;
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText("Verification/FreeMining20261115/integration.txt","PASS: isolated scene references, existing iron prefab, sale price, checkpoint capture/validation, sparse terrain and ores disk round trip.\nTemporary save: "+path);
            Debug.Log("Free mining scene wiring and checkpoint disk round trip PASS");
        }
        finally{EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(original);}
    }
    [MenuItem("Forest/Mining/Verify free mining")]
    public static void Verify()
    {
        var scene=EditorSceneManager.NewPreviewScene();var log=new System.Collections.Generic.List<string>();
        void Check(bool condition,string label){if(!condition)throw new Exception("Free mining check failed: "+label);log.Add(label);}
        var timer=System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var go=new GameObject("Voxel verification");SceneManager.MoveGameObjectToScene(go,scene);var world=go.AddComponent<ForestVoxelWorld>();
            var definition=ScriptableObject.CreateInstance<ForestVoxelOreDefinition>();definition.probability=1;definition.depthRange=new Vector2(.6f,12);
            world.oreTypes=new[]{definition};world.Initialize();
            var before=world.Capture();Check(before.ores.Length>0,"deterministic buried ore generated");
            Check(go.GetComponentsInChildren<ForestVoxelOre>().Length==0,"buried ore has no active prefab");
            var baseline=JsonUtility.ToJson(before);world.Initialize();Check(JsonUtility.ToJson(world.Capture())==baseline,"same seed reproduces density and veins");
            int builds=world.RebuildCount;
            var p=new Vector3(8,world.Field.Surface(8,8)-.2f,8);
            Check(world.Carve(p,1.1f),"surface brush removes density");
            Check(world.RebuildCount>builds&&world.RebuildCount-builds<48,"only affected chunks rebuild");
            Check(world.Field.Sample(p)<0,"brush center is empty");
            Check(go.GetComponentsInChildren<MeshCollider>().Any(c=>c.Raycast(new Ray(new Vector3(6,14,6),Vector3.down),out var hit,20)),"generated collider supports downward surface raycast");
            Check(world.Carve(new Vector3(8,6,8),.8f)&&world.Carve(new Vector3(8.6f,6,8),.8f),"horizontal underground tunnel brush");
            Check(world.Carve(new Vector3(8,5.5f,8),.8f)&&world.Field.Sample(new Vector3(8,5.5f,8))<0,"vertical underground shaft brush");
            var after=world.Capture();Check(after.density.Length>0,"sparse density delta captured");
            world.Initialize();world.Restore(JsonUtility.FromJson<ForestVoxelWorld.State>(JsonUtility.ToJson(after)));
            Check(JsonUtility.ToJson(world.Capture())==JsonUtility.ToJson(after),"JSON restore preserves density and ore progress");
            var malformed=JsonUtility.FromJson<ForestVoxelWorld.State>(JsonUtility.ToJson(after));malformed.density[0].density=float.NaN;
            Check(!world.CanRestore(malformed),"non-finite density rejected");
            malformed=JsonUtility.FromJson<ForestVoxelWorld.State>(JsonUtility.ToJson(after));malformed.worldId="another-world";Check(!world.CanRestore(malformed),"other world rejected");
            malformed=JsonUtility.FromJson<ForestVoxelWorld.State>(JsonUtility.ToJson(after));malformed.density=new[]{after.density[0],after.density[0]};Check(!world.CanRestore(malformed),"duplicate samples rejected");
            var ore=world.Capture().ores[0];world.Carve(ore.position+Vector3.right*.7f,.75f);
            Check(go.GetComponentsInChildren<ForestVoxelOre>().Any(o=>o.id==ore.id),"carving reveals independent ore object");
            string terrain=JsonUtility.ToJson(new ForestVoxelWorld.State{density=world.Capture().density});
            Check(!world.HitOre(ore.id,1),"insufficient tool tier cannot mine ore");
            for(int i=0;i<definition.durability;i++)world.HitOre(ore.id,2);
            Check(JsonUtility.ToJson(new ForestVoxelWorld.State{density=world.Capture().density})==terrain,"ore mining never alters surrounding density");
            Check(!world.HitOre(ore.id,2),"completed ore cannot pay twice");
            var saved=world.Capture();world.Initialize();world.Restore(saved);Check(world.Capture().ores[ore.id].hits==definition.durability,"destroyed ore and pending reward survive load");
            Check(!world.Carve(Vector3.one,float.NaN),"invalid brush is ignored");
            Check(go.GetComponentsInChildren<MeshCollider>().All(c=>c.sharedMesh==null||c.sharedMesh==c.GetComponent<MeshFilter>()?.sharedMesh||c.GetComponent<ForestVoxelOre>()!=null),"render and collider mesh match");
            var field=new ForestVoxelField(42,new Vector3Int(16,16,16),.5f);field.Carve(new Vector3(4,5,4),1.1f,8);
            var a=ForestVoxelMesher.Build(field,new Vector3Int(0,1,0),8);var b=ForestVoxelMesher.Build(field,new Vector3Int(1,1,0),8);
            Func<Mesh,string[]> seam=m=>m.vertices.Where(v=>Mathf.Abs(v.x-4)<.00001f).Select(v=>v.y.ToString("F4")+","+v.z.ToString("F4")).Distinct().OrderBy(s=>s).ToArray();
            Check(seam(a).Length>0&&seam(a).SequenceEqual(seam(b)),"chunk boundary surface vertices agree");
            var timings=new double[20];
            for(int i=0;i<timings.Length;i++)
            {world.Carve(new Vector3(2+i*.55f,7.5f,11),.7f);timings[i]=world.LastEditMilliseconds;}
            Array.Sort(timings);
            UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);UnityEngine.Object.DestroyImmediate(definition);
            string output="Free mining checks: "+log.Count+" PASS\n"+string.Join("\n",log)+"\nTotal milliseconds: "+timer.ElapsedMilliseconds+"\n20 editor brush calls milliseconds p50/p95/max: "+timings[10]+" / "+timings[18]+" / "+timings[19]+"\nThis is Editor API timing, not standalone frame performance.";
            Directory.CreateDirectory("Verification/FreeMining20261115");File.WriteAllText("Verification/FreeMining20261115/checks.txt",output);Debug.Log(output);
        }
        catch(Exception ex){Directory.CreateDirectory("Verification/FreeMining20261115");File.WriteAllText("Verification/FreeMining20261115/checks.txt",string.Join("\n",log)+"\nFAIL: "+ex);throw;}
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
}

[InitializeOnLoad]
public sealed class ForestVoxelTestCallbacks : UnityEditor.TestTools.TestRunner.Api.ICallbacks
{
    public static UnityEditor.TestTools.TestRunner.Api.TestRunnerApi Api;
    static ForestVoxelTestCallbacks(){if(SessionState.GetBool("ForestFreeMiningTest",false))Register();}
    public static void Register(){if(Api!=null)return;Api=ScriptableObject.CreateInstance<UnityEditor.TestTools.TestRunner.Api.TestRunnerApi>();Api.RegisterCallbacks(new ForestVoxelTestCallbacks());}
    public void RunStarted(UnityEditor.TestTools.TestRunner.Api.ITestAdaptor test){}
    public void TestStarted(UnityEditor.TestTools.TestRunner.Api.ITestAdaptor test){}
    public void TestFinished(UnityEditor.TestTools.TestRunner.Api.ITestResultAdaptor result){}
    public void RunFinished(UnityEditor.TestTools.TestRunner.Api.ITestResultAdaptor result)
    {
        Directory.CreateDirectory("Verification/FreeMining20261115");UnityEditor.TestTools.TestRunner.Api.TestRunnerApi.SaveResultToFile(result,"Verification/FreeMining20261115/"+SessionState.GetString("ForestTestResult","play-results")+".xml");
        SessionState.SetBool("ForestFreeMiningTest",false);Debug.Log("Focused free mining PlayMode result: "+result.ResultState+" passed="+result.PassCount+" failed="+result.FailCount);
    }
}
