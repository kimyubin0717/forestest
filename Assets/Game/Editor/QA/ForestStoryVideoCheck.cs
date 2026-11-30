using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

public static class ForestStoryVideoCheck
{
    public static string Status{get;private set;}="idle";
    private static IEnumerator routine;
    private static GameObject root;
    private static RenderTexture texture;
    private static string error;
    public static void Start()
    {
        if(routine!=null)throw new InvalidOperationException("One decoder check at a time");
        Status="running";routine=Verify();EditorApplication.update+=Tick;
    }
    private static void Tick()
    {
        try{if(routine.MoveNext())return;Status="complete";}
        catch(Exception e){Status="failed: "+e;Debug.LogException(e);}
        finally{if(Status!="running"){EditorApplication.update-=Tick;routine=null;if(root!=null)UnityEngine.Object.DestroyImmediate(root);if(texture!=null){texture.Release();UnityEngine.Object.DestroyImmediate(texture);}}}
    }
    private static IEnumerator Verify()
    {
        var report=new System.Collections.Generic.List<string>();
        string dir=ForestStoryFilmVerification.Output;
        root=new GameObject("Temporary MP4 decoder verification");root.hideFlags=HideFlags.HideAndDontSave;
        var player=root.AddComponent<VideoPlayer>();player.playOnAwake=false;player.audioOutputMode=VideoAudioOutputMode.None;
        player.renderMode=VideoRenderMode.RenderTexture;texture=new RenderTexture(1920,1080,0);texture.Create();player.targetTexture=texture;
        player.errorReceived+=(p,message)=>error=message;
        foreach(string id in new[]{"Opening","EndingA","EndingB"})
        {
            error=null;player.url=Path.Combine(dir,id+".mp4");player.Prepare();double deadline=EditorApplication.timeSinceStartup+15;
            while(!player.isPrepared){if(error!=null||EditorApplication.timeSinceStartup>deadline)throw new InvalidOperationException(error??"Prepare timeout");yield return null;}
            if(player.width!=1920||player.height!=1080||Math.Abs(player.frameRate-30)>.1||player.audioTrackCount<1)throw new InvalidOperationException("Unexpected media metadata for "+id);
            report.Add(id+": "+player.width+"x"+player.height+" fps="+player.frameRate+" frames="+player.frameCount+" seconds="+player.length.ToString("F3")+" audioTracks="+player.audioTrackCount+" channels="+player.GetAudioChannelCount(0)+" frequency="+player.GetAudioSampleRate(0));
            foreach(double at in new[]{1.0,player.length*.5,player.length-1})
            {
                bool ready=false;VideoPlayer.EventHandler sought=p=>ready=true;player.seekCompleted+=sought;player.time=at;player.Play();deadline=EditorApplication.timeSinceStartup+10;
                while(!ready||player.frame<0){if(error!=null||EditorApplication.timeSinceStartup>deadline)throw new InvalidOperationException(error??"Decode timeout");yield return null;}
                yield return null;yield return null;player.Pause();player.seekCompleted-=sought;
                var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);var old=RenderTexture.active;RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();RenderTexture.active=old;
                File.WriteAllBytes(Path.Combine(dir,id+"-decoded-"+Math.Round(at)+".png"),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
                report.Add("PASS "+id+" decoded at "+at.ToString("F2")+"s");
            }
            player.Stop();
        }
        File.WriteAllLines(Path.Combine(dir,"video-decode.txt"),report);
    }
}
