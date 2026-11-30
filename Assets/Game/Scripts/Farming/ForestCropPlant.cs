using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

[Flags]
public enum ForestCropSeason { Spring = 1, Summer = 2, Autumn = 4, Winter = 8, All = 15 }

[DisallowMultipleComponent]
public sealed class ForestCropPlant : MonoBehaviour
{
    [Min(1)] public int growthDays=3;
    private ForestFarmProgress.PlotState growth=new ForestFarmProgress.PlotState();
    public ForestWorkTree Work=>GetComponentInParent<ForestWorkTree>();
    public bool Mature { get { AdvanceGrowth();return growth.phase==3; } }
    public string GrowthLabel=>growth.phase==0?"빈 밭 · E 경작":growth.phase==1?"경작한 밭 · E 씨앗 심기":growth.phase==2?"자라는 중 "+growth.growth+"/"+growthDays+"일 · E 물 주기":"수확 가능";
    public void ResetGrowth(bool harvested){growth=new ForestFarmProgress.PlotState{phase=harvested?0:3,lastDay=Work!=null&&Work.game!=null&&Work.game.clock!=null?Work.game.clock.Day:1};}
    public void Harvested(){ForestWorkEffects.Play(ForestWorkEffects.Effect.Harvest,transform.position,Vector3.up);ForestSounds.Play(ForestSoundId.Harvest,transform.position);AdvanceGrowth();growth.phase=0;growth.growth=0;growth.wateredDay=-1;Work.game.quests?.CropEvent("harvest",ForestCheckpoint.StableId(transform));}
    public void AdvanceGrowth()
    {
        if(Work==null||Work.game==null||Work.game.clock==null)return;
        int day=Work.game.clock.Day;if(day<=growth.lastDay)return;
        if(growth.phase==2&&growth.wateredDay>=growth.lastDay&&growth.wateredDay<day&&
            (Work.game.clock.seasons==null||AllowsSeason(Work.game.clock.seasons.CurrentSeason)))
        {growth.growth=Mathf.Min(growthDays,growth.growth+1);if(growth.growth>=growthDays){growth.phase=3;Work.game.quests?.CropEvent("grown",ForestCheckpoint.StableId(transform));}}
        growth.lastDay=day;
    }
    public bool InteractGrowth(ForestGameSession game)
    {
        if(game==null||Work==null||Work.game!=game||!game.CanControl||game.farm==null||game.SelectedSlot!=2||!game.HasTool(2))return false;
        AdvanceGrowth();
        int before=growth.phase;
        if(growth.phase==0){growth.phase=1;game.quests?.Record("till");}
        else if(growth.phase==1)
        {
            if(game.clock.seasons!=null&&!AllowsSeason(game.clock.seasons.CurrentSeason)){game.Notify("파종 계절: "+SeasonLabel);return false;}
            if(game.farm.SeedCount(item)<=0){game.Notify("상점에서 "+ForestResourceInventory.Name(item)+" 씨앗을 구매하세요");return false;}
            game.farm.seeds[(int)item]--;growth.phase=2;growth.growth=0;growth.lastDay=game.clock.Day;growth.wateredDay=-1;Work.ResetWork();game.quests?.Planted(ForestCheckpoint.StableId(transform));
        }
        else if(growth.phase==2)
        {if(growth.wateredDay==game.clock.Day){game.Notify("오늘은 이미 물을 주었습니다");return false;}growth.wateredDay=game.clock.Day;game.quests?.CropEvent("water",ForestCheckpoint.StableId(transform));}
        else {game.Notify("괭이로 작물을 수확하세요");return false;}
        // 경작 흙먼지 · 파종 흙과 새싹 반짝임 · 물 주기 물방울
        ForestWorkEffects.Play(before==0?ForestWorkEffects.Effect.Till:before==1?ForestWorkEffects.Effect.Plant:ForestWorkEffects.Effect.Water,transform.position,Vector3.up);
        ForestSounds.Play(before==0?ForestSoundId.Till:before==1?ForestSoundId.Plant:ForestSoundId.Water,transform.position);
        game.Notify(ForestResourceInventory.Name(item)+" · "+GrowthLabel);return true;
    }
    public ForestFarmProgress.PlotState CaptureGrowth(){AdvanceGrowth();return new ForestFarmProgress.PlotState{id=ForestCheckpoint.StableId(transform),phase=growth.phase,growth=growth.growth,lastDay=growth.lastDay,wateredDay=growth.wateredDay};}
    public void RestoreGrowth(ForestFarmProgress.PlotState state){growth=new ForestFarmProgress.PlotState{id=state.id,phase=state.phase,growth=state.growth,lastDay=state.lastDay,wateredDay=state.wateredDay};}
    public static ForestCropPlant Focused(ForestGameSession game)
    {
        if(game==null||game.tool==null||game.tool.viewCamera==null)return null;
        var camera=game.tool.viewCamera.transform;if(!Physics.Raycast(camera.position,camera.forward,out var hit,2.7f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return null;
        var direct=hit.collider.GetComponentInParent<ForestCropPlant>();if(direct!=null&&direct.Work!=null&&direct.Work.game==game)return direct;
        var work=hit.collider.GetComponentInParent<ForestWorkTree>();var rules=work!=null?work.GetComponent<ForestCropWork>():null;
        if(rules!=null&&rules.plant!=null&&rules.plant.Work!=null&&rules.plant.Work.game==game)return rules.plant;
        return game.farm==null?null:game.farm.Plants.Where(p=>p.AllowsSeason(game.clock.seasons.CurrentSeason)&&Vector3.Distance(p.transform.position,hit.point)<1.1f).OrderBy(p=>(p.transform.position-hit.point).sqrMagnitude).FirstOrDefault();
    }

    public ForestResource item = ForestResource.Carrot;
    public ForestCropSeason harvestSeasons = ForestCropSeason.Spring | ForestCropSeason.Autumn;
    public bool AllowsSeason(int season) => season >= 0 && season < 4 && ((int)harvestSeasons & (1 << season)) != 0;
    public string SeasonLabel
    {
        get
        {
            var names = new[] { "봄", "여름", "가을", "겨울" };
            var allowed = new List<string>();
            for (int i = 0; i < 4; i++) if (AllowsSeason(i)) allowed.Add(names[i]);
            return string.Join("·", allowed);
        }
    }
}
