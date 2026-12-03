using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

[Flags]
public enum ForestCropSeason { Spring = 1, Summer = 2, Autumn = 4, Winter = 8, All = 15 }

[DisallowMultipleComponent]
public sealed class ForestCropPlant : MonoBehaviour
{
    public const float GrowSeconds = 30f;
    [Min(1)] public int growthDays = 3; // Old scene field, retained for serialized compatibility.
    private ForestFarmProgress.PlotState growth = new ForestFarmProgress.PlotState();
    private float nextGlint;
    public ForestWorkTree Work => GetComponentInParent<ForestWorkTree>();
    public bool Mature => growth.phase == 3;
    public float RemainingSeconds => growth.remaining;
    public string GrowthLabel => Mature ? "수확 가능" : growth.phase == 2 ? "물 준 밭 · " + Mathf.CeilToInt(growth.remaining) + "초 후 성장" : "빈 밭 · 물뿌리개 좌클릭";
    public void ResetGrowth(bool harvested)
    {
        growth = new ForestFarmProgress.PlotState { phase = harvested ? 0 : 3, growthVersion = 1 };
        Work?.GetComponent<ForestCropWork>()?.RefreshSeason();
    }
    public void Harvested()
    {
        ResetGrowth(true);
        ForestWorkEffects.Play(ForestWorkEffects.Effect.Harvest, transform.position, Vector3.up);
        ForestSounds.Play(ForestSoundId.Harvest, transform.position);
        Work.game.quests?.CropEvent("harvest", ForestCheckpoint.StableId(transform));
    }
    public void TickGrowth(float deltaTime)
    {
        if (growth.phase != 2 || Work == null || Work.game == null || !Work.game.IsPlaying) return;
        AdvanceSeconds(deltaTime);
        if (growth.phase == 2 && Time.time >= nextGlint)
        {
            nextGlint = Time.time + 1.5f;
            ForestWorkEffects.PlayWateredPlot(Work.workCollider, false);
        }
    }
    public void AdvanceGrowth() { } // Previous callers no longer advance by sleeping a day.
    public void AdvanceSeconds(float seconds)
    {
        if (growth.phase != 2 || !ForestVoxelField.Finite(seconds) || seconds <= 0) return;
        growth.remaining = Mathf.Max(0, growth.remaining - seconds);
        if (growth.remaining > 0) return;
        growth.phase = 3;
        Work.game.quests?.CropEvent("grown", ForestCheckpoint.StableId(transform));
        Work.GetComponent<ForestCropWork>()?.RefreshSeason();
        ForestWorkEffects.Play(ForestWorkEffects.Effect.Harvest, transform.position, Vector3.up);
    }
    public bool InteractGrowth(ForestGameSession game)
    {
        if (game == null || Work == null || Work.game != game || !game.CanControl) return false;
        if (game.SelectedSlot != ForestPlayerInventory.WateringCan || !game.HasTool(ForestPlayerInventory.WateringCan) || !game.tool.Equipped)
        { game.Notify(Mature ? "괭이로 작물을 수확하세요" : "물뿌리개를 장착하고 좌클릭하세요"); return false; }
        if (Mature) { game.Notify("먼저 괭이로 작물을 수확하세요"); return false; }
        if (growth.phase == 2) { game.Notify(GrowthLabel); return false; }
        if (game.clock?.seasons != null && !AllowsSeason(game.clock.seasons.CurrentSeason))
        { game.Notify("재배 계절: " + SeasonLabel); return false; }
        growth.phase = 2; growth.remaining = GrowSeconds; growth.growthVersion = 1;
        Work.ResetWork();
        game.quests?.Planted(ForestCheckpoint.StableId(transform));
        game.quests?.CropEvent("water", ForestCheckpoint.StableId(transform));
        ForestWorkEffects.PlayWateredPlot(Work.workCollider, true);
        ForestSounds.Play(ForestSoundId.Water, transform.position);
        game.tool.presentation?.PourWater();
        Work.GetComponent<ForestCropWork>()?.RefreshSeason();
        game.Notify("물을 주었어요 · 30초가 지나면 작물이 자라요"); return true;
    }
    public ForestFarmProgress.PlotState CaptureGrowth()
    {
        return new ForestFarmProgress.PlotState { id = ForestCheckpoint.StableId(transform), phase = growth.phase, remaining = growth.remaining, growthVersion = 1, lastDay = growth.lastDay, wateredDay = growth.wateredDay };
    }
    public void RestoreGrowth(ForestFarmProgress.PlotState state)
    {
        growth = new ForestFarmProgress.PlotState { id = state.id, phase = state.phase, remaining = state.growthVersion == 0 && state.phase == 2 ? GrowSeconds : state.remaining, growthVersion = 1, lastDay = state.lastDay, wateredDay = state.wateredDay };
        if (growth.phase == 1) growth.phase = 0;
        Work?.GetComponent<ForestCropWork>()?.RefreshSeason();
    }
    public static ForestCropPlant Focused(ForestGameSession game)
    {
        if(game==null||game.tool==null||game.tool.viewCamera==null)return null;
        var camera=game.tool.viewCamera.transform;if(!Physics.Raycast(camera.position,camera.forward,out var hit,3.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return null;
        var direct=hit.collider.GetComponentInParent<ForestCropPlant>();if(direct!=null&&direct.Work!=null&&direct.Work.game==game)return direct;
        var work=hit.collider.GetComponentInParent<ForestWorkTree>();var rules=work!=null?work.GetComponent<ForestCropWork>():null;
        if(rules!=null&&rules.plant!=null&&rules.plant.Work!=null&&rules.plant.Work.game==game)return rules.plant;
        // Terrain can cover the thin empty-plot collider. Use the harvested box footprint, never a tiny center radius.
        if(hit.normal.y<.5f||game.farm==null)return null;
        return game.farm.Plants.Where(p=>p.AllowsSeason(game.clock.seasons.CurrentSeason)&&p.Work.GetComponent<ForestCropWork>() is ForestCropWork crop&&crop.plant==p&&crop.ContainsGroundPoint(hit.point)).OrderBy(p=>(p.transform.position-hit.point).sqrMagnitude).FirstOrDefault();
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
