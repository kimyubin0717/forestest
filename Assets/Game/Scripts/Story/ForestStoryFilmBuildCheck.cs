#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Opt-in executable smoke check. It uses a separate checkpoint and never touches normal world saves.
public sealed class ForestStoryFilmBuildCheck : MonoBehaviour
{
    private const string Output="C:/work/forest/Verification/StoryFilms20261130/Standalone";
    private readonly List<string> lines=new List<string>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-forest-film-qa")>=0)new GameObject("Film executable verification").AddComponent<ForestStoryFilmBuildCheck>();
    }
    private void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);lines.Add("PASS "+message);File.WriteAllLines(Output+"/checks.txt",lines);}
    private void Awake(){Application.logMessageReceived+=OnLog;}
    private void OnDestroy(){Application.logMessageReceived-=OnLog;}
    private void OnLog(string message,string stack,LogType type){if(type==LogType.Exception){Directory.CreateDirectory(Output);File.WriteAllText(Output+"/failure.txt",message+"\n"+stack);Application.Quit(1);}}
    private IEnumerator Start()
    {
        Application.runInBackground=true;Directory.CreateDirectory(Output);Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return null;yield return null;
        var g=FindFirstObjectByType<ForestGameSession>();
        typeof(ForestCheckpoint).GetField("verificationPath",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(g.checkpoint,Output+"/isolated-save.json");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-forest-film-resume")>=0){g.checkpoint.Refresh();string loadError;Check(g.checkpoint.HasSave&&g.checkpoint.Apply(g.checkpoint.Saved,out loadError)&&g.expedition.EndingASeen&&g.expedition.EndingBSeen&&!g.opening.IsFilm,"Restart loads both endings in same world without film");File.WriteAllText(Output+"/restart-complete.txt","PASS restart");Application.Quit();yield break;}
        Check(g!=null,"Gameplay scene loaded; quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
        foreach(string id in new[]{"Opening","EndingA","EndingB"})
        {
            if(id=="Opening")g.BeginNewStory();
            else
            {
                g.narrative.Clear();g.Resume();var r=g.expedition.records.First(x=>x.index==(id=="EndingA"?-1:3));
                g.player.ResetPosition(r.transform.position-r.transform.forward*1.4f+Vector3.up*.1f,r.transform.rotation);g.view.pitch=0;g.view.ApplyLookDelta(Vector2.zero);g.view.CaptureCursor();Physics.SyncTransforms();
                if(id=="EndingA"){g.wallet.Restore(0,0,0);g.expedition.OpenLedger(r);Check(g.expedition.Settle(),"Actual settlement and save enter A");}
                else {g.expedition.OpenRecord(3,true);Check(!g.expedition.EndingBSeen,"Finding and first page do not enter B");g.Resume();Check(!g.expedition.EndingBSeen,"Record close does not enter B");g.view.CaptureCursor();g.expedition.OpenRecord(3,true);Check(g.expedition.CompleteRecord(),"Record completion and save enter B");}
            }
            var f=g.opening;Check(f.IsFilm&&f.FilmId==id&&!g.CanControl,id+" Timeline starts with input blocked");
            f.ToggleFilmPause();double t=f.FilmTime;yield return new WaitForSecondsRealtime(.3f);Check(f.FilmTime==t,id+" pause holds camera timeline");f.ToggleFilmPause();
            f.AutoAdvance=true;float begun=Time.realtimeSinceStartup,total=0,worst=0;int frames=0;bool captured=false;
            while(f.IsFilm)
            {
                if(Time.realtimeSinceStartup-begun>100)throw new InvalidOperationException("Film timeout");
                total+=Time.unscaledDeltaTime;worst=Mathf.Max(worst,Time.unscaledDeltaTime);frames++;
                if(!captured&&f.FilmTime>(id=="EndingB"?12:5)){ScreenCapture.CaptureScreenshot(Output+"/"+id+".png");captured=true;}
                yield return null;
            }
            Check(g.view.enabled&&g.tool.viewCamera.enabled&&!f.Active,id+" normal completion restored view; elapsed="+(Time.realtimeSinceStartup-begun).ToString("F2")+" meanFrameMs="+(1000*total/frames).ToString("F2")+" worstMs="+(1000*worst).ToString("F2"));
            if(id=="Opening")Check(g.IsPlaying,"Opening returns to play");
            else {string error;Check(g.checkpoint.Apply(g.checkpoint.Saved,out error)&&g.IsPlaying&&!f.IsFilm,"Same saved world continues without replay "+error);}
        }
        Check(g.expedition.EndingASeen&&g.expedition.EndingBSeen,"Both ending flags persist together");
        g.narrative.Show("Replay",ForestScenario.Text.prologue);g.opening.Begin();yield return null;yield return new WaitForSecondsRealtime(.4f);g.opening.SkipFilm();g.opening.SkipFilm();Check(!g.opening.IsFilm&&g.IsPlaying,"Executable duplicate skip restores input");
        File.WriteAllText(Output+"/complete.txt","PASS Windows executable at 1920x1080; all three normal completions");Application.Quit();
    }
}
#endif
