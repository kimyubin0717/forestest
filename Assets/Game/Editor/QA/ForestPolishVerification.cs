using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class ForestPolishVerification
{
    private static IEnumerator running;
    private static ForestGameSession game;
    private static readonly List<string> lines=new List<string>();
    private static readonly List<object> addedGroups=new List<object>();
    private static EditorWindow gameWindow;
    private static int previousSize=-1;
    private const string Output="C:/work/forest/Verification/Polish20261130";
    public static string Status {get;private set;}="idle";
    public static void Start()
    {
        if(!EditorApplication.isPlaying||running!=null)throw new InvalidOperationException("Play required; one run only");
        Directory.CreateDirectory(Output);game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
        typeof(ForestCheckpoint).GetField("verificationPath",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game.checkpoint,Output+"/temporary-save.json");
        lines.Clear();running=Run();Status="running";EditorApplication.update+=Tick;
    }
    private static void Tick()
    {
        try{if(running.MoveNext())return;Status="complete";}
        catch(Exception e){Status="failed: "+e;lines.Add(Status);Debug.LogException(e);}
        EditorApplication.update-=Tick;running=null;
        for(int i=addedGroups.Count-1;i>=0;i--){var g=addedGroups[i];int count=(int)g.GetType().GetMethod("GetTotalCount").Invoke(g,null);g.GetType().GetMethod("RemoveCustomSize").Invoke(g,new object[]{count-1});}
        addedGroups.Clear();
        if(gameWindow!=null&&previousSize>=0)gameWindow.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(gameWindow,previousSize,null);
        previousSize=-1;File.WriteAllLines(Output+"/runtime-checks.txt",lines);
    }
    private static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);lines.Add("PASS "+message);}
    private static void Resolution(int width,int height)
    {
        var asm=typeof(Editor).Assembly;var sizes=asm.GetType("UnityEditor.GameViewSizes");
        var single=typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null,null);
        var groupType=asm.GetType("UnityEditor.GameViewSizeGroupType");var group=sizes.GetMethod("GetGroup").Invoke(single,new[]{Enum.Parse(groupType,"Standalone")});
        var sizeType=asm.GetType("UnityEditor.GameViewSizeType");var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),new[]{Enum.Parse(sizeType,"FixedResolution"),(object)width,height,"QA "+width+"x"+height});
        group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
        var window=EditorWindow.GetWindow(asm.GetType("UnityEditor.GameView"));window.Show();window.Focus();
        gameWindow=window;if(previousSize<0)previousSize=(int)window.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(window,null);
        addedGroups.Add(group);
        int index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
        window.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(window,index,null);
    }
    private static void Dialogue()
    {
        var npc=UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).First(n=>n.displayName.Contains("나루"));
        game.Resume();Vector3 spot=npc.transform.position-npc.transform.forward*2.4f;spot.y=npc.transform.position.y;
        game.player.ResetPosition(spot,Quaternion.LookRotation(npc.transform.position-spot));game.view.pitch=0;game.view.ApplyLookDelta(Vector2.zero);game.OpenDialogue(npc);
        Check(game.ActiveNpc==npc,"Representative Naru dialogue opened");
    }
    private static void Shop()
    {
        game.Resume();var merchant=UnityEngine.Object.FindObjectsByType<ForestMerchant>(FindObjectsSortMode.None).First();
        var spot=merchant.transform.position-merchant.transform.forward*2.4f;spot.y=merchant.transform.position.y;
        game.player.ResetPosition(spot,Quaternion.LookRotation(merchant.transform.position-spot));game.view.pitch=0;game.view.ApplyLookDelta(Vector2.zero);
        typeof(ForestGameSession).GetField("<ActiveMerchant>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(game,merchant);
        typeof(ForestGameSession).GetMethod("SetScreen",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(game,new object[]{ForestGameSession.ScreenState.Shop});
        var ui=UnityEngine.Object.FindFirstObjectByType<ForestShopUI>();typeof(ForestShopUI).GetField("buying",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(ui,true);
    }
    private static IEnumerator Run()
    {
        game.StartGame();game.view.CaptureCursor();
        float until=Time.realtimeSinceStartup+2;while(Time.realtimeSinceStartup<until)yield return null;
        Check(game.HasTool(0)&&game.HasTool(1)&&game.HasTool(2),"New game retains free axe, pickaxe, hoe");
        var main=game.expedition.mine.continuousTerrain;var field=main.terrain.Field;int protectedFloor=0;
        foreach(var point in game.expedition.mine.route)
        {var local=point.position-main.terrain.transform.position; if(field.ZoneDistance(local-Vector3.up*.25f)>=0)protectedFloor++;}
        Check(protectedFloor==game.expedition.mine.route.Length,"Manual digging protection below all "+protectedFloor+" route points");
        var snapshot=game.checkpoint.Capture("Polish verification");string error;
        Check(game.checkpoint.Apply(snapshot,out error),"Current checkpoint round trip: "+error);
        // Existing ending checks use an isolated save path; no live user save is overwritten.
        game.Resume();game.view.CaptureCursor();
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(960,540)})
        {
            Resolution(size.x,size.y);until=Time.realtimeSinceStartup+1;while(Time.realtimeSinceStartup<until)yield return null;
            foreach(string mode in new[]{"before","dialogue","choices","shop","inventory"})
            {
                if(mode=="before"){game.Resume();game.player.ResetPosition(new Vector3(0,1.2f,-12),Quaternion.identity);}
                if(mode=="dialogue")Dialogue();
                if(mode=="choices"){var q=ForestScenario.QuestText("B203");game.narrative.Show(q.title,q.Offer,q.choices);while(game.narrative.Page+1<game.narrative.Lines.Length)game.narrative.Next();}
                if(mode=="shop"){game.narrative.Clear();Shop();}
                if(mode=="inventory"){game.Resume();game.ToggleInventory();}
                until=Time.realtimeSinceStartup+2;while(Time.realtimeSinceStartup<until)yield return null;
                Check(Screen.width==size.x&&Screen.height==size.y,"Rendered "+mode+" at "+Screen.width+"x"+Screen.height);
                ScreenCapture.CaptureScreenshot(Output+"/"+mode+"-"+size.x+"x"+size.y+".png");
                yield return null;yield return null;
            }
        }
        game.narrative.Clear();game.ReturnToTitle();
    }
}
