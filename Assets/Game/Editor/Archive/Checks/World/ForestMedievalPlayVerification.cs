using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ForestMedievalPlayVerification
{
    const string Armed="Forest.Medieval.PlayVerification";
    const string ReportPath="C:/Users/pkt10/Documents/Codex3D/Models/MedievalDistricts20261103/play-verification.json";
    static int stage,frames,stroke,previousFrame=-1;
    static ForestGameSession game;
    static List<string> checks=new List<string>();
    [Serializable] class Report{public bool success;public string error;public string[] checks;}
    static ForestMedievalPlayVerification(){EditorApplication.update+=Tick;}
    public static void Begin(){if(Application.isPlaying)throw new InvalidOperationException("Edit mode required");stage=frames=0;previousFrame=-1;stroke=9000;checks.Clear();EditorApplication.isPaused=false;EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();SessionState.SetBool(Armed,true);EditorApplication.isPlaying=true;}
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks.Add(label);}
    static void Finish(string error){File.WriteAllText(ReportPath,JsonUtility.ToJson(new Report{success=error==null,error=error,checks=checks.ToArray()},true));SessionState.SetBool(Armed,false);EditorApplication.isPlaying=false;}
    static void Walk(params Vector2[] route)
    {
        RaycastHit hit;Check(Physics.Raycast(new Vector3(route[0].x,100,route[0].y),Vector3.down,out hit,120,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Route start has ground "+route[0]);
        game.tool.SetEquipped(false);game.player.ResetPosition(hit.point+Vector3.up*.12f,Quaternion.identity);var controller=game.player.GetComponent<CharacterController>();Physics.SyncTransforms();int moves=0;
        for(int i=1;i<route.Length;i++)
        {
            int count=0;while(Vector2.Distance(new Vector2(game.player.transform.position.x,game.player.transform.position.z),route[i])>.18f)
            {
                var delta=new Vector3(route[i].x,game.player.transform.position.y,route[i].y)-game.player.transform.position;
                controller.Move(Vector3.ClampMagnitude(delta,.14f)+Vector3.down*.10f);moves++;
                if(++count>1600)throw new Exception("Blocked route at "+game.player.transform.position+" toward "+route[i]);
                if(game.player.transform.position.y < -5)throw new Exception("Fell through district ground");
            }
        }
        Check(true,"Actual player controller traverses "+route.Last()+" in "+moves+" moves");
    }
    static void HitToStage(ForestWorkTree target,int slot)
    {
        game.GrantTool(slot);Check(target.gameObject.activeInHierarchy&&target.enabled&&target.workCollider.enabled,"Work target and collider are active: "+target.name);Check(target.CanUseSelectedTool,"Correct tool can work "+target.name);
        for(int i=0;i<target.requiredHits;i++)Check(target.TryHit(++stroke),"Accepted work hit "+target.name+" "+i);
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Armed,false)||!Application.isPlaying||EditorApplication.isCompiling)return;
        Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();if(previousFrame==Time.frameCount)return;previousFrame=Time.frameCount;if(++frames<20)return;frames=0;
        try
        {
            if(stage==0)
            {
                game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();Check(game!=null,"Runtime game session exists");game.player.enabled=false;game.view.enabled=false;game.tool.enabled=false;game.StartGame();
                Check(GameObject.Find("Home and World Details")==null&&GameObject.Find("Map and Village 600m")==null,"Old village and previous visual root are absent");
                Check(game.zones.Length==6&&game.trees.Length==272,"Six districts retain all 272 work targets");Check(ForestComponentSetup.ValidateScene(game.gameObject.scene)=="OK","Scene component connections valid at runtime");stage++;return;
            }
            if(stage==1)
            {
                Walk(new Vector2(-75,62),new Vector2(-64,70),new Vector2(-58,78),new Vector2(90,78),new Vector2(125,130),new Vector2(135,175),new Vector2(150,195),new Vector2(215,215),new Vector2(215,235));
                Walk(new Vector2(-75,62),new Vector2(-75,6),new Vector2(-75,-50));
                Walk(new Vector2(-75,-50),new Vector2(-75,-10),new Vector2(-20,-66),new Vector2(90,-65),new Vector2(165,-45),new Vector2(235,-25));stage++;return;
            }
            if(stage==2)
            {
                var ore=game.trees.First(w=>w.kind==ForestWorkTree.WorkKind.Ore);game.GrantTool(1);Check(!ore.CanUseSelectedTool,"Mining is locked until entrance preparation");
                HitToStage(ore.prerequisite,4);Check(ore.prerequisite.Prepared,"Shovel clears the mine entrance");
                HitToStage(ore,1);Check(ore.Completed&&!ore.workCollider.enabled,"Pickaxe completes mining and clears its work collider");
                var farm=game.trees.First(w=>w.GetComponent<ForestFarmWork>()!=null);game.GrantTool(2);Check(!farm.CanUseSelectedTool,"Hoe cannot cultivate unprepared field");
                HitToStage(farm,4);Check(farm.Prepared&&!farm.Completed,"Shovel prepares a large field without prematurely completing it");
                Check(farm.workCollider.bounds.size.y<.6f,"Prepared field has a shallow physical work surface");HitToStage(farm,2);Check(farm.Completed&&farm.finishedVisual.activeInHierarchy,"Hoe produces cultivated ridges");
                var crop=game.trees.First(w=>w.GetComponent<ForestCropWork>()!=null);HitToStage(crop,2);Check(crop.Completed,"Hoe harvests a real crop target");
                var build=game.trees.First(w=>w.kind==ForestWorkTree.WorkKind.Carpentry);game.GrantTool(3);Check(!build.CanUseSelectedTool,"Construction is locked until foundation preparation");
                HitToStage(build.prerequisite,4);Check(build.prerequisite.Prepared&&build.gameObject.activeInHierarchy,"Shovel reveals the foundation and construction targets");HitToStage(build,3);Check(build.Completed&&build.finishedVisual.activeInHierarchy,"Hammer replaces scaffolding with a finished wall");
                var digging=game.trees.First(w=>w.kind==ForestWorkTree.WorkKind.Digging&&!w.preparationOnly);HitToStage(digging,4);Check(digging.Completed,"Shovel completes an excavation mound");
                var tree=game.trees.First(w=>w.kind==ForestWorkTree.WorkKind.Tree);HitToStage(tree,0);Check(tree.Completed,"Axe still fells a relocated forest tree");stage++;return;
            }
            if(stage==3)
            {
                var cover=game.trees.First(w=>w.kind==ForestWorkTree.WorkKind.Ore).prerequisite.GetComponent<ForestPreparationCover>();Check(!cover.cover.activeInHierarchy,"Mine blocking soil disappears on the rendered frame after preparation");
                Walk(new Vector2(213,235),new Vector2(213,276));
                var merchant=UnityEngine.Object.FindFirstObjectByType<ForestMerchant>();game.player.ResetPosition(merchant.transform.position+Vector3.back*2.4f,Quaternion.identity);game.view.pitch=12;game.view.ApplyLookDelta(Vector2.zero);Physics.SyncTransforms();
                Check(merchant.CanTrade(game)&&ForestMerchant.Focused(game)==merchant,"New general store merchant is physically reachable and focusable");game.OpenShop();Check(game.State==ForestGameSession.ScreenState.Shop,"E merchant action can open the existing trade UI");game.Resume();
                foreach(var npc in UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None))
                {
                    game.player.ResetPosition(npc.respawnPoint.position,npc.respawnPoint.rotation);game.view.pitch=12;game.view.ApplyLookDelta(Vector2.zero);Physics.SyncTransforms();Check(npc.CanInteract(game)&&ForestNpc.Focused(game)==npc,"Relocated NPC is reachable and visible: "+npc.displayName);game.OpenDialogue(npc);Check(game.ActiveNpc==npc,"Relocated NPC dialogue opens");game.Resume();
                }
                var data=game.checkpoint.Capture("District verification");Check(ForestCheckpoint.Validate(data),"New world checkpoint validates with all 272 work states");game.StartGame();Check(game.checkpoint.Apply(data,out string error),"New district checkpoint restores: "+error);stage++;return;
            }
            if(stage==4){Finish(null);}
        }
        catch(Exception e){Finish(e.ToString());}
    }
}
