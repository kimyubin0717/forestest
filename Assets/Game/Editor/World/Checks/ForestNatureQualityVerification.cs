using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ForestNatureQualityVerification
{
    const string Key="Forest.NatureQuality.Verifying";
    static int frames,previous=-1;
    static readonly List<string> checks=new List<string>();
    [Serializable] class Report { public bool success;public string error;public string[] checks; }
    static ForestNatureQualityVerification(){EditorApplication.update+=Tick;}
    public static void Begin(){if(Application.isPlaying)throw new InvalidOperationException("Edit mode required");frames=0;previous=-1;checks.Clear();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    static void Check(bool value,string message){if(!value)throw new Exception(message);checks.Add(message);}
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying||EditorApplication.isCompiling)return;
        Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();if(previous==Time.frameCount)return;previous=Time.frameCount;if(++frames<25)return;
        string error=null;
        try
        {
            var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();game.StartGame();game.player.enabled=false;game.view.enabled=false;game.tool.enabled=false;
            Check(game.trees.Length==272,"All 258 harvest targets retained");
            foreach(var w in game.trees)
            {
                Check(w.visual!=w.gameObject&&w.workCollider!=null&&w.GetComponent<ForestResourceYield>().dropPrefab!=null,"Independent harvest visual and asset drop: "+w.name);
                if(w.kind==ForestWorkTree.WorkKind.Tree)
                {
                    var lod=w.visual.GetComponent<LODGroup>();Check(lod!=null&&lod.GetLODs().Length==3,"Tree has three mesh detail levels");
                    Check(w.workCollider is MeshCollider&&w.workCollider.name.StartsWith("COL_Trunk"),"Only asset bark supplies tree collision");
                    Check(!w.workCollider.GetComponent<Renderer>().enabled,"Collision-only bark mesh is invisible");
                }
            }
            // 2026-12 계절 농장 작물 7종(FC_Drop_*)과 목재·돌(NQ_Drop_*)
            foreach(var item in new[]{ForestResource.Wood,ForestResource.Stone,ForestResource.Cabbage,ForestResource.Carrot,ForestResource.Corn,ForestResource.Potato,ForestResource.Strawberry,ForestResource.Tomato,ForestResource.Wheat})
            {
                var drop=ForestResourcePickup.Spawn(game,item,2,new Vector3(0,1,-18));
                Check(drop.itemModel.name.StartsWith("NQ_")||drop.itemModel.name.StartsWith("FC_Drop_"),"Restored/inventory drop resolves derived asset: "+item);
                Check(drop.itemModel.GetComponentsInChildren<MeshFilter>().Length>0,"Drop has modeled geometry: "+item);
                Check(drop.itemModel.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader.name=="Universal Render Pipeline/Lit")),"Drop materials use supported shader: "+item);
            }
            var data=game.checkpoint.Capture("Nature drop save");game.StartGame();Check(game.checkpoint.Apply(data,out string problem),"Checkpoint with asset drops restores: "+problem);
            Check(UnityEngine.Object.FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None).Where(d=>d.game==game&&d.amount>0).All(d=>d.itemModel.name.StartsWith("NQ_")||d.itemModel.name.StartsWith("FC_Drop_")),"Save restoration retains all drop models");
            ForestResourcePickup.ClearFor(game);
            var crop=game.trees.First(w=>w.GetComponent<ForestCropWork>()!=null);game.inventory.SelectSlot(2);int stroke=81000;
            for(int i=0;i<crop.requiredHits;i++)Check(crop.TryHit(++stroke),"Hoe accepts crop hit");
            Check(crop.Completed&&crop.gameObject.activeInHierarchy&&!crop.visual.activeInHierarchy,"Harvest hides crop patch while keeping state owner active");
            // 12-02 규칙: 수확 후 빈 밭은 물 주기 대상이라 작업면을 유지하고 작물만 빈 상태가 된다.
            var plant=crop.GetComponent<ForestCropWork>().plant;
            Check(crop.workCollider.enabled&&plant!=null&&!plant.Mature,"Harvest empties the plot but keeps it targetable for watering");
            plant.ResetGrowth(false);crop.ResetWork();crop.GetComponent<ForestCropWork>().RefreshSeason();
            Check(crop.visual.activeInHierarchy&&crop.workCollider.enabled,"Crop reset restores visual and collision");
            var tree=game.trees.First(w=>w.kind==ForestWorkTree.WorkKind.Tree);game.inventory.SelectSlot(0);
            for(int i=0;i<tree.requiredHits;i++)Check(tree.TryHit(++stroke),"Axe accepts asset tree hit");
            Check(tree.Completed&&!tree.visual.activeInHierarchy&&!tree.workCollider.enabled,"Tree canopy and trunk collider disappear together");tree.ResetWork();
            Check(tree.visual.activeInHierarchy&&tree.workCollider.enabled,"Tree reset restores exact trunk surface");
            game.resources.Clear();for(int i=0;i<ForestResourceInventory.Capacity;i++)game.resources.slots[i]=new ForestResourceInventory.Stack{item=ForestResource.Stone,count=ForestResourceInventory.StackLimit};
            var full=ForestResourcePickup.Spawn(game,ForestResource.Wood,3,new Vector3(0,1,-18));Check(full.TryCollect()==0&&full.amount==3,"Full inventory keeps modeled drops intact");
        }
        catch(Exception e){error=e.ToString();}
        File.WriteAllText(ForestNatureQualitySetup.Source+"/nature-play-verification.json",JsonUtility.ToJson(new Report{success=error==null,error=error,checks=checks.ToArray()},true));
        SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;
    }
}
