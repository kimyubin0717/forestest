using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

public static class ForestStoryFilmVerification
{
    public const string Output="C:/work/forest/Verification/StoryFilms20261130";
    public static string Status {get;private set;}="idle";
    private static IEnumerator run;
    private static RecorderController recorder;
    private static readonly List<string> checks=new List<string>();
    public static void Start(bool movies=false,string[] ids=null)
    {
        if(!EditorApplication.isPlaying||run!=null)throw new InvalidOperationException("One Play verification required");
        Directory.CreateDirectory(Output);checks.Clear();Status="running";run=Verify(movies,ids);EditorApplication.update+=Tick;
    }
    public static void Stop()
    {
        recorder?.StopRecording();recorder=null;run=null;EditorApplication.update-=Tick;
    }
    private static void Tick()
    {
        try {if(run.MoveNext())return;Status="complete";}catch(Exception e){Status="failed: "+e;Debug.LogException(e);}
        finally {if(Status!="running"){File.WriteAllLines(Output+"/checks.txt",checks);Stop();}}
    }
    private static void Check(bool ok,string text){if(!ok)throw new InvalidOperationException(text);checks.Add("PASS "+text);}
    private static IEnumerator Wait(float seconds){float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)yield return null;}
    private static void Visit(ForestGameSession g,ForestRecord r)
    {
        g.narrative.Clear();g.Resume();var point=r.transform.position-r.transform.forward*1.4f+Vector3.up*.6f;
        if(r.index==3)g.expedition.mine.continuousTerrain.terrain.PrepareLanding(point);
        g.player.ResetPosition(point,r.transform.rotation);
        g.view.pitch=0;g.view.ApplyLookDelta(Vector2.zero);g.view.CaptureCursor();Physics.SyncTransforms();
    }
    private static void Begin(ForestGameSession g,string id)
    {
        if(id=="Opening"){g.BeginNewStory();return;}
        if(id=="EndingA")
        {
            g.wallet.Restore(0,0,0);var r=g.expedition.records.First(x=>x.index==-1);Visit(g,r);g.expedition.OpenLedger(r);Check(g.expedition.Settle(),"Explicit ledger settlement starts A");
        }
        else
        {
            // Represent the last ten metres already dug to reach the room; do not excavate the full mine.
            var terrain=g.expedition.mine.continuousTerrain.terrain;
            for(float z=160;z<=170;z+=2)terrain.Carve(new Vector3(0,-42.4f+(z-160)*.18f,z),2.1f);
            var r=g.expedition.records.First(x=>x.index==3);Visit(g,r);g.expedition.OpenRecord(3,true);g.Resume();
            Check(!g.expedition.EndingBSeen,"Closing record early does not start B");
            Visit(g,r);g.expedition.OpenRecord(3,true);Check(g.expedition.CompleteRecord(),"Final record completion starts B");
        }
    }
    private static IEnumerator Verify(bool movies,string[] ids)
    {
        var g=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
        typeof(ForestCheckpoint).GetField("verificationPath",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(g.checkpoint,Output+"/film-save.json");
        typeof(ForestPolishVerification).GetMethod("Resolution",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{1920,1080});
        if(ids!=null)g.StartGame();
        foreach(string id in ids??new[]{"Opening","EndingA","EndingB"})
        {
            Begin(g,id);var f=g.opening;
            Check(f.IsFilm&&f.FilmId==id&&!g.CanControl,id+" has a live Timeline and blocks work input");
            var body=g.player.transform.rotation;var eyeParent=g.tool.viewCamera.transform.parent;
            f.ToggleFilmPause();double paused=f.FilmTime;var wait=Wait(.3f);while(wait.MoveNext())yield return null;
            Check(f.FilmTime==paused,id+" pause holds time");f.ToggleFilmPause();
            float[] times=id=="Opening"?new[]{1f,5f,11f,31f}:id=="EndingA"?new[]{1f,7f,12f,17f,22f,34f,40f}:new[]{1f,5f,12f,18f,24f,28f};
            f.CaptureMode=true;
            foreach(float at in times)
            {
                f.SeekFilm(at);wait=Wait(.15f);while(wait.MoveNext())yield return null;
                ScreenCapture.CaptureScreenshot(Output+"/"+id+"-"+at.ToString("00")+".png");yield return null;yield return null;
                Check(g.tool.viewCamera.transform.position.y>-80&&g.tool.viewCamera.enabled,id+" shot "+at+" renders");
            }
            f.CaptureMode=false;f.SkipFilm();f.SkipFilm();yield return null;
            Check(!f.IsFilm&&!f.Active&&g.view.enabled&&g.tool.viewCamera.transform.parent==eyeParent&&Quaternion.Angle(body,g.player.transform.rotation)<.01f,id+" skip restores camera and look state exactly once");
            if(id=="Opening")Check(g.IsPlaying&&g.quests.NeedsControlsHelp,"Opening returns to home objective and controls prompt");
            else
            {
                Check(g.State==ForestGameSession.ScreenState.Success,"Ending continues through existing result screen");
                string error;Check(g.checkpoint.Apply(g.checkpoint.Saved,out error)&&g.IsPlaying&&!f.IsFilm,"Saved ending continues same world without replay: "+error);
            }
            if(movies)
            {
                // Rewatch bypasses triggers and grants nothing; no reset, payment or quest completion here.
                if(id=="Opening"){g.narrative.Show("아직 이름 없는 자리",ForestScenario.Text.prologue);f.Begin();}
                else {Visit(g,g.expedition.records.First(r=>r.index==(id=="EndingB"?3:-1)));typeof(ForestExpedition).GetProperty("ActiveEnding").SetValue(g.expedition,id=="EndingB"?"B":"A",null);g.ShowSuccess();}
                f.AutoAdvance=true;f.CaptureMode=true;f.SeekFilm(0);
                BeginRecorder(id);double duration=f.FilmDuration;float timeout=Time.realtimeSinceStartup+180;
                while(f.IsFilm){if(Time.realtimeSinceStartup>timeout)throw new InvalidOperationException("Recording timeout");yield return null;}
                recorder.StopRecording();recorder=null;
                Check(File.Exists(Output+"/"+id+".mp4"),id+" MP4 exported from same Timeline, nominal="+duration.ToString("F2")+"s");
                wait=Wait(.2f);while(wait.MoveNext())yield return null;
            }
        }
        g.narrative.Clear();g.ReturnToTitle();
    }
    private static void BeginRecorder(string id)
    {
        var controller=ScriptableObject.CreateInstance<RecorderControllerSettings>();controller.FrameRate=30;controller.SetRecordModeToManual();
        var movie=ScriptableObject.CreateInstance<MovieRecorderSettings>();movie.name=id;movie.Enabled=true;
        movie.EncoderSettings=new CoreEncoderSettings{Codec=CoreEncoderSettings.OutputCodec.MP4,EncodingQuality=CoreEncoderSettings.VideoEncodingQuality.High};
        movie.ImageInputSettings=new GameViewInputSettings{OutputWidth=1920,OutputHeight=1080};movie.CaptureAlpha=false;movie.CaptureAudio=true;movie.OutputFile=Output+"/"+id;
        controller.AddRecorderSettings(movie);recorder=new RecorderController(controller);recorder.PrepareRecording();recorder.StartRecording();
    }
}
