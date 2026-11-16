using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class ForestExpansionVerification
{
    private static ForestGameSession game;
    private static readonly List<string> checks = new List<string>();
    private const string Output = "C:/Users/pkt10/ForestApply20261114";
    private static void Check(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); checks.Add("PASS " + message); }
    private static void LookAt(Vector3 feet, Vector3 target)
    {
        game.tool.SetEquipped(false);
        Vector3 delta = target - (feet + Vector3.up * 1.6f);
        game.player.ResetPosition(feet, Quaternion.Euler(0, Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,0));
        game.view.pitch=-Mathf.Atan2(delta.y,new Vector2(delta.x,delta.z).magnitude)*Mathf.Rad2Deg;
        game.view.ApplyLookDelta(Vector2.zero);Physics.SyncTransforms();game.view.CaptureCursor();
    }
    private static void KeyE()
    {
        InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());InputSystem.Update();
        InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.E));InputSystem.Update();
        game.tool.interaction.Tick();
        InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());InputSystem.Update();
    }
    private static void SavePath(string path) => typeof(ForestCheckpoint).GetField("verificationPath",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(game.checkpoint,path);
    public static string Run(string phase)
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play mode required");
        checks.Clear();game=Object.FindFirstObjectByType<ForestGameSession>();game.StartGame();game.view.CaptureCursor();
        var testScene=SceneManager.CreateScene("ForestExpansionCheck-"+Guid.NewGuid().ToString("N"));
        var marker=new GameObject("ForestExpansionCheck Marker");SceneManager.MoveGameObjectToScene(marker,testScene);
        SavePath(Output+"/check-"+phase+".json");
        try
        {
            Check(game.CanControl,"Live scene accepts gameplay input");
            if(phase=="vehicles") Vehicles(testScene);
            else if(phase=="mine") MineAndSave();
            else if(phase=="endings") Endings();
            else if(phase=="tools") ToolsAndShop();
            else throw new ArgumentException("Unknown phase");
            File.WriteAllLines(Output+"/checks-"+phase+".txt",checks);
            return string.Join("\n",checks);
        }
        catch(Exception exception){checks.Add("FAIL "+exception.Message);File.WriteAllLines(Output+"/checks-"+phase+".txt",checks);throw;}
        finally{SavePath(null);SceneManager.UnloadSceneAsync(testScene);}
    }
    private static void Vehicles(Scene testScene)
    {
        var vehicles=game.expedition.vehicles;
        Check(Mathf.Abs(vehicles[0].Speed-game.player.sprintSpeed*1.7f)<.001f,"Bicycle speed is 1.7 times sprint");
        Check(Mathf.Abs(vehicles[1].Speed-game.player.moveSpeed*.7f)<.001f,"Excavator speed is 0.7 times walking");
        foreach(var vehicle in vehicles)
        {
            vehicle.Restore(new ForestVehicle.State{id=vehicle.vehicleId,position=new Vector3(0,1.1f,-34),rotation=Quaternion.identity,owned=true});
            LookAt(vehicle.transform.position+Vector3.left*2.5f,vehicle.transform.position+Vector3.up);
            Check(ForestVehicle.Focused(game)==vehicle,"Camera focuses "+vehicle.vehicleId);
            KeyE();Check(ForestVehicle.Mounted(game)==vehicle,"E mounts "+vehicle.vehicleId);
            Check(!game.player.GetComponent<CharacterController>().enabled&&!game.tool.Equipped&&!game.SelectSlot(0),"Riding excludes walking and held-tool selection");
            Vector3 start=vehicle.transform.position;
            for(int i=0;i<20;i++)vehicle.Drive(Vector2.up,.05f);
            float moved=Vector2.Distance(new Vector2(start.x,start.z),new Vector2(vehicle.transform.position.x,vehicle.transform.position.z));
            Check(Mathf.Abs(moved-vehicle.Speed)<.2f,"Live controller movement matches speed "+vehicle.vehicleId+" ("+moved.ToString("F3")+")");
            game.Pause();start=vehicle.transform.position;vehicle.Drive(Vector2.up,.05f);
            Check(vehicle.transform.position==start,"Pause stops vehicle");game.Resume();
            var snapshot=game.checkpoint.Capture("Riding test");
            Check(ForestCheckpoint.Validate(snapshot)&&snapshot.expedition.vehicles.Count(v=>v.mounted)==1,"Mounted state is valid and captured");
            Check(game.checkpoint.Apply(snapshot,out var error)&&ForestVehicle.Mounted(game)==vehicle,"Load restores vehicle and rider: "+error);
            KeyE();Check(ForestVehicle.Mounted(game)==null&&game.player.GetComponent<CharacterController>().enabled,"E dismounts "+vehicle.vehicleId);
        }
        var bike=vehicles[0];LookAt(bike.transform.position+Vector3.left*2.5f,bike.transform.position+Vector3.up);Check(bike.TryMount(),"Mount for blocked dismount test");
        var blockers=new List<GameObject>();
        foreach(var offset in new[]{Vector3.left*1.6f,Vector3.right*1.6f,Vector3.back*2.4f,Vector3.forward*3.2f})
        {
            var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(blocker,testScene);
            blocker.transform.position=bike.transform.TransformPoint(offset)+Vector3.up*1.5f;blocker.transform.localScale=new Vector3(1.3f,3,1.3f);blockers.Add(blocker);
        }
        Physics.SyncTransforms();Check(!bike.TryDismount()&&ForestVehicle.Mounted(game)==bike,"Blocked exits keep rider safely mounted");
        foreach(var blocker in blockers)Object.DestroyImmediate(blocker);Physics.SyncTransforms();Check(bike.TryDismount(),"Dismount succeeds after an exit clears");
    }
    private static void MineAndSave()
    {
        var mine=game.expedition.mine;var cells=mine.cells;
        Check(game.trees.Length==272&&game.trees.Select(t=>ForestCheckpoint.StableId(t.transform)).Distinct().Count()==272,"Existing 272 work IDs remain unique");
        Check(game.HasTool(0)&&game.HasTool(2)&&game.HasTool(4)&&!game.HasTool(1),"New game starts with axe, hoe and shovel; pickaxe remains purchasable");
        Check(cells.Length==52&&cells.Select(c=>c.cellId).Distinct().Count()==52,"Stable excavation cell IDs are unique");
        Check(cells.Select(c=>c.requiredTier).Distinct().OrderBy(n=>n).SequenceEqual(new[]{1,2,3,4,5}),"All five equipment tiers have terrain");
        foreach(var cell in cells)cell.Restore(cell.requiredHits);Physics.SyncTransforms();
        game.player.ResetPosition(mine.entrance.position+Vector3.up*.12f,Quaternion.identity);
        var controller=game.player.GetComponent<CharacterController>();
        for(int i=1;i<mine.route.Length;i++)
        {
            var target=mine.route[i].position;
            for(int step=0;step<30;step++)
            {
                var delta=target-game.player.transform.position;delta.y=0;
                controller.Move(Vector3.ClampMagnitude(delta,.12f)+Vector3.down*.06f);
            }
            Check(new Vector2(target.x-game.player.transform.position.x,target.z-game.player.transform.position.z).magnitude<.45f,"Walk through seam "+i);
        }
        Check(game.player.transform.position.y<-15&&mine.Contains(game.player.transform.position),"Deep chamber is recognized below old fall limit");
        mine.SendMessage("Update");float maxDepth=mine.MaxDepth;Check(maxDepth>20,"Maximum depth records actual vertical depth");
        var deep=game.player.transform.position;game.player.SendMessage("Update");Check(Vector3.Distance(deep,game.player.transform.position)<1,"Normal underground travel is not reset to spawn");
        for(int i=mine.route.Length-2;i>=0;i--)
        {
            var target=mine.route[i].position;
            for(int step=0;step<30;step++){var delta=target-game.player.transform.position;delta.y=0;controller.Move(Vector3.ClampMagnitude(delta,.12f)+Vector3.down*.06f);}
            Check(new Vector2(target.x-game.player.transform.position.x,target.z-game.player.transform.position.z).magnitude<.45f,"Walk back through seam "+i);
        }
        var first=cells[0];first.Restore(0);Physics.SyncTransforms();
        Check(Mathf.Abs(mine.MaxDepth-maxDepth)<.001f,"Returning uphill preserves maximum reached depth");
        LookAt(first.transform.position-first.transform.forward*1.3f+Vector3.up*.05f,first.transform.position+Vector3.up*1.5f);
        Check(!first.TryWork(0,1)&&first.Hits==0,"Insufficient equipment cannot change terrain");
        Check(first.TryWork(1,1)&&first.Hits==1,"Valid excavation retains partial work");
        for(int i=0;i<game.resources.slots.Length;i++)game.resources.slots[i]=new ForestResourceInventory.Stack{item=ForestResource.Wood,count=64};
        int before=Object.FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None).Count(p=>p.game==game);
        Check(first.TryWork(1,5)&&first.Completed&&!first.face.activeSelf,"Completing terrain opens an actual passage");
        Check(!first.TryWork(5,6),"Destroyed terrain cannot reward twice");
        Check(Object.FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None).Count(p=>p.game==game)==before+1,"Full bag leaves exactly one recoverable resource drop");
        cells[1].Restore(2);
        var data=game.checkpoint.Capture("Expansion round trip");Check(ForestCheckpoint.Validate(data),"Expanded save validates");
        ForestCheckpoint.Data read=null;
        Check(ForestCheckpoint.TryWrite(game.checkpoint.SavePath,data,out var error)&&ForestCheckpoint.TryRead(game.checkpoint.SavePath,out read,out error),"Scoped save writes and reads: "+error);
        Check(game.checkpoint.Apply(read,out error)&&cells[0].Completed&&cells[1].Hits==2,"Save restores destroyed and partial terrain: "+error);
        int money=game.Money;read.expedition.cells[0]=999;
        Check(!game.checkpoint.Apply(read,out error)&&game.Money==money&&cells[0].Completed,"Invalid terrain is rejected before mutating live state");
        var legacy=game.checkpoint.Capture("Legacy fixture");legacy.version=1;legacy.expedition=null;
        legacy.market.percentages=legacy.market.percentages.Take(13).ToArray();legacy.market.previous=legacy.market.previous.Take(13).ToArray();legacy.money=321;legacy.debt=0;
        Check(game.checkpoint.Apply(legacy,out error)&&game.Money==321&&game.Debt==0&&game.IsPlaying&&!game.expedition.EndingASeen,"v1 preserves balances and avoids automatic ending: "+error);
        legacy.position=cells[0].transform.position+Vector3.up*.05f;
        Check(game.checkpoint.Apply(legacy,out error)&&game.Money==321&&Vector3.Distance(game.player.transform.position,mine.entrance.position)<4,"Legacy position inside the new mine is recovered without changing balances");
        var blockedPosition=game.checkpoint.Capture("Blocked saved position");blockedPosition.position=cells[0].transform.position+Vector3.up*.05f;
        Check(game.checkpoint.Apply(blockedPosition,out error)&&Vector3.Distance(game.player.transform.position,mine.entrance.position)<4,"Loading inside intact terrain returns to the safe entrance");
        Check(!File.Exists(game.checkpoint.SavePath.Replace("check-mine.json","forest-spring-story-v1.json")),"Verification uses its own save path");
    }
    private static void Visit(ForestRecord record)
    {
        game.Resume();LookAt(record.transform.position+record.transform.forward*-1.4f+Vector3.up*.1f,record.transform.position+Vector3.up*.1f);
    }
    private static void ToolsAndShop()
    {
        var merchant=Object.FindFirstObjectByType<ForestMerchant>();
        LookAt(merchant.transform.position-merchant.transform.forward*2.2f,merchant.transform.position+Vector3.up*1.2f);game.OpenShop();
        Check(game.State==ForestGameSession.ScreenState.Shop,"Merchant remains reachable");
        Check(!game.BuyTool(1)&&game.Money==0,"Insufficient money does not grant pickaxe");
        game.wallet.Restore(100000,10000,0);
        Check(game.BuyTool(1)&&game.BuyTool(6)&&game.BuyTool(7),"T2, T3 and T4 buy through existing shop");
        var excavator=game.expedition.vehicles.First(v=>v.kind==ForestVehicle.VehicleKind.Excavator);
        Check(excavator.Buy()&&excavator.Owned,"T5 vehicle ownership is purchased");
        int money=game.Money;Check(!game.BuyTool(6)&&!excavator.Buy()&&game.Money==money,"Duplicate purchases do not spend money");
        for(int i=13;i<20;i++)Check(!string.IsNullOrEmpty(ForestResourceInventory.Name((ForestResource)i))&&game.shop.SalePrice((ForestResource)i)>0,"Mineral "+i+" is registered and sellable");
        game.resources.Add(ForestResource.Coal,2);money=game.Money;
        Check(game.shop.Sell(ForestResource.Coal,2)==1000&&game.Money==money+1000&&game.resources.Count(ForestResource.Coal)==0,"New minerals use fixed sale prices and consume inventory");
        Check(game.Repay(int.MaxValue)==10000&&game.Debt==0&&game.State==ForestGameSession.ScreenState.Shop,"Full repayment unlocks settlement without starting credits");
        game.Resume();var cell=game.expedition.mine.cells[0];
        LookAt(cell.transform.position-cell.transform.forward*1.5f+Vector3.up*.1f,cell.transform.position+Vector3.up*1.5f);
        game.inventory.SelectSlot(6);game.tool.UpdatePresentation();Physics.SyncTransforms();
        InputSystem.QueueStateEvent(Mouse.current,new MouseState().WithButton(MouseButton.Left));InputSystem.Update();
        game.player.GetComponent<ForestPoweredDrill>().SendMessage("Update");
        InputSystem.QueueStateEvent(Mouse.current,new MouseState());InputSystem.Update();
        Check(cell.Hits==1,"Held drill damages the visible face from its contact tip");
        game.player.GetComponent<ForestPoweredDrill>().SendMessage("Update");Check(cell.Hits==1,"Released drill input does not add work");
        var target=game.expedition.mine.cells[47];
        excavator.Restore(new ForestVehicle.State{id=excavator.vehicleId,owned=true,position=target.transform.position-target.transform.forward*2.4f+Vector3.up*.51f,rotation=target.transform.rotation});
        LookAt(excavator.transform.position+excavator.transform.right*2.5f,excavator.transform.position+Vector3.up);
        Check(excavator.TryMount(),"Excavator mounts at deep excavation face");Physics.SyncTransforms();
        Check(excavator.Dig()&&target.Hits==3,"Bucket contact works on T5 terrain");
        Check(!excavator.Dig()&&target.Hits==3,"Bucket cooldown prevents duplicate work");
        excavator.ReleaseRider(false);
    }
    private static void Endings()
    {
        var progress=game.expedition;var ledger=progress.records.First(r=>r.index==-1);var truth=progress.records.First(r=>r.index==3);var note=progress.records.First(r=>r.index==0);
        Visit(ledger);progress.OpenLedger(ledger);Check(!progress.Settle()&&!progress.EndingASeen,"Debt blocks settlement");game.Resume();
        Visit(note);progress.OpenRecord(0,true);Check(game.State==ForestGameSession.ScreenState.Record,"Ordinary record opens");
        Check(progress.CompleteRecord()&&game.IsPlaying&&!progress.EndingBSeen,"Ordinary notes never trigger hidden ending");
        Visit(truth);Check(game.IsPlaying&&!progress.EndingBSeen,"Entering truth room alone does not end game");
        progress.OpenRecord(3,true);game.Resume();Check(!progress.EndingBSeen,"Closing truth before finishing preserves exploration");
        game.player.ResetPosition(game.expedition.mine.entrance.position,Quaternion.identity);progress.OpenRecord(3,false);
        Check(progress.CompleteRecord()&&!progress.EndingBSeen&&game.IsPlaying,"Journal reread outside truth room cannot trigger ending");
        game.wallet.Restore(10000,0,0);Visit(ledger);progress.OpenLedger(ledger);game.Resume();Check(!progress.EndingASeen,"Cancelling settlement does not consume ending");
        progress.OpenLedger(ledger);Check(progress.Settle()&&progress.EndingASeen&&game.State==ForestGameSession.ScreenState.Success,"Explicit settlement saves and starts ending A");
        Check(game.checkpoint.Apply(game.checkpoint.Saved,out var error)&&game.IsPlaying&&progress.EndingASeen,"Loading ending A continues without replay: "+error);
        Visit(truth);progress.OpenRecord(3,true);
        string blocker=Output+"/save-path-blocker";File.WriteAllText(blocker,"test");SavePath(blocker+"/save.json");
        Check(!progress.CompleteRecord()&&!progress.EndingBSeen&&game.State==ForestGameSession.ScreenState.Record,"Failed ending save leaves truth reading retryable");
        SavePath(Output+"/check-endings.json");
        Check(progress.CompleteRecord()&&progress.EndingASeen&&progress.EndingBSeen&&game.State==ForestGameSession.ScreenState.Success,"Truth completion immediately starts B and preserves A");
        Check(game.checkpoint.Apply(game.checkpoint.Saved,out error)&&game.IsPlaying&&progress.EndingASeen&&progress.EndingBSeen,"Both ending flags persist without replay: "+error);
        Visit(truth);progress.OpenRecord(3,true);Check(progress.CompleteRecord()&&game.IsPlaying,"Reading final truth again does not restart credits");
        game.StartGame();Visit(truth);progress.OpenRecord(3,true);Check(progress.CompleteRecord()&&progress.EndingBSeen&&!progress.EndingASeen,"Ending B is independent of debt and other notes");
        game.Resume();game.wallet.Restore(0,0,0);Visit(ledger);progress.OpenLedger(ledger);
        Check(progress.Settle()&&progress.EndingASeen&&progress.EndingBSeen,"Reverse order B then A also works in the same run");
    }
}
