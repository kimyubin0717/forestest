using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ForestSeasonsMineVerification
{
    const string Key="Forest.SeasonsMine.Verify";
    static readonly List<string> checks=new List<string>();
    static ForestGameSession game;static int frames,previous=-1,stage;static float pausedHour;
    static ForestSeasonsMineVerification(){EditorApplication.update+=Tick;}
    public static void Begin(){if(Application.isPlaying)throw new Exception("Edit mode required");stage=frames=0;previous=-1;checks.Clear();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    static void Check(bool pass,string name){if(!pass)throw new Exception(name);checks.Add(name);}
    static void Finish(Exception error)
    {
        File.WriteAllText(ForestSeasonsMineSetup.Source+"/Seasons/Checks/play-verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{success=error==null,error=error?.ToString(),checks=checks.ToArray()},Newtonsoft.Json.Formatting.Indented));SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying||EditorApplication.isCompiling)return;Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();if(previous==Time.frameCount)return;previous=Time.frameCount;if(++frames<20)return;frames=0;
        try
        {
            if(stage==0)
            {
                game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();game.StartGame();game.player.enabled=false;game.view.enabled=false;game.tool.enabled=false;
                Check(game.trees.Length==272&&game.trees.Count(w=>w.kind==ForestWorkTree.WorkKind.Ore)==20,"Twenty mineable rocks and 272 targets connected");
                Check(game.trees.Count(w=>w.optionalInOlderSaves)==14,"Only fourteen new rocks allow missing legacy state");
                var ids=Newtonsoft.Json.JsonConvert.DeserializeObject<string[]>(File.ReadAllText(ForestSeasonsMineSetup.Source+"/Save/Baseline/original-work-ids.json"));
                Check(game.trees.Take(258).Select(w=>ForestCheckpoint.StableId(w.transform)).SequenceEqual(ids),"All 258 original save identities retained");
                Check(!UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name.StartsWith("Mine outcrop")),"No obsolete exterior rock outcrops remain");
                Check(ShaderUtil.ShaderHasError(Shader.Find("Forest/Season Surface"))==false,"Season surface shader compiles");
                var leaves=game.trees.First(w=>w.kind==ForestWorkTree.WorkKind.Tree).visual.GetComponentsInChildren<Renderer>(true).First(r=>r.sharedMaterials.Any(m=>m.name.StartsWith("NQ_Leaves")));
                for(int season=0;season<4;season++)
                {
                    game.clock.Restore(1+7*season,12);Check(game.clock.seasons.CurrentSeason==season,"Calendar selects season "+season);Check(game.clock.DisplayTime.Contains(game.clock.seasons.DisplayName),"Clock displays season "+season);
                    Check(leaves.sharedMaterials.Any(m=>season==0?m.name.StartsWith("NQ_Leaves")&&!m.name.Contains("_Season"):m.name.EndsWith("_Season"+season)),"Existing forest foliage switches in season "+season);
                    Check(GameObject.Find("MineHillCover").GetComponent<Renderer>().sharedMaterial.name.Contains(season==0?"PS_Grass":"_Season"+season),"Mine ground cover follows season "+season);
                    Check(GameObject.Find("COL_SpringTerrain_2_2").GetComponent<Renderer>().sharedMaterial.name==(season==0?"PS_Grass":"PS_Grass_Season"+season),"Painted village grass follows season "+season);
                    ForestSeasonsMineSetup.Capture("Season"+season+"Forest",new Vector3(-101,5,-18),new Vector3(-154,4,10));ForestSeasonsMineSetup.Capture("Season"+season+"Village",new Vector3(38,22,-49),new Vector3(0,3,0));
                }
                game.clock.Restore(7,23.9f);game.clock.Advance(game.clock.secondsPerDay/24*.2f);Check(game.clock.Day==8&&game.clock.seasons.CurrentSeason==1,"Normal midnight advance changes spring to summer");
                game.clock.Restore(28,23.9f);game.clock.Advance(game.clock.secondsPerDay/24*.2f);Check(game.clock.Day==29&&game.clock.seasons.CurrentSeason==0,"Winter wraps to spring in the next year");
                game.clock.Restore(22,12);var old=game.checkpoint.Capture("Legacy checkpoint with original work states");old.work=old.work.Where(w=>ids.Contains(w.id)).ToArray();
                string error=null;Check(old.work.Length==258&&game.checkpoint.Apply(old,out error),"Original 258-target checkpoint restores: "+error);Check(game.clock.seasons.CurrentSeason==3,"Restored calendar immediately restores winter visuals");Check(game.trees.Where(w=>w.optionalInOlderSaves).All(w=>!w.Completed&&w.Progress==0),"Additional ores start fresh when loading an older save");
                var invalid=game.checkpoint.Capture("Missing original target");invalid.work=invalid.work.Where(w=>w.id!=ids[0]).ToArray();int day=game.clock.Day;
                Check(!game.checkpoint.Apply(invalid,out error)&&game.clock.Day==day,"Missing original work state is rejected before changing the run");
                invalid=game.checkpoint.Capture("Unknown target");invalid.work[0].id="unknown/world/target";Check(!game.checkpoint.Apply(invalid,out error),"Foreign work identity is rejected");
                var ore=game.trees.First(w=>w.optionalInOlderSaves);game.inventory.SelectSlot(1);for(int i=0;i<ore.requiredHits;i++)Check(ore.TryHit(40000+i),"New ore accepts correct-tool hit "+i);
                var current=game.checkpoint.Capture("Season and additional ore save");string path=ForestSeasonsMineSetup.Source+"/Save/Checks/checkpoint-self-test.json";Check(ForestCheckpoint.TryWrite(path,current,out error),"Expanded world writes atomically: "+error);game.StartGame();Check(ForestCheckpoint.TryRead(path,out var saved,out error)&&game.checkpoint.Apply(saved,out error),"Expanded world reads and restores: "+error);Check(ore.Completed&&game.clock.seasons.CurrentSeason==3,"New ore depletion and winter survive save restoration");
                game.Pause();pausedHour=game.clock.Hour;stage++;return;
            }
            Check(game.clock.Hour==pausedHour,"Pause stops time and season progression");game.StartGame();Check(game.clock.Day==1&&game.clock.seasons.CurrentSeason==0,"New game resets date and season to spring");Finish(null);
        }
        catch(Exception e){Finish(e);}
    }
}
