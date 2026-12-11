using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ForestRoundMineVerification
{
    const string Key="Forest.RoundMine.Verifying";
    static ForestGameSession game;static ForestWorkTree[] ores;static int stage,frames,previous=-1;
    static readonly List<string> checks=new List<string>();
    static ForestRoundMineVerification(){EditorApplication.update+=Tick;}
    public static void Begin(){if(Application.isPlaying)throw new Exception("Edit required");stage=frames=0;game=null;previous=-1;checks.Clear();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    static void Check(bool pass,string text){if(!pass)throw new Exception(text);checks.Add(text);}
    static void Walk(Vector3 target)
    {
        var c=game.player.GetComponent<CharacterController>();int steps=0;
        while(Vector2.Distance(new Vector2(game.player.transform.position.x,game.player.transform.position.z),new Vector2(target.x,target.z))>.2f)
        {
            var delta=target-game.player.transform.position;delta.y=0;c.Move(Vector3.ClampMagnitude(delta,.15f)+Vector3.down*.1f);
            if(++steps>1200)throw new Exception("Mine route blocked at "+game.player.transform.position+" toward "+target);
            if(game.player.transform.position.y<.8f)throw new Exception("Mine floor missing");
        }
        Check(true,"Player reaches "+target);
    }
    static void Pose(Vector3 position,float yaw,float pitch)
    {
        game.player.ResetPosition(position,Quaternion.Euler(0,yaw,0));game.view.pitch=pitch;game.view.ApplyLookDelta(Vector2.zero);game.tool.contactLimiter.ResetContact();Physics.SyncTransforms();game.tool.UpdatePresentation();Physics.SyncTransforms();
    }
    static void Contact(ForestWorkTree ore)
    {
        game.inventory.SelectSlot(1);game.view.CaptureCursor();Vector3 center=ore.workCollider.bounds.center,inward=ForestRoundMineSetup.Center-center;inward.y=0;inward.Normalize();
        float radius=new Vector2(ore.workCollider.bounds.extents.x,ore.workCollider.bounds.extents.z).magnitude;var blockers=new HashSet<string>();var controller=game.player.GetComponent<CharacterController>();
        foreach(float angle in new[]{0f,30f,-30f,60f,-60f})
        {
        Vector3 away=Quaternion.AngleAxis(angle,Vector3.up)*inward;float yaw=Quaternion.LookRotation(-away).eulerAngles.y;
        foreach(float pitch in new[]{8f,18f,28f,38f,48f,58f,68f,78f})
        {
            Vector3 start=center+away*(radius+1.6f);start.y=1.14f;Pose(start,yaw,pitch);
            for(int step=0;step<60;step++)
            {
                Pose(game.player.transform.position,yaw,pitch);
                if(game.tool.contactLimiter.Blocked){blockers.Add(game.tool.contactLimiter.ContactCollider.name);if(game.tool.contactLimiter.ContactCollider==ore.workCollider)return;}
                Vector3 before=game.player.transform.position;controller.Move(-away*.09f+Vector3.down*.01f);Vector3 moved=game.player.transform.position-before;moved.y=0;if(moved.sqrMagnitude<.000025f)break;
            }
        }
        }
        throw new Exception("Pickaxe cannot physically contact ore: "+ore.name+"; contacted: "+string.Join(", ",blockers));
    }
    static void Capture(Camera camera,string name)
    {
        var old=camera.targetTexture;var active=RenderTexture.active;var rt=new RenderTexture(1600,1000,24);var t=new Texture2D(1600,1000,TextureFormat.RGB24,false);
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1600,1000),0,0);t.Apply();File.WriteAllBytes(ForestRoundMineSetup.Source+"/"+name+".png",t.EncodeToPNG());}
        finally{camera.targetTexture=old;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(t);}
    }
    static void Finish(Exception error)
    {
        File.WriteAllText(ForestRoundMineSetup.Source+"/play-verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{success=error==null,error=error?.ToString(),checks=checks.ToArray()},Newtonsoft.Json.Formatting.Indented));SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying||EditorApplication.isCompiling)return;Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();if(previous==Time.frameCount)return;previous=Time.frameCount;
        try
        {
            if(stage==0)
            {
                if(++frames<20)return;
                // 광산 경사 입구 슬롯은 플레이 중 근처에서 생성되는 복셀 지면이 채운다.
                // 이 점검은 한 프레임 안에서 걸으므로 먼저 전체 청크를 만들어 둔다.
                if(game==null){game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();game.StartGame();game.player.ResetPosition(new Vector3(0,1.14f,179),Quaternion.identity);foreach(var w in ForestVoxelWorld.For(game))w.LoadAll();frames=0;return;}
                bool filled=true;for(float sz=185.5f;sz<=241;sz+=1.5f)for(float sx=-4.2f;sx<=4.2f;sx+=1.4f)filled&=Physics.Raycast(new Vector3(sx,4,sz),Vector3.down,out var slot,4f,~0,QueryTriggerInteraction.Ignore)&&slot.point.y>.5f;
                if(!filled&&frames<600)return;Check(filled,"Voxel ground fills the sloped-mine entrance slot");
                game.player.enabled=false;game.view.enabled=false;game.tool.enabled=false;game.view.CaptureCursor();
                ores=game.trees.Where(w=>w.kind==ForestWorkTree.WorkKind.Ore).ToArray();Check(ores.Length==20&&game.trees.Length==272,"Twenty ores and 272 harvest targets connected");
                Check(UnityEngine.Object.FindObjectsByType<ForestResidentWander>(FindObjectsSortMode.None).Length==14,"Fourteen village residents retained");
                var original=AssetDatabase.LoadAllAssetsAtPath("Assets/Props/Veresen/BasicTools/Art/Models/pickaxe.fbx").OfType<Mesh>().First();var current=game.inventory.toolModels[1].GetComponent<MeshFilter>().sharedMesh;
                for(int i=93;i<158;i++)Check(current.vertices[i].Equals(original.vertices[i]),"Original handle vertex retained: "+i);
                Check(current==AssetDatabase.LoadAssetAtPath<Mesh>(ForestRoundMineSetup.Folder+"/Models/PickaxeHeadVertical.asset"),"Head-only derivative is equipped");
                game.player.ResetPosition(new Vector3(0,1.14f,145),Quaternion.identity);Walk(new Vector3(0,1.14f,179));
                RaycastHit hit;Check(Physics.Raycast(new Vector3(0,2,179),Vector3.up,out hit,12)&&hit.distance>2&&(hit.collider as MeshCollider)?.sharedMesh.name.Contains("Vault")==true,"Rounded mine has a solid ceiling above player headroom");
                foreach(var ore in ores)
                {
                    var target=ore.workCollider.bounds.center;var toward=ForestRoundMineSetup.Center-target;toward.y=0;toward.Normalize();target+=toward*(ore.workCollider.bounds.extents.magnitude+1.2f);target.y=1.14f;
                    Walk(target);Walk(new Vector3(0,1.14f,179));Check(ore.workCollider.bounds.min.y>0.95f,"Ore rests on chamber floor (floor y≈1.05, ≤10cm embed): "+ore.name);
                }
                foreach(var direction in new[]{Vector3.right,Vector3.left})
                {
                    game.player.ResetPosition(new Vector3(0,1.14f,179),Quaternion.identity);var c=game.player.GetComponent<CharacterController>();for(int i=0;i<180;i++)c.Move(direction*.15f+Vector3.down*.1f);
                    float distance=Vector2.Distance(new Vector2(game.player.transform.position.x,game.player.transform.position.z),new Vector2(0,179));Check(distance<15.5f&&distance>8,"Chamber wall blocks outward walking: "+direction);
                }
                // 북쪽은 추가 광석(07~20) 구간으로 z≈245까지 이어진다 → 끝 벽에서 멈춰야 한다.
                {
                    game.player.ResetPosition(new Vector3(0,1.14f,179),Quaternion.identity);Physics.SyncTransforms();var c=game.player.GetComponent<CharacterController>();for(int i=0;i<700;i++)c.Move(Vector3.forward*.15f+Vector3.down*.1f);
                    float z=game.player.transform.position.z;Check(z>235&&z<246&&game.player.transform.position.y>.8f,"Extended north gallery ends at a solid wall: z="+z.ToString("F1"));
                }
                stage++;frames=0;return;
            }
            if(stage==1)
            {
                if(++frames<4)return;
                foreach(var ore in ores)
                {
                    Contact(ore);Check(game.tool.contactLimiter.Blocked,"Actual pickaxe collision reaches "+ore.name);Check(game.CanControl,"Player control allows mining gesture");
                    int before=ore.Progress;game.tool.ResetGesture();game.tool.stroke.ProcessGesture(new Vector2(0,40));Check(ore.Progress==before,"Upward preparation does not mine: "+ore.name);
                    game.tool.stroke.ProcessGesture(new Vector2(0,-40));Check(ore.Progress==before+1,"Downward physical strike mines: "+ore.name);
                    game.tool.stroke.ProcessGesture(new Vector2(0,-40));Check(ore.Progress==before+1,"Same stroke cannot double hit: "+ore.name);
                    int stone=game.resources.Count(ForestResource.Stone);while(!ore.Completed){game.tool.ResetGesture();game.tool.stroke.ProcessGesture(new Vector2(0,-40));if(ore.Progress==before)throw new Exception("Mining stalled");before=ore.Progress;}
                    Check(!ore.visual.activeSelf&&!ore.workCollider.enabled,"Mined rock and collision disappear together: "+ore.name);
                    foreach(var drop in UnityEngine.Object.FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None).Where(d=>d.game==game).ToArray())drop.TryCollect();
                    Check(game.resources.Count(ForestResource.Stone)>stone,"Mined rock gives usable stone: "+ore.name);ore.ResetWork();
                }
                foreach(var collider in GameObject.Find("Rounded Mine Chamber").GetComponentsInChildren<Collider>())Check(collider.GetComponentInParent<ForestWorkTree>()==null,"Enclosing mine wall/floor is not a harvest target: "+collider.name);
                var data=game.checkpoint.Capture("Round mine checkpoint");string path=ForestRoundMineSetup.Source+"/checkpoint-self-test.json";Check(ForestCheckpoint.TryWrite(path,data,out string problem),"Mine state checkpoint writes: "+problem);Check(ForestCheckpoint.TryRead(path,out var read,out problem)&&game.checkpoint.Apply(read,out problem),"Mine state and original IDs restore: "+problem);
                Contact(ores[0]);stage++;frames=0;return;
            }
            if(stage==2)
            {
                if(++frames<4)return;var model=game.tool.heldTool.transform;var mesh=model.GetComponent<MeshFilter>().sharedMesh;var head=mesh.vertices.Take(93).Select(v=>game.tool.viewCamera.transform.InverseTransformPoint(model.TransformPoint(v))).ToArray();float width=head.Max(v=>v.x)-head.Min(v=>v.x),height=head.Max(v=>v.y)-head.Min(v=>v.y);
                Check(height>width*2,"Pickaxe head reads vertically in first-person view like the hoe");Capture(game.tool.viewCamera,"Unity_PickaxeMining");Finish(null);
            }
        }
        catch(Exception e){Finish(e);}
    }
}
