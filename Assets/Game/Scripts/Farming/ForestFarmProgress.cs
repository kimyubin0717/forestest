using System;
using System.Linq;
using UnityEngine;

public sealed class ForestFarmProgress : MonoBehaviour
{
    [Serializable] public sealed class PlotState { public float remaining; public int growthVersion; public string id; public int phase=3,growth,lastDay=1,wateredDay=-1; }
    [Serializable] public sealed class State { public PlotState[] plots; }
    public ForestGameSession game;
    public static bool IsCrop(ForestResource item) => (int)item>=2&&(int)item<=12&&item!=ForestResource.Soil;
    public ForestCropPlant[] Plants => FindObjectsByType<ForestCropPlant>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(p=>p.Work!=null&&p.Work.game==game).ToArray();
    public void ResetProgress(){foreach(var plant in Plants)plant.ResetGrowth(false);}
    public State Capture()=>new State{plots=Plants.Select(p=>p.CaptureGrowth()).ToArray()};
    public static bool Valid(State s)=>s==null||(s.plots!=null&&s.plots.Length<=10000&&s.plots.All(p=>p!=null&&!string.IsNullOrEmpty(p.id)&&ForestVoxelField.Finite(p.remaining)&&p.remaining>=0&&p.remaining<=30&&p.growthVersion>=0&&p.growthVersion<=2&&p.phase>=0&&p.phase<=3&&p.growth>=0&&p.growth<=30&&p.lastDay>=1&&p.wateredDay>=-1&&p.wateredDay<=p.lastDay)&&s.plots.Select(p=>p.id).Distinct().Count()==s.plots.Length);
    public bool Matches(State s)=>s==null||(Valid(s)&&(s.plots.Length==0||s.plots.Length==Plants.Length&&s.plots.All(saved=>Plants.Any(p=>ForestCheckpoint.StableId(p.transform)==saved.id))));
    public void Restore(State s)
    {
        if(!Matches(s))throw new ArgumentException("Farm save does not match world");
        if(s==null){foreach(var p in Plants)p.ResetGrowth(p.Work.Completed);return;}
        foreach(var p in Plants){var saved=s.plots.FirstOrDefault(state=>state.id==ForestCheckpoint.StableId(p.transform));if(saved!=null)p.RestoreGrowth(saved);else p.ResetGrowth(p.Work.Completed);}
    }
}
