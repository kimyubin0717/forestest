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
        int at=Math.Min(17,mine.route.Length-2);var facing=Quaternion.LookRotation(Vector3.ProjectOnPlane(mine.route[at+1].position-mine.route[at].position,Vector3.up));
        var spot=mine.route[at].position+Vector3.up*.05f;continuous.terrain.PrepareLanding(spot);
        var state=ex.Capture();state.owned=true;state.position=spot;state.rotation=facing;ex.Restore(state);
        game.player.ResetPosition(spot+facing*Vector3.left*1.6f,facing);game.view.CaptureCursor();Physics.SyncTransforms();
        if(!ex.TryMount()||!continuous.TryAutoExcavate())throw new InvalidOperationException("Film cannot start from mounted excavator");
        string folder=Path.Combine(Path.GetTempPath(),"forest-film-verification");Directory.CreateDirectory(folder);
        ForestMineCinematic.DebugCaptureFolder=folder+"/film-"+(skip?"skip":"full");
        float began=Time.realtimeSinceStartup;bool requested=false;
        while(continuous.Busy)
        {
            if(Time.realtimeSinceStartup-began>120)throw new InvalidOperationException("Film timeout");
            if(skip&&!requested&&Time.realtimeSinceStartup-began>2){ForestMineCinematic.RequestSkip();requested=true;}
            yield return null;
        }
        game.view.CaptureCursor();
        if(!continuous.terrain.Excavated||ForestMineCinematic.Active||ForestContinuousMine.AnyBusy||ForestMineCinematic.Black!=0||!game.tool.viewCamera.enabled||!game.CanControl)
            throw new InvalidOperationException("Film did not restore ground/camera/input");
        if(!ex.TryDismount()||ForestVehicle.Mounted(game)!=null||!game.player.GetComponent<CharacterController>().enabled)
            throw new InvalidOperationException("Cannot dismount after excavation");
        ForestMineCinematic.DebugCaptureFolder=null;
        File.WriteAllText(folder+"/film-"+(skip?"skip":"full")+".txt","PASS excavated, film ended, camera enabled, black cleared, control restored, dismount succeeded; elapsed="+(Time.realtimeSinceStartup-began).ToString("F2")+"s");
        game.ReturnToTitle();
    }
}
