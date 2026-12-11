using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public static class ForestResidentPlayVerification
{
    const string Key="Forest.Residents.Verifying";
    static readonly List<string> checks=new List<string>();
    static ForestGameSession game;
    static ForestResidentWander[] residents;
    static Quaternion[] legRest;
    static bool[] animated;
    static int stage,previous=-1,frames;
    static float started;
    static Vector3 stopped;
    [Serializable] class Report { public bool success;public string error;public string[] checks;public float[] distances; }
    static ForestResidentPlayVerification(){EditorApplication.update+=Tick;}
    public static void Begin()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Start in edit mode");stage=frames=0;previous=-1;checks.Clear();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);checks.Add(message);}
    static void Visit(ForestNpc npc)
    {
        // 돌아다니던 주민이 벽 옆에 서면 한쪽 방향은 막힐 수 있다. 실제 플레이어처럼 네 방향 중 열린 쪽에서 접근한다.
        bool focused=false;
        foreach(var dir in new[]{Vector3.back,Vector3.forward,Vector3.left,Vector3.right})
        {
            game.Resume();game.player.ResetPosition(npc.transform.position+dir*2.4f,Quaternion.LookRotation(-dir));game.view.pitch=12;game.view.ApplyLookDelta(Vector2.zero);Physics.SyncTransforms();
            if(ForestNpc.Focused(game)==npc){focused=true;break;}
        }
        Check(focused,"Moving resident can be focused: "+npc.displayName);game.OpenDialogue(npc);Check(game.ActiveNpc==npc,"Resident dialogue opens: "+npc.displayName);
    }
    static void Finish(Exception error)
    {
        File.WriteAllText(ForestResidentSetup.Source+"/resident-play-verification.json",JsonUtility.ToJson(new Report{success=error==null,error=error?.ToString(),checks=checks.ToArray(),distances=residents?.Select(r=>r.DistanceWalked).ToArray()},true));SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying||EditorApplication.isCompiling)return;
        Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();if(previous==Time.frameCount)return;previous=Time.frameCount;
        try
        {
            if(stage==0)
            {
                if(++frames<20)return;game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();game.player.enabled=false;game.view.enabled=false;game.tool.enabled=false;game.StartGame();game.player.ResetPosition(new Vector3(-55,1.1f,-110),Quaternion.identity);
                residents=UnityEngine.Object.FindObjectsByType<ForestResidentWander>(FindObjectsSortMode.InstanceID);Check(residents.Length==14,"Fourteen resident wander components run");
                Check(UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).Length==14,"Exactly fourteen scene NPCs");Check(game.story.chapters.Select(c=>c.resident).Distinct().Count()==3,"Three distinct original story residents retained");
                Check(game.trees.Length==272,"All harvest targets retained");
                foreach(var r in residents)
                {
                    Check(r.visual!=null&&r.leftLeg!=null&&r.rightLeg!=null&&r.leftArm!=null&&r.rightArm!=null,"Walking pivots connected: "+r.name);
                    Check(r.GetComponent<CharacterController>().enabled,"Body collision enabled: "+r.name);
                    Check(r.visual.GetComponentsInChildren<Renderer>().All(x=>x.sharedMaterials.All(m=>m!=null&&m.shader.isSupported)),"Resident materials supported: "+r.name);
                    var renderers=r.visual.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    Check(bounds.size.y>2&&bounds.size.y<3.8f,"Resident model stands upright: "+r.name);
                    var head=r.visual.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith("_HeadPivot"));
                    Check(r.transform.InverseTransformPoint(head.position).y>1.6f,"Imported head pivot is above body: "+r.name);
                }
                legRest=residents.Select(r=>r.leftLeg.localRotation).ToArray();animated=new bool[14];started=Time.time;stage++;return;
            }
            if(stage==1)
            {
                for(int i=0;i<residents.Length;i++)
                {
                    var r=residents[i];if(Quaternion.Angle(legRest[i],r.leftLeg.localRotation)>2)animated[i]=true;
                    var d=r.transform.position-r.home;d.y=0;Check(d.magnitude<=r.roamRadius+.18f,"Resident remains in local area: "+r.name);
                    Check(r.transform.position.y>.75f&&r.transform.position.y<1.4f,"Resident stays on village ground: "+r.name);
                }
                // Per-frame bounds are checked continuously; keep the report concise.
                checks.RemoveRange(checks.Count-residents.Length*2,residents.Length*2);
                if(Time.time-started<12)return;
                for(int i=0;i<14;i++){Check(residents[i].DistanceWalked>.3f,"Resident actually walked: "+residents[i].name);Check(animated[i],"Leg animation moves: "+residents[i].name);}
                var near=residents[4];game.player.ResetPosition(near.transform.position+Vector3.back*2.4f,Quaternion.identity);stopped=near.transform.position;started=Time.time;stage++;return;
            }
            if(stage==2)
            {
                if(Time.time-started<1.2f)return;Check(Vector3.Distance(stopped,residents[4].transform.position)<.04f,"Nearby resident waits for player instead of walking away");
                foreach(var r in residents)Visit(r.GetComponent<ForestNpc>());
                var npc=residents[4].GetComponent<ForestNpc>();Visit(npc);stopped=npc.transform.position;started=Time.time;stage++;return;
            }
            if(stage==3)
            {
                if(Time.time-started<1)return;Check(Vector3.Distance(stopped,game.ActiveNpc.transform.position)<.005f,"Talking resident stays still");
                var extra=residents.First(r=>!game.story.chapters.Any(c=>c.resident==r.GetComponent<ForestNpc>())).GetComponent<ForestNpc>();Visit(extra);int step=game.story.Step;game.NextDialogue();Check(game.DialogueLine==1&&game.story.Step==step,"Extra resident greeting advances without changing quests");
                foreach(var chapter in game.story.chapters)
                {
                    Visit(chapter.resident);Check(!chapter.resident.checkpoint&&chapter.resident.respawnPoint!=null,"Residents no longer save; legacy arrival points retained");
                }
                var data=game.checkpoint.Capture("Resident checkpoint",game.story.chapters[0].resident.respawnPoint);Check(ForestCheckpoint.Validate(data),"Checkpoint still validates after adding residents");
                string path=ForestResidentSetup.Source+"/checkpoint-self-test.json";Check(ForestCheckpoint.TryWrite(path,data,out string error),"Checkpoint file writes: "+error);Check(ForestCheckpoint.TryRead(path,out var read,out error),"Checkpoint file reads: "+error);
                Check(game.checkpoint.Apply(read,out error),"Checkpoint progress restores with wandering NPCs: "+error);
                game.player.ResetPosition(new Vector3(-55,1.1f,-110),Quaternion.identity);game.Pause();stopped=residents[0].transform.position;started=Time.time;stage++;return;
            }
            if(stage==4)
            {
                if(Time.time-started<.6f)return;Check(Vector3.Distance(stopped,residents[0].transform.position)<.005f,"Pause stops resident wandering");Finish(null);
            }
        }
        catch(Exception e){Finish(e);}
    }
}
