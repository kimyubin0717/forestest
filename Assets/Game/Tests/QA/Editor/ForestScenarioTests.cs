using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestScenarioTests
{
    private Scene scene;private GameObject root;private Component game,quests,bag,inventory,story,expedition,narrative,npc;
    private static Type T(string n)=>Type.GetType(n+", Assembly-CSharp",true);
    private static object Get(object o,string n)=>o.GetType().GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    private static object Prop(object o,string n)=>o.GetType().GetProperty(n).GetValue(o);
    private static void Set(object o,string n,object v)=>o.GetType().GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,v);
    private static object Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Invoke(o,args);
    private static object Static(string t,string n,params object[] args)=>T(t).GetMethod(n).Invoke(null,args);
    private Component Add(string name)=>root.AddComponent(T(name));
    private object Entry(string id)=>Call(quests,"Get",id);
    private void Done(string id){Set(Entry(id),"accepted",true);Set(Entry(id),"completed",true);}
    private void State(string value){Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),value));}
    private void Dialogue(string name){Set(npc,"displayName",name);Set(game,"<ActiveNpc>k__BackingField",npc);State("Dialogue");}
    private void Event(params string[] names){foreach(var n in names)Call(quests,"Record",n);}
    private object Resource(string name)=>Enum.Parse(T("ForestResource"),name);
    private void Depth(float depth){var state=Call(quests,"Capture");Set(state,"maxDepth",depth);Call(quests,"Restore",state);}
    [SetUp]public void Setup()
    {
        scene=EditorSceneManager.NewPreviewScene();root=new GameObject("Scenario focused QA");SceneManager.MoveGameObjectToScene(root,scene);
        game=Add("ForestGameSession");((Behaviour)game).enabled=false;quests=Add("ForestQuestProgress");Set(game,"quests",quests);Set(quests,"game",game);
        bag=Add("ForestResourceInventory");Set(game,"resources",bag);Set(game,"wallet",Add("ForestWallet"));Set(game,"clock",Add("ForestWorldClock"));
        inventory=Add("ForestPlayerInventory");Set(game,"inventory",inventory);var models=new GameObject[8];for(int i=0;i<8;i++){models[i]=new GameObject("model "+i);models[i].transform.SetParent(root.transform);}Set(inventory,"toolModels",models);
        story=Add("ForestStoryQuests");Set(game,"story",story);Set(story,"game",game);
        expedition=Add("ForestExpedition");Set(game,"expedition",expedition);Set(expedition,"game",game);
        narrative=Add("ForestNarrative");Set(game,"narrative",narrative);Set(narrative,"game",game);
        Set(game,"player",Add("ForestPlayerController"));npc=Add("ForestNpc");State("Playing");
    }
    [TearDown]public void Cleanup()=>EditorSceneManager.ClosePreviewScene(scene);
    [Test]public void DraftContainsAllStableIdsResidentsRecordsAndChoices()
    {
        var script=T("ForestScenario").GetProperty("Text").GetValue(null);var rows=(Array)Get(script,"quests");
        var ids=(string[])T("ForestQuestProgress").GetField("Ids").GetValue(null);
        Assert.That(rows.Cast<object>().Select(q=>(string)Get(q,"id")),Is.EqualTo(ids));Assert.That(rows.Cast<object>().Select(q=>(string)Get(q,"title")),Is.EqualTo((string[])T("ForestQuestProgress").GetField("Titles").GetValue(null)));Assert.That(((Array)Get(script,"residents")).Length,Is.EqualTo(14));Assert.That(((Array)Get(script,"records")).Length,Is.EqualTo(4));
        foreach(string id in new[]{"A104","B203"})Assert.That(((Array)Get(Static("ForestScenario","QuestText",id),"choices")).Length,Is.EqualTo(2));
    }
    [Test]public void StarterCropAndAnotherPlotsHarvestCannotCompleteOwnCropTutorial()
    {
        Event("till","grown","harvest");Call(quests,"StartCropCycle","plot-own");Assert.That(Call(quests,"Has","grown"),Is.False);Assert.That(Call(quests,"Has","harvest"),Is.False);
        foreach(string e in new[]{"water","grown","harvest"})Call(quests,"CropEvent",e,"plot-other");Assert.That(Call(quests,"CanComplete","Q003"),Is.False);
        foreach(string e in new[]{"water","grown","harvest"})Call(quests,"CropEvent",e,"plot-own");Assert.That(Call(quests,"CanComplete","Q003"),Is.True);
        var saved=Call(quests,"Capture");Call(quests,"ResetProgress");Call(quests,"Restore",JsonUtility.FromJson(JsonUtility.ToJson(saved),saved.GetType()));Assert.That(Get(Call(quests,"Capture"),"plantedPlot"),Is.EqualTo("plot-own"));
    }
    [Test]public void LegacyCompletedCropEventsRemainValidWithoutNewProvenanceField()
    {
        Event("till","plant","water","grown","harvest");var saved=Call(quests,"Capture");Call(quests,"Restore",JsonUtility.FromJson(JsonUtility.ToJson(saved),saved.GetType()));Assert.That(Call(quests,"CanComplete","Q003"),Is.True);
    }
    [Test]public void PlantAndFirstWaterUnlockExplorationWhileHarvestRemainsPending()
    {
        Done("Q001");Done("Q002");Set(Entry("Q003"),"accepted",true);Event("till");Call(quests,"StartCropCycle","plot");Assert.That(Call(quests,"Hidden","Q004"),Is.True);
        Call(quests,"CropEvent","water","plot");Assert.That(Call(quests,"Hidden","Q004"),Is.False);Assert.That(Call(quests,"CanComplete","Q003"),Is.False);
        Dialogue("농부 봄");var lines=(string[])Static("ForestVillageStory","Dialogue",quests,npc);Assert.That(string.Join(" ",lines),Does.Contain("하늘"));
    }
    [Test]public void ThreeMetreReturnCompletesFirstMineAndAcceptedOldTasksStayVisible()
    {
        Depth(2.99f);Event("mineenter","return");Assert.That(Call(quests,"CanComplete","Q004"),Is.False);Depth(3f);Assert.That(Call(quests,"CanComplete","Q004"),Is.True);Assert.That(Call(quests,"Has","depth10"),Is.False);
        Set(Entry("S302"),"accepted",true);var saved=Call(quests,"Capture");Call(quests,"Restore",saved);Assert.That(Call(quests,"Hidden","S302"),Is.False);
    }
    [Test]public void DeepGuidanceRequiresCorrectDepthReadRecordAndEquipmentBeforeNextBoundary()
    {
        Event("return");Call(inventory,"GrantTool",1);Depth(5.99f);Assert.That(Call(quests,"CanComplete","B201"),Is.False);Depth(6);Assert.That(Call(quests,"CanComplete","B201"),Is.True);
        Call(inventory,"GrantTool",6);((bool[])Prop(expedition,"Found"))[0]=true;Depth(11.99f);Assert.That(Call(quests,"CanComplete","B202"),Is.False);Depth(12);Assert.That(Call(quests,"CanComplete","B202"),Is.True);
        Call(inventory,"GrantTool",7);Depth(13);Assert.That(Call(quests,"CanComplete","B203"),Is.False);((bool[])Prop(expedition,"Read"))[0]=true;Assert.That(Call(quests,"CanComplete","B203"),Is.True,"One record is sufficient; never require all three");
    }
    [Test]public void OnsiteRoomArrivalCompletesGuidanceAndTracksFinalRecordWithoutTownReport()
    {
        Call(quests,"ArriveRoom");Assert.That(Get(Entry("B205"),"completed"),Is.True);Assert.That(Get(Entry("B206"),"accepted"),Is.True);Assert.That(Prop(quests,"TrackingTitle"),Is.EqualTo("마지막 페이지의 주어"));Assert.That(Prop(quests,"Objective"),Does.Contain("방 안"));Assert.That(Prop(expedition,"EndingBSeen"),Is.False);
    }
    [Test]public void ChoiceResponsesNeverSettleOrRevealEndingAndAllPagesRemainNavigable()
    {
        foreach(string id in new[]{"A104","B203"})
        {
            var text=Static("ForestScenario","QuestText",id);var choices=(Array)Get(text,"choices");
            for(int index=0;index<2;index++)
            {
                Call(narrative,"Show",id,new[]{"선택 전"},choices,false);Call(narrative,"Choose",index);Assert.That(((string[])Prop(narrative,"Lines"))[0],Is.EqualTo(((string[])Get(choices.GetValue(index),"lines"))[0]));foreach(string page in (string[])Prop(narrative,"Lines"))Call(narrative,"Next");
                Assert.That(Prop(game,"State").ToString(),Is.EqualTo("Playing"));Assert.That(Prop(expedition,"EndingASeen"),Is.False);Assert.That(Prop(expedition,"EndingBSeen"),Is.False);
            }
        }
    }
    [Test]public void SecretEndingDiscussionRequiresPlayerToChooseTopic()
    {
        Dialogue("사서 루비");Set(expedition,"<EndingBSeen>k__BackingField",true);
        var normal=(string[])Prop(game,"DialogueLines");Assert.That(string.Join(" ",normal),Does.Not.Contain("이곳에서 우리의 생활"));Call(game,"DiscussRecord");
        var secret=(string[])Prop(game,"DialogueLines");Assert.That(secret.Length,Is.GreaterThanOrEqualTo(5));Assert.That(secret.Any(l=>l.Contains("빠진 부분")),Is.True,"Keep Ruby final reply");Assert.That(secret.Any(l=>l.StartsWith("하늘:")),Is.False);Assert.That(secret[0],Does.Contain("이곳에서 우리의 생활"));Call(game,"NextDialogue");Assert.That(Prop(game,"DialogueLine"),Is.EqualTo(1));
    }
    [Test]public void FestivalAndDailyDeliveriesConsumeSeparateAmountsAndDailyRewardIsPaidOnce()
    {
        var chapters=Array.CreateInstance(T("ForestStoryQuests+Chapter"),3);string[] items={"Wood","Stone","Carrot"};int[] amounts={6,6,3};
        for(int i=0;i<3;i++){var c=Activator.CreateInstance(T("ForestStoryQuests+Chapter"));Set(c,"resident",npc);Set(c,"title","stage "+i);Set(c,"item",Resource(items[i]));Set(c,"amount",amounts[i]);chapters.SetValue(c,i);Call(bag,"Add",Resource(items[i]),amounts[i]);}Set(story,"chapters",chapters);Call(story,"Restore",0,false);Done("Q002");
        Assert.That(Call(quests,"Hidden","S301"),Is.True);Assert.That(Call(quests,"Hidden","S302"),Is.True);
        for(int i=0;i<3;i++)
        {
            Dialogue("도리");Assert.That(Call(story,"Act",npc),Is.True);Call(narrative,"Finish");Dialogue("도리");Assert.That(Call(story,"Act",npc),Is.True);Assert.That(Call(bag,"Count",Resource(items[i])),Is.EqualTo(0));Call(narrative,"Finish");
        }
        Assert.That(Call(quests,"Hidden","S301"),Is.False);Assert.That(Call(quests,"Hidden","S302"),Is.False);Assert.That(Prop(expedition,"EndingASeen"),Is.False,"Feast is not an ending");
        Dialogue("목수 도리");
        int reward = (int)Call(quests, "DailyReward", "S301");
        Assert.That(Call(quests, "Act", "S301"), Is.True, "take request");
        Assert.That(Call(quests, "Act", "S301"), Is.False, "missing item");
        var saved = Call(quests, "Capture");
        Call(quests, "ResetProgress");
        Call(quests, "Restore", JsonUtility.FromJson(JsonUtility.ToJson(saved), saved.GetType()));
        Assert.That(Get(Entry("S301"), "accepted"), Is.True);
        Assert.That(Call(quests, "DailyReward", "S301"), Is.EqualTo(reward));
        Call(bag, "Add", Resource("Wood"), 2);
        Assert.That(Call(quests, "Act", "S301"), Is.True, "deliver once");
        Assert.That(Call(bag, "Count", Resource("Wood")), Is.EqualTo(1));
        Assert.That(Prop(game, "Money"), Is.EqualTo(reward));
        Call(quests, "Restore", Call(quests, "Capture"));
        Dialogue("목수 도리");
        Assert.That(Call(quests, "Act", "S301"), Is.False, "no duplicate payout after reload");
        Call(Get(game, "clock"), "Restore", 2, 8f);
        Assert.That(Get(Entry("S301"), "accepted"), Is.False, "new day creates a fresh request");
        Assert.That(Call(quests, "Act", "S301"), Is.True);
        Assert.That(Call(quests, "Act", "S301"), Is.True);
        Assert.That(Call(bag, "Count", Resource("Wood")), Is.EqualTo(0));
        Assert.That(Prop(game, "Money"), Is.EqualTo(reward + (int)Call(quests, "DailyReward", "S301")));
        Assert.That((string[])Call(story,"CaptureIds"),Is.EqualTo(new[]{"SPRING_001","SPRING_002","SPRING_003"}));
    }
    [Test]public void DebtMustBePaidBeforeNaruOffersPaidOffDialogue()
    {
        Done("A103");Call(Get(game,"wallet"),"Restore",0,1,0);Assert.That(Call(quests,"Hidden","A104"),Is.True);Call(Get(game,"wallet"),"Restore",0,0,0);Assert.That(Call(quests,"Hidden","A104"),Is.False);
        Set(expedition,"<EndingBSeen>k__BackingField",true);Dialogue("목수 도리");Assert.That(((string[])Static("ForestVillageStory","RecordDiscussion",npc,game)).Length,Is.Zero,"Dori cannot claim to have received wood that was never delivered");
    }
    [Test]public void KoreanDialogueAndSceneTextFitTheirExistingUiRectangles()
    {
        var script=T("ForestScenario").GetProperty("Text").GetValue(null);var font=Resources.Load<Font>("Fonts/NanumGothic-Regular");Assert.That(font,Is.Not.Null);
        var style=new GUIStyle{font=font,fontSize=17,wordWrap=true};
        foreach(var q in ((Array)Get(script,"quests")).Cast<object>().Concat(((Array)Get(script,"festival")).Cast<object>()))
        foreach(var g in ((Array)Get(q,"groups")).Cast<object>())foreach(var line in (string[])Get(g,"lines"))
            Assert.That(style.CalcHeight(new GUIContent(line),864),Is.LessThanOrEqualTo(64),line);
        style.fontSize=23;foreach(string key in new[]{"prologue","feast","endingB"})foreach(string line in (string[])Get(script,key))Assert.That(style.CalcHeight(new GUIContent(line),630),Is.LessThanOrEqualTo(164),line);
    }
    [Test]public void HaneulDrillGreetingRequiresTheActualDrillNotOnlyBlastDrill()
    {
        foreach(string id in (string[])T("ForestQuestProgress").GetField("Ids").GetValue(null))Done(id);
        Dialogue("하늘");Call(inventory,"GrantTool",7);
        Assert.That(string.Join(" ",(string[])Static("ForestVillageStory","Dialogue",quests,npc)),Does.Not.Contain("드릴을 챙겼구나"));
        Call(inventory,"GrantTool",6);
        Assert.That(string.Join(" ",(string[])Static("ForestVillageStory","Dialogue",quests,npc)),Does.Contain("드릴을 챙겼구나"));
    }
    [Test]public void RubyDailyRecordComparisonRequiresBothRelevantRecordsRead()
    {
        foreach(string id in (string[])T("ForestQuestProgress").GetField("Ids").GetValue(null))Done(id);
        Depth(12);Dialogue("루비");
        Assert.That(string.Join(" ",(string[])Static("ForestVillageStory","Dialogue",quests,npc)),Does.Not.Contain("같은 봄을 적은"));
        var found=(bool[])Prop(expedition,"Found");found[0]=found[1]=true;
        Assert.That(string.Join(" ",(string[])Static("ForestVillageStory","Dialogue",quests,npc)),Does.Not.Contain("같은 봄을 적은"));
        var read=(bool[])Prop(expedition,"Read");read[0]=read[1]=true;
        Assert.That(string.Join(" ",(string[])Static("ForestVillageStory","Dialogue",quests,npc)),Does.Contain("같은 봄을 적은"));
    }
    [Test]public void ImprovedAxeCountsForDorisNewToolConversation()
    {
        foreach(string id in (string[])T("ForestQuestProgress").GetField("Ids").GetValue(null))Done(id);
        Dialogue("도리");Call(inventory,"GrantTool",5);
        Assert.That(string.Join(" ",(string[])Static("ForestVillageStory","Dialogue",quests,npc)),Does.Contain("도구가 좋아졌네"));
    }
}