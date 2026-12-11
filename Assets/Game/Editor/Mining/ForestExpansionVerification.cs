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
    // 2026-12-08: 구(11-14) 셀 방식 광산 점검(MineAndSave)은 연속 복셀 광산으로 대체되어 제거.
    // 현재 광산은 ForestRoundMineVerification·ForestRepeatFlowVerification·ForestFilm/StoryFilm 점검이 확인한다.
    private static void Visit(ForestRecord record)
    {
        game.Resume();LookAt(record.transform.position+record.transform.forward*-1.4f+Vector3.up*.1f,record.transform.position+Vector3.up*.1f);
    }
    private static void ToolsAndShop()
    {
        var merchant=Object.FindFirstObjectByType<ForestMerchant>();
        LookAt(merchant.transform.position-merchant.transform.forward*2.2f,merchant.transform.position+Vector3.up*1.2f);game.OpenShop();
        Check(game.State==ForestGameSession.ScreenState.Shop,"Merchant remains reachable");
        Check(!game.BuyTool(6)&&game.Money==0&&!game.HasTool(6),"Insufficient money does not grant the drill");
        game.wallet.Restore(100000,10000,0);
        Check(game.HasTool(1)&&game.BuyTool(6)&&game.BuyTool(7),"T2 starter pickaxe owned; T3 and T4 buy through existing shop");
        var excavator=game.expedition.vehicles.First(v=>v.kind==ForestVehicle.VehicleKind.Excavator);
        Check(excavator.Buy()&&excavator.Owned,"T5 vehicle ownership is purchased");
        int money=game.Money;Check(!game.BuyTool(6)&&!excavator.Buy()&&game.Money==money,"Duplicate purchases do not spend money");
        for(int i=13;i<20;i++)Check(!string.IsNullOrEmpty(ForestResourceInventory.Name((ForestResource)i))&&game.shop.SalePrice((ForestResource)i)>0,"Mineral "+i+" is registered and sellable");
        game.resources.Add(ForestResource.Coal,2);money=game.Money;
        int coalPrice=game.shop.SalePrice(ForestResource.Coal)*2;Check(game.shop.Sell(ForestResource.Coal,2)==coalPrice&&game.Money==money+coalPrice&&game.resources.Count(ForestResource.Coal)==0,"New minerals use fixed sale prices and consume inventory");
        Check(game.Repay(int.MaxValue)==0&&game.Debt==10000,"The shop cannot take repayments");
        game.Resume();
        var ledger=game.expedition.records.First(r=>r.index==-1);
        Visit(ledger);game.expedition.OpenLedger(ledger);
        Check(game.Repay(int.MaxValue)==10000&&game.Debt==0&&game.State==ForestGameSession.ScreenState.Settlement,
            "Repaying at the square ledger unlocks settlement without starting credits");
        // 2026-12-08: 구 셀 광산 면(cells)에 대한 드릴·굴착기 접촉 점검은 연속 복셀 광산으로 대체되어 제거(ForestFilmVerification이 굴착기 발굴을 확인).
        game.Resume();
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
