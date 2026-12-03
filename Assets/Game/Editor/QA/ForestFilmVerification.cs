using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ForestFilmVerification
{
    private static IEnumerator run;
    public static string Status{get;private set;}="idle";
    public static void Start(bool skip)
    {
        if(!EditorApplication.isPlaying||run!=null)throw new InvalidOperationException("Play, one run required");
        run=Film(skip);Status="running";EditorApplication.update+=Tick;
    }
    private static void Tick()
    {
        try{if(run.MoveNext())return;Status="complete";}
        catch(Exception e){Status="failed: "+e;Debug.LogException(e);}
        EditorApplication.update-=Tick;run=null;
    }
    private static IEnumerator Film(bool skip)
    {
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();game.StartGame();
        var mine=game.expedition.mine;var continuous=mine.continuousTerrain;var ex=game.expedition.vehicles.Single(v=>v.kind==ForestVehicle.VehicleKind.Excavator);
        var door=mine.route[mine.route.Length-1].position;
        var direction=Vector3.ProjectOnPlane(door-mine.route[mine.route.Length-3].position,Vector3.up).normalized;
        var facing=Quaternion.LookRotation(direction);
        // Leave soil in front of the bucket: the real bucket action must uncover it.
        var spot=door-direction*8f;
        continuous.terrain.Carve(spot+Vector3.up*1.4f,2.1f);
        continuous.terrain.PrepareLanding(spot);
        var state=ex.Capture();state.owned=true;state.position=spot+Vector3.up*.06f;state.rotation=facing;ex.Restore(state);
        game.player.ResetPosition(spot+facing*Vector3.left*1.6f,facing);game.view.CaptureCursor();Physics.SyncTransforms();
        if(!ex.TryMount())throw new InvalidOperationException("Cannot mount test excavator");
        if(continuous.SecretRoomExposed(ex.bucket.position,4f))throw new InvalidOperationException("Discovery started through unbroken soil");
        float digStart=Time.realtimeSinceStartup;
        while(!continuous.Busy)
        {
            game.view.CaptureCursor();ex.Dig();
            if(Time.realtimeSinceStartup-digStart>8)throw new InvalidOperationException("Bucket failed to uncover room; bucket="+ex.bucket.position+" door="+door);
            yield return null;
        }
        string folder=Path.Combine(Path.GetTempPath(),"forest-film-verification");Directory.CreateDirectory(folder);
        ForestMineCinematic.DebugCaptureFolder=folder+"/quake-"+(skip?"skip":"full");
        float began=Time.realtimeSinceStartup;bool requested=false,captured=false;
        var beforePosition=ex.transform.position;
        while(continuous.Busy)
        {
            if(Time.realtimeSinceStartup-began>180)throw new InvalidOperationException("Quake timeout");
            if(skip&&!requested&&Time.realtimeSinceStartup-began>1){ForestMineCinematic.RequestSkip();requested=true;}
            if(!captured&&Time.realtimeSinceStartup-began>2){ForestMineCinematic.DebugCapture("quake");captured=true;}
            yield return null;
        }
        game.view.CaptureCursor();
        if(!continuous.terrain.Excavated||ForestMineCinematic.Active||ForestContinuousMine.AnyBusy||ForestMineCinematic.Black!=0||!game.tool.viewCamera.enabled||!game.CanControl)
            throw new InvalidOperationException("Quake did not restore camera/input");
        if(Vector3.Distance(beforePosition,ex.transform.position)>.5f)throw new InvalidOperationException("Quake moved vehicle");
        if(!ex.TryDismount()||ForestVehicle.Mounted(game)!=null||!game.player.GetComponent<CharacterController>().enabled)
            throw new InvalidOperationException("Cannot dismount after collapse");
        ForestMineCinematic.DebugCapture("complete");ForestMineCinematic.DebugCaptureFolder=null;
        var saved=continuous.terrain.Capture();if(!continuous.terrain.CanRestore(saved))throw new InvalidOperationException("Collapse save invalid");
        File.WriteAllText(folder+"/quake-"+(skip?"skip":"full")+".txt","PASS bucket discovery, earthquake/collapse, camera/input, no vehicle teleport, dismount, save validation; elapsed="+(Time.realtimeSinceStartup-began).ToString("F2")+"s");
        game.ReturnToTitle();
    }
}
