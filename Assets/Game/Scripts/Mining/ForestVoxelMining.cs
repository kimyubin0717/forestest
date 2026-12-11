using System.Collections.Generic;
using UnityEngine;

public static class ForestVoxelMining
{
    public static bool WorkBucket(ForestGameSession game,Collider[] contacts,Vector3 point)
    {
        bool worked=false;var targets=new HashSet<ForestVoxelOre>();var worlds=new HashSet<ForestVoxelWorld>();
        foreach(var contact in contacts)
        {
            var ore=contact.GetComponentInParent<ForestVoxelOre>();if(ore!=null&&ore.world.game==game)targets.Add(ore);
            var chunk=contact.GetComponentInParent<ForestVoxelChunk>();if(chunk!=null&&chunk.world.game==game)worlds.Add(chunk.world);
        }
        // A bucket contacting ore works that ore; it must not delete its surrounding terrain.
        if(targets.Count>0){foreach(var ore in targets)for(int i=0;i<3;i++)worked|=ore.world.HitOre(ore.id,5);}
        else foreach(var world in worlds)
        {
            worked |= world.Dig(point, DigRadius(5), 5);
        }
        if(worked)ForestWorkEffects.Play(targets.Count>0?ForestWorkEffects.Effect.Ore:ForestWorkEffects.Effect.Soil,point,Vector3.up,1.6f);
        return worked;
    }
    /// <summary>도구 등급별 굴착 반경(m): 곡괭이 T2 0.85, 드릴 T3 1.0, 폭발 드릴 T4 2.0, 굴착기 T5 4.0(폭·깊이 각각 2배).</summary>
    public static float DigRadius(int tier)=>tier==1?.65f:tier==2?.85f:tier==3?1f:tier==4?2f:4f;
    private static readonly Dictionary<int,float> NextHit=new Dictionary<int,float>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset(){NextHit.Clear();}
    public static void HintDigElsewhere(ForestGameSession game)
    {
        if (game == null || !game.CanControl || game.player == null) return;
        Vector3 feet = game.player.transform.position;
        if (game.expedition?.mine?.Contains(feet) == true ||
            System.Array.Exists(ForestVoxelWorld.For(game), world => world.Contains(feet)))
            game.Notify("여기는 팔 수 없는 것 같다. 다른 곳을 파보자.");
    }

    public static bool TryHit(ForestGameSession game,Collider collider,Vector3 point)
    {
        var ore=collider.GetComponentInParent<ForestVoxelOre>();var chunk=collider.GetComponentInParent<ForestVoxelChunk>();
        if(ore==null&&chunk==null)return false;
        var world=ore!=null?ore.world:chunk.world;
        if(game==null||world==null||world.game!=game||!game.CanControl||game.tool==null||game.tool.viewCamera==null)return true;
        int tier=ForestDigCell.HeldTier(game);if(tier==0)return true;
        var camera=game.tool.viewCamera.transform;var delta=point-camera.position;
        // Both gesture and powered tools must hit the first solid obstacle within reach.
        if(delta.magnitude>2.7f||!Physics.Raycast(camera.position,delta.normalized,out var first,delta.magnitude+.03f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return true;
        // Neighbouring chunk meshes overlap on their shared seam, so the first hit may be the next chunk of the same
        // soil. Soil accepts any chunk of this world; ore and anything else (a wall in front) must be the touched collider.
        if(first.collider!=collider&&!(ore==null&&first.collider.GetComponentInParent<ForestVoxelChunk>() is ForestVoxelChunk seam&&seam.world==world))return true;
        int key=game.GetInstanceID();if(NextHit.TryGetValue(key,out float next)&&Time.time<next)return true;
        NextHit[key]=Time.time+(tier>=3?(tier==4?.45f:.18f):.3f);
        // With the arms fixed on screen, the ground's dust and a hard-attack strike sound carry the hit.
        if(ore!=null){bool hit=false;for(int n=0;n<game.Efficiency;n++)hit|=world.HitOre(ore.id,tier);if(!hit)game.Notify(world.OreStatus(ore.id,tier));ForestWorkEffects.Play(ForestWorkEffects.Effect.Ore,first.point,first.normal,hit?1f:.4f);game.tool.feedback?.EmitDig(first.point,true,hit,game.SelectedSlot>=6);}
        else if(world.Dig(first.point,Mathf.Max(world.spacing,DigRadius(tier)),tier))
        {
            ForestWorkEffects.Play(ForestWorkEffects.Effect.Soil,first.point,first.normal,tier>=3?1.4f:1f);game.tool.feedback?.EmitDig(first.point,false,true,game.SelectedSlot>=6);
            if(game.SelectedSlot==7)ForestSounds.Play(ForestSoundId.BlastDrill,first.point);
        }
        game.tool.contactLimiter?.ResetContact();return true;
    }
}
