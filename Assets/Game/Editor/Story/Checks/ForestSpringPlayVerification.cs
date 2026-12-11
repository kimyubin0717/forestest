using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public static class ForestSpringPlayVerification
{
    const string Key="Forest.Spring.Verifying";
    static ForestGameSession game;
    static int frames,stage,stroke=30000,previous=-1;
    static readonly List<string> checks=new List<string>();
    [Serializable] class Report { public bool success; public string error; public string[] checks; }
    static ForestSpringPlayVerification(){EditorApplication.update+=Tick;}
    public static void Begin()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Edit mode required");
        frames=stage=0;previous=-1;checks.Clear();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
    }
    static void Check(bool pass,string label){if(!pass)throw new Exception(label);checks.Add(label);}
    static void Finish(Exception error)
    {
        File.WriteAllText(ForestSpringVillageSetup.Source+"/play-verification.json",JsonUtility.ToJson(new Report{success=error==null,error=error?.ToString(),checks=checks.ToArray()},true));
        SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;
    }
    static void Visit(ForestNpc npc)
    {
        // 돌아다니는 주민은 벽 옆에 설 수 있으므로 네 방향 중 열린 쪽에서 접근한다.
        foreach(var dir in new[]{Vector3.back,Vector3.forward,Vector3.left,Vector3.right})
        {
            game.Resume();game.player.ResetPosition(npc.transform.position+dir*2.4f,Quaternion.LookRotation(-dir));game.view.pitch=12;game.view.ApplyLookDelta(Vector2.zero);Physics.SyncTransforms();
            if(ForestNpc.Focused(game)==npc)break;
        }
        Check(npc.CanInteract(game),"Resident reachable: "+npc.displayName);
        Check(ForestNpc.Focused(game)==npc,"Resident can be focused by actual camera ray: "+npc.displayName);
        game.OpenDialogue(npc);Check(game.ActiveNpc==npc,"Dialogue opens: "+npc.displayName);
    }
    static void Walk(Vector2 a,Vector2 b)
    {
        RaycastHit hit;Check(Physics.Raycast(new Vector3(a.x,game.player.transform.position.y+game.player.GetComponent<CharacterController>().height,a.y),Vector3.down,out hit,140),"Route start has floor: "+a);
        game.player.ResetPosition(hit.point+Vector3.up*.12f,Quaternion.identity);var controller=game.player.GetComponent<CharacterController>();Physics.SyncTransforms();int n=0;
        while(Vector2.Distance(new Vector2(game.player.transform.position.x,game.player.transform.position.z),b)>.2f)
        {
            var d=new Vector3(b.x,game.player.transform.position.y,b.y)-game.player.transform.position;
            controller.Move(Vector3.ClampMagnitude(d,.18f)+Vector3.down*.1f);
            if(++n>2400)throw new Exception("Route blocked at "+game.player.transform.position+" toward "+b);
            if(game.player.transform.position.y < -3)throw new Exception("Player fell through world");
        }
        Check(true,"Player controller traverses "+a+" to "+b);
    }
    static void Harvest(ForestWorkTree w,int slot)
    {
        game.Resume();game.inventory.SelectSlot(slot);int before=game.resources.Count(w.GetComponent<ForestResourceYield>().item);
        Check(w.CanUseSelectedTool,"Correct tool works: "+w.name);Check(w.workCollider.enabled,"Harvest target collider enabled");
        int needed=w.requiredHits;for(int i=0;i<needed;i++)Check(w.TryHit(++stroke),"Valid tool stroke: "+w.name+" "+i);
        Check(w.Completed,"Harvest completes: "+w.name);
        foreach(var drop in UnityEngine.Object.FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None).Where(x=>x.game==game).ToArray())drop.TryCollect();
        Check(game.resources.Count(w.GetComponent<ForestResourceYield>().item)>before,"Harvest drops collect into existing inventory");
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying||EditorApplication.isCompiling)return;
        Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();if(previous==Time.frameCount)return;previous=Time.frameCount;if(++frames<15)return;frames=0;
        try
        {
            if(stage==0)
            {
                game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();Check(game!=null&&game.story!=null,"Story session connected");
                game.player.enabled=false;game.view.enabled=false;game.tool.enabled=false;game.StartGame();
                // MINEFIX-01: 삽은 곡괭이로 통합되어 새 이야기는 도끼·곡괭이·괭이로 시작한다.
                Check(game.IsPlaying&&game.HasTool(0)&&game.HasTool(1)&&game.HasTool(2)&&!game.HasTool(4),"New story starts with axe, pickaxe and hoe");
                Check(!game.HasTool(3),"Hammer remains purchasable");
                Check(game.trees.Length==272&&game.zones.Length==5&&game.zones.Count(z=>z!=null&&z.name=="Free Mining Region")==1,"Three work districts, central village and the free mining region (2026-11-15)");
                Check(!UnityEngine.Object.FindObjectsByType<ForestWorkTree>(FindObjectsSortMode.None).Any(x=>x.kind==ForestWorkTree.WorkKind.Carpentry||x.kind==ForestWorkTree.WorkKind.Digging),"No construction/excavation interaction remains");
                Check(UnityEngine.Object.FindObjectsByType<ForestMerchant>(FindObjectsSortMode.None).Length>0,"Merchant remains for equipment and repayment");
                Check(game.checkpoint.SavePath.EndsWith(game.expedition!=null?"forest-spring-story-v2.json":"forest-spring-story-v1.json"),"Legacy checkpoint remains separate from expanded saves");stage++;return;
            }
            if(stage==1)
            {
                // 남쪽 길은 이전된 플레이어 집 현관에서 끝난다(그 남쪽은 외곽 경계). 현관 앞 길까지 걸어간다.
                Walk(new Vector2(0,-19),new Vector2(0,-94));Walk(new Vector2(-7,0),new Vector2(-150,0));Walk(new Vector2(7,0),new Vector2(150,0));
                Walk(new Vector2(0,8),new Vector2(0,153));Walk(new Vector2(0,153),new Vector2(0,191));stage++;return;
            }
            if(stage==2)
            {
                var story=game.story;var npc=story.Current.resident;
                Check(!story.Act(npc),"Quest cannot be accepted remotely outside dialogue");Visit(npc);
                Check(!story.Act(story.chapters[1].resident),"Wrong resident cannot advance story");
                Check(story.Act(npc)&&story.Accepted&&story.Step==0,"First story quest can be accepted");
                Check(!story.Act(npc)&&story.Step==0,"Insufficient resources cannot complete quest");
                var save=game.checkpoint.Capture("Quest acceptance test");Check(ForestCheckpoint.Validate(save)&&save.storyAccepted,"Accepted quest included in checkpoint");
                string path=ForestSpringVillageSetup.Source+"/checkpoint-self-test.json";
                Check(ForestCheckpoint.TryWrite(path,save,out string error),"Checkpoint writes atomically: "+error);
                Check(ForestCheckpoint.TryRead(path,out var read,out error),"Checkpoint reads from disk: "+error);
                game.StartGame();Check(game.checkpoint.Apply(read,out error)&&story.Accepted&&story.Step==0,"Accepted quest restores after reset: "+error);
                var invalid=game.checkpoint.Capture("Invalid quest test");invalid.storyStep=100;int count=game.resources.Count(ForestResource.Wood);
                Check(!game.checkpoint.Apply(invalid,out error)&&story.Accepted&&game.resources.Count(ForestResource.Wood)==count,"Invalid quest save rejected before changing run");
                stage++;return;
            }
            if(stage==3)
            {
                var story=game.story;var chapter=story.Current;
                foreach(var tree in game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Tree).Take(2))Harvest(tree,0);
                Check(game.resources.Count(ForestResource.Wood)>=chapter.amount,"Forest yields enough wood for first request");
                game.resources.Add(ForestResource.Wood,1);int before=game.resources.Count(ForestResource.Wood);Visit(chapter.resident);
                Check(story.Act(chapter.resident)&&story.Step==1&&!story.Accepted,"Wood delivery unlocks the next resident");
                Check(game.resources.Count(ForestResource.Wood)==before-chapter.amount,"Delivery consumes exact requested amount");
                Check(!story.Act(chapter.resident)&&story.Step==1,"Completed resident cannot consume twice");
                chapter=story.Current;Visit(chapter.resident);Check(story.Act(chapter.resident),"Mining story quest accepted");
                game.GrantTool(1); // Fixture supplies the purchased tool; shop transactions have their own scoped check.
                foreach(var ore in game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Ore).Take(2))Harvest(ore,1);
                Visit(chapter.resident);Check(story.Act(chapter.resident)&&story.Step==2,"Mine stone delivery advances story");
                var save=game.checkpoint.Capture("Completed chapters test");game.StartGame();Check(game.checkpoint.Apply(save,out string error)&&story.Step==2&&!story.Accepted,"Completed chapters persist without duplicate delivery: "+error);
                stage++;return;
            }
            if(stage==4)
            {
                var story=game.story;var chapter=story.Current;Visit(chapter.resident);Check(story.Act(chapter.resident),"Farm story quest accepted");
                foreach(var carrot in game.trees.Where(x=>x.GetComponent<ForestCropWork>()!=null&&x.GetComponent<ForestResourceYield>().item==ForestResource.Carrot))
                {if(game.resources.Count(ForestResource.Carrot)>=chapter.amount)break;Harvest(carrot,2);}
                Check(game.resources.Count(ForestResource.Carrot)>=chapter.amount,"Farm yields enough carrots for the festival");
                Visit(chapter.resident);Check(story.Act(chapter.resident)&&story.Complete,"Final farm delivery completes festival");
                // 완료 시 '함께 만드는 식탁' 이야기 화면이 먼저 뜬다 → 닫으면 엔딩 없이 플레이로 돌아온다.
                game.narrative.Finish();if(game.State!=ForestGameSession.ScreenState.Playing)game.Resume();
                Check(game.State==ForestGameSession.ScreenState.Playing&&!(game.expedition!=null&&(game.expedition.EndingASeen||game.expedition.EndingBSeen)),"Festival story returns to play without ending");
                Check(!story.Act(chapter.resident),"Ending cannot be claimed twice");
                var save=game.checkpoint.Capture("Ending test");game.StartGame();Check(game.checkpoint.Apply(save,out string error)&&story.Complete&&game.State==ForestGameSession.ScreenState.Playing,"Completed festival restores without automatic ending: "+error);
                game.StartGame();Check(story.Step==0&&!story.Accepted&&game.resources.Count(ForestResource.Wood)==0,"New game clears quest and resource progress");
                Finish(null);
            }
        }
        catch(Exception e){Finish(e);}
    }
}
