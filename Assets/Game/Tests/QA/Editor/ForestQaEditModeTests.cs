using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestQaEditModeTests
{
    private Scene scene, original;
    private GameObject marker;
    private static Type T(string name) => Type.GetType(name + ", Assembly-CSharp", true);
    private Component Add(string name)
    {
        var obj = new GameObject("QA " + name);SceneManager.MoveGameObjectToScene(obj,scene);obj.transform.SetParent(marker.transform);
        return obj.AddComponent(T(name));
    }
    private static object Call(object obj, string method, params object[] args) => obj.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Invoke(obj, args);
    private static void Set(object obj, string field, object value) => obj.GetType().GetField(field, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, value);
    private static object Get(object obj, string property) => obj.GetType().GetProperty(property).GetValue(obj);
    private static object Item(int index) => Enum.ToObject(T("ForestResource"), index);
    [SetUp] public void Setup()
    {
        original=SceneManager.GetActiveScene();scene=EditorSceneManager.NewPreviewScene();
        marker=new GameObject("QA Marker " + Guid.NewGuid().ToString("N"));SceneManager.MoveGameObjectToScene(marker,scene);
    }
    [TearDown] public void Cleanup()
    {
        if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
        if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
    }
    [Test] public void Wallet_OverflowCreditDoesNotMutateMoney()
    {
        var w=Add("ForestWallet");Call(w,"Restore",int.MaxValue,10,0);
        Assert.That(Call(w,"CreditSale",1),Is.False);Assert.That(Get(w,"Money"),Is.EqualTo(int.MaxValue));
    }
    [Test] public void Wallet_RepayNeverExceedsCashOrDebt()
    {
        var w=Add("ForestWallet");Call(w,"Restore",500,300,0);
        Assert.That(Call(w,"Repay",int.MaxValue),Is.EqualTo(300));Assert.That(Get(w,"Money"),Is.EqualTo(200));Assert.That(Get(w,"Debt"),Is.EqualTo(0));
    }
    [Test] public void Wallet_NegativeRepaymentDoesNotMutateBalance()
    {
        var w=Add("ForestWallet");Call(w,"Restore",500,300,0);Assert.That(Call(w,"Repay",-1),Is.EqualTo(0));Assert.That(Get(w,"Money"),Is.EqualTo(500));
    }
    [Test] public void Regression_JobCounterMustNotOverflowNegative()
    {
        var w=Add("ForestWallet");Call(w,"Restore",0,0,int.MaxValue-1);Call(w,"RecordCompletedJob");Call(w,"RecordCompletedJob");Assert.That((int)Get(w,"CompletedJobs"),Is.EqualTo(int.MaxValue));
    }
    [Test] public void Bag_FullCapacityAndNegativeAmountsAreSafe()
    {
        var bag=Add("ForestResourceInventory");Assert.That(Call(bag,"Add",Item(0),int.MaxValue),Is.EqualTo(2304));
        Assert.That(Call(bag,"Add",Item(0),1),Is.EqualTo(0));Assert.That(Call(bag,"Add",Item(0),-20),Is.EqualTo(0));
        Assert.That(Call(bag,"Count",Item(0)),Is.EqualTo(2304));Assert.That(Call(bag,"Remove",Item(0),-1),Is.False);
    }
    [Test] public void Bag_MergeAndRepeatedRemovePreserveQuantity()
    {
        var bag=Add("ForestResourceInventory");Call(bag,"Add",Item(0),70);Call(bag,"Move",1,0);
        Assert.That(Call(bag,"Count",Item(0)),Is.EqualTo(70));Assert.That(Call(bag,"Remove",Item(0),70),Is.True);
        Assert.That(Call(bag,"Remove",Item(0),1),Is.False);Assert.That(Call(bag,"Count",Item(0)),Is.EqualTo(0));
    }
    [Test] public void Regression_BagMustRejectUnknownResourceId()
    {
        var bag=Add("ForestResourceInventory");
        foreach(int id in new[]{-1,20,999,int.MaxValue})
        {
            Assert.That(Call(bag,"Add",Item(id),1),Is.EqualTo(0));Assert.That(Call(bag,"CanAdd",Item(id),1),Is.False);
            Assert.That(Call(bag,"Count",Item(id)),Is.EqualTo(0));Assert.That(Call(bag,"Remove",Item(id),1),Is.False);
            Assert.That(T("ForestResourceInventory").GetMethod("Name").Invoke(null,new[]{Item(id)}),Is.EqualTo("알 수 없는 자원"));
            Assert.That(T("ForestResourceInventory").GetMethod("ColorOf").Invoke(null,new[]{Item(id)}),Is.EqualTo(Color.gray));
        }
        for(int id=0;id<20;id++){Assert.That(Call(bag,"Add",Item(id),1),Is.EqualTo(1));Assert.That(T("ForestResourceInventory").GetMethod("Name").Invoke(null,new[]{Item(id)}),Is.Not.Empty);}
        Assert.That(Call(bag,"Count",Item(0)),Is.EqualTo(1));
    }
    [Test] public void Player_AirborneIsNotGroundedWithCanonicalIgnoreRaycastLayer()
    {
        var player=Add("ForestPlayerController");player.gameObject.layer=2;player.transform.position=new Vector3(1000,100,1000);
        var controller=player.GetComponent<CharacterController>();controller.height=1.8f;controller.radius=.28f;controller.center=Vector3.up*.9f;
        Set(player,"controller",controller);Physics.SyncTransforms();Assert.That((bool)Get(player,"IsGrounded"),Is.False,"Only this player's collider exists at this height");
    }
    private object Data()
    {
        var d=Activator.CreateInstance(T("ForestCheckpoint+Data"));Set(d,"scene","QA");Set(d,"checkpointName","QA");
        Set(d,"rotation",Quaternion.identity);Set(d,"day",1);Set(d,"hour",8f);Set(d,"owned",new bool[8]);
        Set(d,"bag",Array.CreateInstance(T("ForestResourceInventory+Stack"),36));
        Set(d,"work",Array.CreateInstance(T("ForestCheckpoint+WorkState"),0));Set(d,"drops",Array.CreateInstance(T("ForestCheckpoint+DropState"),0));
        var market=Add("ForestMarket");Call(market,"ResetMarket",123);Set(d,"market",Call(market,"Capture"));return d;
    }
    private static bool Valid(object d) => (bool)T("ForestCheckpoint").GetMethod("Validate").Invoke(null,new[]{d});
    [Test] public void Save_ValidLegacyShapeAccepted() => Assert.That(Valid(Data()),Is.True);
    [Test] public void Save_FutureVersionRejected(){var d=Data();Set(d,"version",999);Assert.That(Valid(d),Is.False);}
    [Test] public void Save_NullBagRejected(){var d=Data();Set(d,"bag",null);Assert.That(Valid(d),Is.False);}
    [Test] public void Save_UnownedEquippedToolRejected(){var d=Data();Set(d,"equipped",true);Assert.That(Valid(d),Is.False);}
    [Test] public void Save_NaNPositionRejected(){var d=Data();Set(d,"position",new Vector3(float.NaN,0,0));Assert.That(Valid(d),Is.False);}
    [Test] public void Regression_SaveMustRejectExtremeFiniteCoordinates(){var d=Data();Set(d,"position",Vector3.one*1e20f);Assert.That(Valid(d),Is.False);}
    [Test] public void Save_PositionEnvelopePreservesNormalUndergroundAndRejectsExtremeDrops()
    {
        var d=Data();
        foreach(var position in new[]{new Vector3(9999,0,0),new Vector3(-9999,0,0),new Vector3(0,-50,220)})
        {Set(d,"position",position);Assert.That(Valid(d),Is.True);}
        foreach(var position in new[]{new Vector3(10001,0,0),new Vector3(-10001,0,0),Vector3.one*1e20f})
        {Set(d,"position",position);Assert.That(Valid(d),Is.False);}
        Set(d,"position",Vector3.zero);var drop=Activator.CreateInstance(T("ForestCheckpoint+DropState"));Set(drop,"amount",1);Set(drop,"position",Vector3.one*1e20f);
        var drops=Array.CreateInstance(drop.GetType(),1);drops.SetValue(drop,0);Set(d,"drops",drops);Assert.That(Valid(d),Is.False);
        Set(drop,"position",new Vector3(0,-30,220));Assert.That(Valid(d),Is.True);
    }
    [Test] public void Save_NaNClockRejected(){var d=Data();Set(d,"hour",float.NaN);Assert.That(Valid(d),Is.False);}
    [Test] public void Save_NegativeMoneyRejected(){var d=Data();Set(d,"money",-1);Assert.That(Valid(d),Is.False);}
    [Test] public void Save_BackupRecoversTruncatedMainFile()
    {
        var path=Path.Combine(Path.GetTempPath(),"ForestQA-"+Guid.NewGuid().ToString("N")+".json");var type=T("ForestCheckpoint");var d=Data();
        try
        {
            Set(d,"money",1);var args=new object[]{path,d,null};Assert.That(type.GetMethod("TryWrite").Invoke(null,args),Is.True,args[2] as string);
            Set(d,"money",2);Assert.That(type.GetMethod("TryWrite").Invoke(null,args),Is.True);
            File.WriteAllText(path,"{");var read=new object[]{path,null,null};Assert.That(type.GetMethod("TryRead").Invoke(null,read),Is.True);
            Assert.That(type.GetMethod("Validate").Invoke(null,new[]{read[1]}),Is.True);
            Assert.That(read[1].GetType().GetField("money").GetValue(read[1]),Is.EqualTo(1));
            foreach(string field in new[]{"economy","farming","quests","storyChapterIds"})Assert.That(read[1].GetType().GetField(field).GetValue(read[1]),Is.Null,field+" must remain absent in a legacy save");
        }
        finally{if(File.Exists(path))File.Delete(path);if(File.Exists(path+".bak"))File.Delete(path+".bak");if(File.Exists(path+".tmp"))File.Delete(path+".tmp");}
    }
    // 2026-12-03: pre-farming v1 saves (no optionalData, no "farming", no "equipmentTools") must still read.
    [Test] public void Save_LegacyFileWithoutFarmingOrEquipmentStillReads()
    {
        var path=Path.Combine(Path.GetTempPath(),"ForestQA-legacy-"+Guid.NewGuid().ToString("N")+".json");var type=T("ForestCheckpoint");var d=Data();
        try
        {
            string json=JsonUtility.ToJson(d,true);
            json=System.Text.RegularExpressions.Regex.Replace(json,"\"farming\"\\s*:\\s*\\{[^{}]*\\},?","");
            json=System.Text.RegularExpressions.Regex.Replace(json,"\"equipmentTools\"\\s*:\\s*\\[[^\\]]*\\],?","");
            Assume.That(json.Contains("\"farming\""),Is.False);Assume.That(json.Contains("\"equipmentTools\""),Is.False);
            File.WriteAllText(path,json);
            var read=new object[]{path,null,null};Assert.That(type.GetMethod("TryRead").Invoke(null,read),Is.True,read[2] as string);
            Assert.That(read[1].GetType().GetField("farming").GetValue(read[1]),Is.Null);
            Assert.That(read[1].GetType().GetField("equipmentTools").GetValue(read[1]),Is.Null);
        }
        finally{if(File.Exists(path))File.Delete(path);}
    }
    [Test] public void Save_MissingFileReturnsFailureWithoutThrow()
    {
        var args=new object[]{Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")),null,null};Assert.That(T("ForestCheckpoint").GetMethod("TryRead").Invoke(null,args),Is.False);
    }
    private Component Session()
    {
        var g=Add("ForestGameSession");var wallet=Add("ForestWallet");var inventory=Add("ForestPlayerInventory");
        var bag=Add("ForestResourceInventory");var player=Add("ForestPlayerController");var shop=Add("ForestShop");
        Set(g,"wallet",wallet);Set(g,"inventory",inventory);Set(g,"resources",bag);Set(g,"player",player);Set(g,"shop",shop);
        Set(shop,"game",g);Set(shop,"wallet",wallet);Set(shop,"inventory",inventory);
        var models=new GameObject[8];for(int i=0;i<8;i++){models[i]=new GameObject("QA model "+i);SceneManager.MoveGameObjectToScene(models[i],scene);models[i].transform.SetParent(marker.transform);}
        Set(inventory,"toolModels",models);Call(wallet,"ResetBalance");return g;
    }
    private static void State(Component g,string state)=>Set(g,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),state));
    private object Field(object obj,string name)=>obj.GetType().GetField(name).GetValue(obj);
    private void OpenTrading(Component g)
    {var merchant=Add("ForestMerchant");Set(g,"<ActiveMerchant>k__BackingField",merchant);State(g,"Shop");}
    [Test] public void Trading_SaleRepeatedRequestsAndOverflowAreAtomic()
    {
        var g=Session();var bag=Field(g,"resources");var shop=Field(g,"shop");var wallet=Field(g,"wallet");
        Call(bag,"Add",Item(0),70);Assert.That(Call(shop,"Sell",Item(0),1),Is.EqualTo(0));OpenTrading(g);
        Assert.That(Call(shop,"Sell",Item(0),65),Is.EqualTo(22750));Assert.That(Call(bag,"Count",Item(0)),Is.EqualTo(5));
        Assert.That(Call(shop,"Sell",Item(0),int.MaxValue),Is.EqualTo(1750));Assert.That(Call(shop,"Sell",Item(0),1),Is.EqualTo(0));
        Call(bag,"Add",Item(0),1);Call(wallet,"Restore",int.MaxValue,10000,0);
        Assert.That(Call(shop,"Sell",Item(0),1),Is.EqualTo(0));Assert.That(Call(bag,"Count",Item(0)),Is.EqualTo(1));
        Assert.That(Call(shop,"Sell",Item(999),1),Is.EqualTo(0));Assert.That(Call(shop,"Sell",Item(0),-1),Is.EqualTo(0));
    }
    [Test] public void Trading_BuyToolAndRepayRejectRepeatedOrRemoteTransactions()
    {
        var g=Session();var shop=Field(g,"shop");var wallet=Field(g,"wallet");OpenTrading(g);
        Assert.That(Call(shop,"BuyTool",1),Is.False);Call(wallet,"Restore",1000,10000,0);
        Assert.That(Call(shop,"BuyTool",1),Is.True);Assert.That(Get(wallet,"Money"),Is.EqualTo(700));
        Assert.That(Call(shop,"BuyTool",1),Is.False);Assert.That(Call(shop,"BuyTool",999),Is.False);Assert.That(Get(wallet,"Money"),Is.EqualTo(700));
        Assert.That(Call(shop,"Repay",int.MaxValue),Is.EqualTo(700));Assert.That(Get(wallet,"Debt"),Is.EqualTo(9300));
        Call(wallet,"Restore",1000,9300,0);((Component)Get(g,"ActiveMerchant")).transform.position=Vector3.one*100;
        Assert.That(Call(shop,"BuyTool",2),Is.False);Assert.That(Call(shop,"Repay",100),Is.EqualTo(0));Assert.That(Get(wallet,"Money"),Is.EqualTo(1000));
    }
    [TestCase("ForestTreeWork",0)] [TestCase("ForestOreWork",1)] [TestCase("ForestFarmWork",2)]
    [TestCase("ForestCarpentryWork",3)] [TestCase("ForestDiggingWork",1)] [TestCase("ForestCropWork",2)]
    public void Work_CorrectToolAndUniqueStrokesCompleteExactlyOnce(string behaviour,int slot)
    {
        var g=Session();State(g,"Playing");var inventory=Field(g,"inventory");Call(inventory,"GrantTool",slot);
        var work=Add("ForestWorkTree");Set(work,"game",g);Set(work,"requiredHits",2);
        var rules=work.gameObject.AddComponent(T(behaviour));Set(work,"behaviour",rules);
        Assert.That(Call(work,"TryHit",1),Is.True);Assert.That(Call(work,"TryHit",1),Is.False);Assert.That(Get(work,"Progress"),Is.EqualTo(1));
        State(g,"Pause");Assert.That(Call(work,"TryHit",2),Is.False);State(g,"Playing");
        Assert.That(Call(work,"TryHit",2),Is.True);Assert.That(Call(work,"TryHit",3),Is.False);Assert.That(Get(g,"CompletedJobs"),Is.EqualTo(1));
    }
    [Test] public void Work_WrongToolAndToolChangeCannotCompleteWrongJob()
    {
        var g=Session();State(g,"Playing");var inventory=Field(g,"inventory");var work=Add("ForestWorkTree");Set(work,"game",g);Set(work,"behaviour",work.gameObject.AddComponent(T("ForestTreeWork")));
        Call(inventory,"GrantTool",1);Assert.That(Call(work,"TryHit",1),Is.False);Assert.That(Get(work,"Progress"),Is.EqualTo(0));
        Call(inventory,"GrantTool",0);Assert.That(Call(work,"TryHit",1),Is.True);Call(inventory,"SelectSlot",1);Assert.That(Call(work,"TryHit",2),Is.False);
        Assert.That(Get(work,"Progress"),Is.EqualTo(1));
    }
    [Test] public void Story_AcceptDeliverAndRepeatedClickCannotConsumeTwice()
    {
        var g=Session();State(g,"Dialogue");var npc=Add("ForestNpc");Set(g,"<ActiveNpc>k__BackingField",npc);
        var story=Add("ForestStoryQuests");Set(story,"game",g);var chapter=Activator.CreateInstance(T("ForestStoryQuests+Chapter"));
        Set(chapter,"resident",npc);Set(chapter,"amount",3);Set(chapter,"item",Item(0));
        var chapters=Array.CreateInstance(chapter.GetType(),1);chapters.SetValue(chapter,0);Set(story,"chapters",chapters);
        Assert.That(Call(story,"Act",npc),Is.True);var bag=Field(g,"resources");Call(bag,"Add",Item(0),2);
        Assert.That(Call(story,"Act",npc),Is.False);Call(bag,"Add",Item(0),1);Assert.That(Call(story,"Act",npc),Is.True);
        Assert.That(Call(story,"Act",npc),Is.False);Assert.That(Get(story,"Step"),Is.EqualTo(1));Assert.That(Call(bag,"Count",Item(0)),Is.EqualTo(0));
    }
    [Test] public void Save_V2RejectsInvalidTerrainAndDuplicateMountedVehicles()
    {
        var d=Data();Set(d,"version",2);var expedition=Activator.CreateInstance(T("ForestExpedition+State"));
        Set(expedition,"cells",new[]{0,6});Set(expedition,"found",new bool[4]);Set(expedition,"read",new bool[4]);
        var vehicleType=T("ForestVehicle+State");var vehicles=Array.CreateInstance(vehicleType,2);
        for(int i=0;i<2;i++){var v=Activator.CreateInstance(vehicleType);Set(v,"id",i==0?"forest-bicycle":"forest-excavator");Set(v,"rotation",Quaternion.identity);vehicles.SetValue(v,i);}
        Set(expedition,"vehicles",vehicles);Set(d,"expedition",expedition);Assert.That(Valid(d),Is.True);
        Set(expedition,"cells",new[]{0,999});Assert.That(Valid(d),Is.False);Set(expedition,"cells",new[]{0,6});
        Set(vehicles.GetValue(1),"id","forest-bicycle");Assert.That(Valid(d),Is.False);Set(vehicles.GetValue(1),"id","forest-excavator");
        for(int i=0;i<2;i++){Set(vehicles.GetValue(i),"owned",true);Set(vehicles.GetValue(i),"mounted",true);}Assert.That(Valid(d),Is.False);
    }
    [Test] public void Market_SeedAndLegacyArrayRestoreAreDeterministic()
    {
        var m=Add("ForestMarket");Call(m,"ResetMarket",123);var first=JsonUtility.ToJson(Call(m,"Capture"));Call(m,"ResetMarket",123);Assert.That(JsonUtility.ToJson(Call(m,"Capture")),Is.EqualTo(first));
        var state=Call(m,"Capture");Set(state,"percentages",Enumerable.Repeat(100,13).ToArray());Set(state,"previous",Enumerable.Repeat(100,13).ToArray());Call(m,"Restore",state);
        for(int day=0;day<100;day++){Call(m,"AdvanceDay");for(int i=0;i<20;i++)Assert.That((int)Call(m,"Percentage",Item(i)),Is.InRange(i>=2&&i<=12&&i!=8?40:60,i>=2&&i<=12&&i!=8?200:160));}
    }
}
