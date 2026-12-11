using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Controlled integration runs in the authored scene; late-game funds/materials and travel are fixtures.
public static class ForestRepeatFlowVerification
{
    public const string Output="C:/work/forest/Verification/RepeatFlow20261130";
    public static string Status{get;private set;}="idle";
    private static IEnumerator routine;
    private static ForestGameSession g;
    private static int cycle,stroke;
    private static readonly List<string> log=new List<string>();
    private static readonly BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    private static readonly FieldInfo SaveOverride=typeof(ForestCheckpoint).GetField("verificationPath",Flags);
    private static object oldSaveOverride;
    public static void Start()
    {
        if(!EditorApplication.isPlaying||routine!=null)throw new InvalidOperationException("One Play run required");
        g=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();oldSaveOverride=SaveOverride.GetValue(g.checkpoint);
        Directory.CreateDirectory(Output);log.Clear();Status="running";routine=Run();EditorApplication.update+=Tick;
    }
    private static void Tick()
    {
        try{if(routine.MoveNext())return;Status="complete";}
        catch(Exception e){Status="failed: "+e;log.Add("FAIL "+e);}
        finally
        {
            if(Status!="running")
            {
                (routine as IDisposable)?.Dispose();routine=null;EditorApplication.update-=Tick;
                if(g!=null){g.narrative.Clear();g.ReturnToTitle();SaveOverride.SetValue(g.checkpoint,oldSaveOverride);}
                File.WriteAllLines(Output+"/live-flow-checks.txt",log);
            }
        }
    }
    private static void Check(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException("cycle "+cycle+" "+message);
        log.Add("PASS cycle "+cycle+" "+message);File.WriteAllLines(Output+"/live-flow-checks.txt",log);
    }
    private static IEnumerator Wait(float seconds){double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)yield return null;}
    private static void Move(Vector3 position,Quaternion rotation)
    {
        g.narrative.Clear();g.Resume();g.player.ResetPosition(position,rotation);g.view.pitch=0;g.view.ApplyLookDelta(Vector2.zero);g.view.CaptureCursor();Physics.SyncTransforms();
    }
    private static ForestNpc Npc(string name)=>UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).First(n=>n.displayName.Contains(name));
    private static void Talk(ForestNpc npc)
    {
        Move(npc.transform.position-npc.transform.forward*2.2f,Quaternion.LookRotation(npc.transform.forward));
        g.OpenDialogue(npc);Check(g.ActiveNpc==npc&&g.DialogueLines.Length>0,"dialogue opens: "+npc.displayName);
    }
    private static void Task(string id)
    {
        Talk(Npc(ForestVillageStory.Owner(id)));Check(g.quests.Act(id),"task action "+id);g.narrative.Finish();
    }
    private static void DepthAndReturn(float depth)
    {
        var mine=g.expedition.mine;var at=mine.route.First(point=>mine.entrance.position.y-point.position.y>=depth).position+Vector3.up*.12f;
        Move(at,Quaternion.identity);typeof(ForestQuestProgress).GetMethod("Update",Flags).Invoke(g.quests,null);
        Move(g.newGameSpawn.position,g.newGameSpawn.rotation);typeof(ForestQuestProgress).GetMethod("Update",Flags).Invoke(g.quests,null);
    }
    private static void Shop()
    {
        var m=UnityEngine.Object.FindObjectsByType<ForestMerchant>(FindObjectsSortMode.None).First();
        Move(m.transform.position-m.transform.forward*2.2f,Quaternion.LookRotation(m.transform.forward));
        typeof(ForestGameSession).GetField("<ActiveMerchant>k__BackingField",Flags).SetValue(g,m);
        typeof(ForestGameSession).GetMethod("SetScreen",Flags).Invoke(g,new object[]{ForestGameSession.ScreenState.Shop});
        Check(m.CanTrade(g),"merchant in range");
    }
    private static void Collect()
    {
        foreach(var drop in UnityEngine.Object.FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None).Where(d=>d.game==g).ToArray())
        {drop.TryCollect();Check(drop.TryCollect()==0,"collected drop cannot pay twice");}
    }
    private static void Work(ForestWorkTree work,int tool)
    {
        Move(work.transform.position+Vector3.right*2,Quaternion.identity);g.SelectSlot(tool);
        int jobs=g.CompletedJobs;int expected=work.GetComponent<ForestResourceYield>()?.amount??0;
        var partial=false;
        for(int i=0;i<work.requiredHits+3&&!work.Completed;i++)
        {
            int next=++stroke;Check(work.TryHit(next),"valid work stroke");
            Check(!work.TryHit(next),"same stroke is not counted twice");partial=true;
        }
        Check(partial&&work.Completed&&g.CompletedJobs==jobs+1,"work completes and pays one job");
        Check(!work.TryHit(++stroke)&&g.CompletedJobs==jobs+1,"completed work cannot pay another job");Collect();
    }
    private static void SaveLoad(string label)
    {
        var money=g.Money;var debt=g.Debt;var owned=g.inventory.CaptureOwned();
        Check(g.checkpoint.SaveProgress(label),"disk save: "+label);g.Pause();
        Check(g.checkpoint.Load()&&g.IsPlaying&&!g.opening.IsFilm&&!g.narrative.Active,"load returns to gameplay: "+label);
        Check(g.Money==money&&g.Debt==debt&&g.inventory.CaptureOwned().SequenceEqual(owned),"money debt equipment unchanged on load");
    }
    private static void VisitRecord(ForestRecord record)
    {
        var point=record.transform.position-record.transform.forward*1.4f+Vector3.up*.6f;
        if(record.index==3)g.expedition.mine.continuousTerrain.terrain.PrepareLanding(point);
        Move(point,record.transform.rotation);
    }
    private static IEnumerator Ending(bool b)
    {
        var p=g.expedition;var record=p.records.First(r=>r.index==(b?3:-1));VisitRecord(record);
        if(b)
        {
            typeof(ForestQuestProgress).GetMethod("Update",Flags).Invoke(g.quests,null);
            Check(g.quests.Get("B205").completed&&g.quests.Get("B206").accepted,"B205 completes at room; B206 waits for record");
            for(int i=0;i<3;i++){p.OpenRecord(3,true);Check(g.State==ForestGameSession.ScreenState.Record&&!p.EndingBSeen,"opening final record does not start B");g.Resume();g.view.CaptureCursor();}
            p.OpenRecord(3,true);
        }
        else p.OpenLedger(record);
        var original=SaveOverride.GetValue(g.checkpoint);
        var blocked=Output+"/blocked-save";Directory.CreateDirectory(blocked);SaveOverride.SetValue(g.checkpoint,blocked);
        var tasks=JsonUtility.ToJson(g.quests.Capture());
        Check(!(b?p.CompleteRecord():p.Settle())&&!(b?p.EndingBSeen:p.EndingASeen)&&JsonUtility.ToJson(g.quests.Capture())==tasks,"ending and quest roll back together when save fails");
        SaveOverride.SetValue(g.checkpoint,original);
        var world=p.mine.continuousTerrain.terrain;var observer=world.observer;
        Check(b?p.CompleteRecord():p.Settle(),"explicit ending action succeeds: "+(b?"B":"A"));
        Check(g.opening.IsFilm&&world.observer==g.player.transform,"story film pins streaming to player");
        var director=g.GetComponent<UnityEngine.Playables.PlayableDirector>();
        g.opening.BeginEnding(b);Check(g.GetComponent<UnityEngine.Playables.PlayableDirector>()==director,"duplicate ending start reuses existing director");
        if(b)
        {
            var wall=world.GetComponent<ForestContinuousMine>().RoomBox();var sample=wall.center+Vector3.right*(wall.extents.x+1);
            var key=Vector3Int.FloorToInt(world.transform.InverseTransformPoint(sample)/(world.spacing*world.chunkSize));
            Check(world.HasChunk(key),"room wall chunk prepared before remote insert");
            g.opening.SeekFilm(18);var wait=Wait(1.2f);while(wait.MoveNext())yield return null;
            Check(world.HasChunk(key),"village insert does not unload room wall");
            g.opening.SeekFilm(28);wait=Wait(.35f);while(wait.MoveNext())yield return null;
            Check(world.HasChunk(key),"return shot retains room wall");
            ScreenCapture.CaptureScreenshot(Output+"/B-return-cycle-"+cycle+".png");yield return null;yield return null;
        }
        var count=g.GetComponents<UnityEngine.Playables.PlayableDirector>().Length;
        for(int i=0;i<5;i++){g.opening.ToggleFilmPause();Check(g.opening.FilmPaused,"film pause");g.opening.ToggleFilmPause();}
        g.opening.SkipFilm();g.opening.SkipFilm();
        Check(!g.opening.Active&&world.observer==observer&&g.GetComponents<UnityEngine.Playables.PlayableDirector>().Length==count,"skip restores observer without duplicate director");
        Check(g.State==ForestGameSession.ScreenState.Success,"ending result remains available");g.Resume();SaveLoad("after ending "+(b?"B":"A"));
    }
    private static IEnumerator Run()
    {
        log.Add("Controlled authored-scene API checks, three cycles; travel and late-game funds are fixtures. No long soak or rebuilt EXE.");
        typeof(ForestPolishVerification).GetMethod("Resolution",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{1920,1080});
        for(cycle=1;cycle<=3;cycle++)
        {
            Directory.CreateDirectory(Output+"/cycle-"+cycle);SaveOverride.SetValue(g.checkpoint,Output+"/cycle-"+cycle+"/save.json");
            g.BeginNewStory();Check(g.opening.IsFilm&&!g.CanControl,"new game intro blocks work");g.opening.SkipFilm();g.view.CaptureCursor();
            Check(g.HasTool(0)&&g.HasTool(1)&&g.HasTool(2)&&g.quests.NeedsControlsHelp,"free tools and controls onboarding");
            for(int i=0;i<5;i++){g.Pause();g.ShowHelp();g.CloseHelp();Check(g.State==ForestGameSession.ScreenState.Pause,"guide returns to pause");g.Resume();g.ToggleInventory();g.ToggleInventory();Check(g.IsPlaying,"inventory reopen restores play");}
            Check(!g.quests.NeedsControlsHelp,"acknowledged guide stays hidden");
            Task("Q001");var ledger=g.expedition.records.First(r=>r.index==-1);VisitRecord(ledger);g.expedition.OpenLedger(ledger);Check(!g.expedition.Settle(),"debt prevents premature A");g.Resume();g.SelectSlot(0);
            typeof(ForestQuestProgress).GetMethod("Update",Flags).Invoke(g.quests,null);Check(g.quests.CanComplete("Q001"),"leader ledger equip lead to first quest report");Task("Q001");Task("Q002");
            var tree=g.trees.First(t=>t!=null&&t.GetComponent<ForestTreeWork>()!=null&&t.GetComponent<ForestResourceYield>()!=null);Work(tree,0);
            Shop();int wood=g.resources.Count(ForestResource.Wood),cash=g.Money,price=g.shop.SalePrice(ForestResource.Wood);Check(wood>0&&g.shop.Sell(ForestResource.Wood,int.MaxValue)==wood*price,"sale follows actual work and collection");Check(g.shop.Sell(ForestResource.Wood,1)==0&&g.Money==cash+wood*price,"empty repeated sale does not mint money");
            // 2026-12-02 농사 규칙: 씨앗 없음. 익은 작물 괭이 수확 → 빈 밭에 물뿌리개 → 30초 후 재성장 → 괭이 수확.
            g.Resume();Check(g.quests.CanComplete("Q002"),"wood work collection sale complete Q002");Task("Q002");
            typeof(ForestQuestProgress).GetMethod("Update",Flags).Invoke(g.quests,null);Check(g.HasTool(ForestPlayerInventory.WateringCan),"Q002 report gives the watering can");Task("Q003");
            int season=g.clock.seasons.CurrentSeason;var crop=g.farm.Plants.First(p=>p.Mature&&p.AllowsSeason(season));Work(crop.Work,2);
            Check(!crop.Mature,"hoe harvest empties the plot");
            Move(crop.transform.position+Vector3.right*1.5f,Quaternion.identity);g.SelectSlot(ForestPlayerInventory.WateringCan);g.view.CaptureCursor();
            Check(crop.InteractGrowth(g),"watering can waters the harvested plot");Check(!crop.InteractGrowth(g),"repeat watering rejected while growing");
            Check(!g.quests.Hidden("Q004"),"first watering unlocks mine task before harvest");Task("Q004");
            crop.AdvanceSeconds(ForestCropPlant.GrowSeconds-1);Check(!crop.Mature,"crop is not ready before 30 seconds");
            crop.AdvanceSeconds(1.5f);Check(crop.Mature,"watered crop regrows after 30 seconds");Work(crop.Work,2);Check(g.quests.CanComplete("Q003"),"water regrow and harvest complete Q003");Task("Q003");
            Shop();Check(g.shop.Sell(crop.item,int.MaxValue)>0,"grown crop sale creates second income kind");g.Resume();
            var spot=g.expedition.mine.route.First(point=>g.expedition.mine.entrance.position.y-point.position.y>=3.5f).position+Vector3.up*.12f;var terrain=g.expedition.mine.continuousTerrain.terrain;terrain.Carve(spot+Vector3.up*1.1f,1.3f);terrain.PrepareLanding(spot);Move(spot,Quaternion.identity);typeof(ForestQuestProgress).GetMethod("Update",Flags).Invoke(g.quests,null);
            Move(g.newGameSpawn.position,g.newGameSpawn.rotation);typeof(ForestQuestProgress).GetMethod("Update",Flags).Invoke(g.quests,null);Check(g.quests.CanComplete("Q004"),"mine depth and return complete Q004");Task("Q004");SaveLoad("early work farming mine return");
            // Seed only the later economy branch; this run does not measure time needed to earn upgrades.
            g.wallet.CreditSale(g.Debt+g.inventory.prices.Sum()+g.expedition.vehicles.Sum(v=>v.price)+1000);Shop();
            if(cycle==2){g.Resume();VisitRecord(ledger);g.expedition.OpenLedger(ledger);Check(g.Repay(int.MaxValue)>0&&g.Debt==0,"debt-first branch pays at the ledger before upgrades");g.Resume();Shop();}
            Check(!g.BuyTool(3)&&!g.HasTool(3),"retired hammer cannot be purchased or equipped");
            foreach(int slot in new[]{5,6,7}){int before=g.Money;Check(g.BuyTool(slot)&&g.HasTool(slot)&&g.Money==before-g.inventory.prices[slot],"purchase equips tool "+slot);Check(!g.BuyTool(slot)&&g.Money==before-g.inventory.prices[slot],"repeat purchase cannot charge again");}
            foreach(var v in g.expedition.vehicles){if(!v.Owned){int before=g.Money;Check(v.Buy()&&v.Owned&&g.Money==before-v.price,"vehicle purchase "+v.vehicleId);Check(!v.Buy(),"vehicle repeat purchase rejected");}}
            Check(g.Repay(int.MaxValue)==0,"shop rejects debt repayment");
            g.Resume();VisitRecord(ledger);g.expedition.OpenLedger(ledger);
            if(cycle!=2)Check(g.Repay(int.MaxValue)>0&&g.Debt==0,"equipment-first branch can then repay at the ledger");
            Check(g.Repay(int.MaxValue)==0,"fully repaid debt cannot charge twice");g.Resume();SaveLoad("purchases and repayment");
            foreach(string id in new[]{"A101","A102","A103","A104"}){Task(id);Check(g.quests.CanComplete(id),"story condition satisfied: "+id);Task(id);}
            Check(!g.expedition.EndingASeen,"settlement conversation does not start A");
            DepthAndReturn(6.5f);Task("B201");Check(g.quests.CanComplete("B201"),"six-metre exploration and return");Task("B201");
            var firstRecord=g.expedition.records.First(r=>r.index==0);VisitRecord(firstRecord);typeof(ForestQuestProgress).GetMethod("Update",Flags).Invoke(g.quests,null);
            g.expedition.OpenRecord(0,true);Check(g.State==ForestGameSession.ScreenState.Record&&g.expedition.CompleteRecord()&&!g.expedition.EndingBSeen,"ordinary record read does not trigger B");
            foreach(string id in new[]{"B202","B203"}){Task(id);Check(g.quests.CanComplete(id),"equipment and record condition: "+id);Task(id);}
            DepthAndReturn(19.5f);Task("B204");Check(g.quests.CanComplete("B204"),"nineteen-metre exploration with excavator");Task("B204");
            if(cycle==3)foreach(var chapter in g.story.chapters){Talk(chapter.resident);Check(g.story.Act(chapter.resident),"festival accept");g.narrative.Finish();g.resources.Add(chapter.item,chapter.amount);Talk(chapter.resident);int step=g.story.Step;Check(g.story.Act(chapter.resident)&&g.story.Step==step+1,"festival delivery advances one chapter");Check(!g.story.Act(chapter.resident),"same delivery cannot consume twice");g.narrative.Finish();}
            if(cycle==3)foreach(string id in new[]{"S301","S302","S303"})
            {
                var resident = Npc(ForestVillageStory.Owner(id));
                Talk(resident);
                Check(g.quests.Act(id), "daily request accepted " + id);
                var item = id == "S301" ? ForestResource.Wood : id == "S302" ? ForestResource.Carrot : ForestResource.Stone;
                g.resources.Clear();
                g.resources.Add(item, 2);
                int moneyBefore = g.Money;
                int reward = g.quests.DailyReward(id);
                Check(g.quests.CanComplete(id) && g.quests.Act(id), "daily delivery " + id);
                Check(g.resources.Count(item) == 1 && g.Money == moneyBefore + reward, "one item and displayed reward " + id);
                SaveLoad("daily delivery " + id);
                Talk(resident);
                Check(!g.quests.Act(id) && g.resources.Count(item) == 1 && g.Money == moneyBefore + reward,
                    "daily delivery cannot pay twice " + id);
                g.Resume();
            }
            foreach(bool b in cycle==2?new[]{true,false}:new[]{false,true}){var ending=Ending(b);while(ending.MoveNext())yield return ending.Current;}
            Check(g.expedition.EndingASeen&&g.expedition.EndingBSeen,"both endings survive in one world");
            Check(g.quests.Capture().quests.Count(q=>q.completed)==(cycle==3?18:15),"all main tasks complete; optional tasks included in festival cycle");
            int money=g.Money,debt=g.Debt;
            foreach(var npc in UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).Where(n=>n.gameObject.scene==g.gameObject.scene))for(int i=0;i<2;i++){Talk(npc);Check(!g.DiscussingRecord,"record epilogue requires explicit topic");g.Resume();}
            Check(g.Money==money&&g.Debt==debt,"repeated resident conversations do not pay or charge");SaveLoad("both endings and repeated residents");
            g.ReturnToTitle();Check(g.checkpoint.Load()&&!g.opening.IsFilm&&g.expedition.EndingASeen&&g.expedition.EndingBSeen,"continue from title keeps same world and no intro");
            var wait=Wait(.25f);while(wait.MoveNext())yield return null;
        }
    }
}
