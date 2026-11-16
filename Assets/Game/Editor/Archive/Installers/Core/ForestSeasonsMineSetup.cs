using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class ForestSeasonsMineSetup
{
    public const string Source="C:/Users/pkt10/Documents/Codex3D/SeasonsMine20261105";
    public const string Folder="Assets/Game/World/Seasons";
    const string Pack="Assets/Happy Little Trees - Free nature pack by Nebula/Materials/";




    public static string Apply()
    {
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();var scene=game.gameObject.scene;
        if(Application.isPlaying||scene.path!="Assets/Scenes/Gameplay/ForestPlayground.unity"||scene.isDirty||game.clock.seasons!=null||game.trees.Length!=258)throw new Exception("Expected clean original forest scene before seasonal setup");
        File.Copy(scene.path,Source+"/Backups/BeforeSeasons/ForestPlayground.unity",false);
        if(File.Exists(game.checkpoint.SavePath))File.Copy(game.checkpoint.SavePath,Source+"/Backups/BeforeSeasons/player-checkpoint.json",false);
        var ids=game.trees.Select(w=>ForestCheckpoint.StableId(w.transform)).ToArray();File.WriteAllText(Source+"/Save/Baseline/original-work-ids.json",Newtonsoft.Json.JsonConvert.SerializeObject(ids));
        Capture("BeforeMineEntrance",new Vector3(0,3,135),new Vector3(0,4,157));Capture("BeforeMineSide",new Vector3(36,16,145),new Vector3(0,4,175));
        var removed=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Mine outcrop")).ToArray();
        foreach(var obj in removed){if(obj.GetComponentInParent<ForestWorkTree>()!=null)throw new Exception("Decorative outcrop unexpectedly owns work state");UnityEngine.Object.DestroyImmediate(obj.gameObject);}
        var mine=GameObject.Find("Rounded Mine Chamber").transform;var markers=new GameObject("Mine Entrance Markers");markers.transform.SetParent(mine,true);
        var wood=AssetDatabase.LoadAssetAtPath<Material>(ForestRoundMineSetup.Folder+"/Materials/RM_Wood.mat");
        Cube("Mine name board",markers.transform,new Vector3(0,6.45f,149.35f),new Vector3(6.8f,1.1f,.28f),wood);
        foreach(float x in new[]{-3.75f,3.75f})
        {
            Cube("Entrance timber post",markers.transform,new Vector3(x,3.4f,149.55f),new Vector3(.42f,4.8f,.46f),wood);
            var lantern=new GameObject("Entrance warm lantern");lantern.transform.SetParent(markers.transform,true);lantern.transform.position=new Vector3(x*.87f,4.2f,148.9f);var light=lantern.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.78f,.48f);light.intensity=7;light.range=11;light.shadows=LightShadows.None;
            Cube("Entrance lantern glow",markers.transform,lantern.transform.position,new Vector3(.24f,.36f,.24f),AssetDatabase.LoadAssetAtPath<Material>(ForestRoundMineSetup.Folder+"/Materials/RM_Lamp.mat"));
        }
        var label=new GameObject("Mine entrance lettering");label.transform.SetParent(markers.transform,true);label.transform.position=new Vector3(0,6.45f,149.18f);var text=label.AddComponent<TextMesh>();text.text="광  산";text.characterSize=.12f;text.fontSize=80;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(1,.91f,.66f);text.font=Resources.Load<Font>("Fonts/NanumGothic-Regular");label.GetComponent<Renderer>().sharedMaterial=ForestDirectionSignSetup.TextMaterial();
        var parent=new GameObject("Additional Mine Ores");parent.transform.position=ForestRoundMineSetup.Center;
        Vector2[] points={new Vector2(-9,169.8f),new Vector2(-5.5f,168),new Vector2(-3,171),new Vector2(4,169),new Vector2(8,170),new Vector2(10.8f,172),new Vector2(10.7f,181),new Vector2(8,187),new Vector2(2.8f,185.8f),new Vector2(-2.8f,189),new Vector2(-8.1f,190),new Vector2(-10.7f,181.5f),new Vector2(-5.5f,182),new Vector2(5.8f,181.2f)};
        var originals=game.trees.Where(w=>w.kind==ForestWorkTree.WorkKind.Ore).ToArray();var added=new List<ForestWorkTree>();
        for(int i=0;i<points.Length;i++)
        {
            int variant=i%originals.Length;var template=originals[variant==3?0:variant];var obj=UnityEngine.Object.Instantiate(template.gameObject,parent.transform);obj.name="Mine Ore "+(i+7).ToString("00");var work=obj.GetComponent<ForestWorkTree>();work.game=game;work.optionalInOlderSaves=true;work.requiredHits=4+i%4;work.transform.rotation=Quaternion.Euler(0,31+i*137,0);work.visual.transform.localScale=Vector3.one*(.58f+(i%3)*.06f);work.transform.position=new Vector3(points[i].x,1.06f,points[i].y);
            var renderers=work.visual.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);work.transform.position+=Vector3.up*(1.05f-bounds.min.y);work.ResetWork();added.Add(work);
            foreach(var component in work.GetComponentsInChildren<Component>(true))if(component!=null&&PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
        game.trees=game.trees.Concat(added).ToArray();EditorUtility.SetDirty(game);
        if(!game.trees.Take(258).Select(w=>ForestCheckpoint.StableId(w.transform)).SequenceEqual(ids))throw new Exception("Original work IDs changed");
        var seasons=game.clock.gameObject.AddComponent<ForestSeasons>();seasons.clock=game.clock;game.clock.seasons=seasons;
        var palettes=new List<ForestSeasons.Palette>();var shader=Shader.Find("Forest/Season Surface");if(shader==null||ShaderUtil.ShaderHasError(shader))throw new Exception("Season surface shader unavailable");
        string[] names={"NQ_Leaves0","NQ_Leaves1","NQ_Leaves2","FEP_Leaf","FEP_YoungLeaf","FEP_Pine","SV_TreeGreen","SV_TreeLight","SV_Leaf","SV_FlowerPink","SV_FlowerWhite","SV_FlowerYellow","NQ_MeadowGrass"};
        var materials=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Renderer>(true)).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null&&names.Contains(m.name)).Distinct().ToArray();
        for(int i=0;i<materials.Length;i++)
        {
            var source=materials[i];var variants=new[]{source,source,source,source};
            for(int season=1;season<4;season++)
            {
                var material=new Material(source){name=source.name+"_Season"+season,enableInstancing=true};
                if(season==1)material.color=source.color*new Color(.72f,1f,.7f,1);
                else
                {
                    material.shader=shader;material.SetFloat("_SeasonBlend",season==3?.94f:.82f);material.SetColor("_SeasonColor",season==3?new Color(1.3f,1.42f,1.5f):new[]{new Color(1,.51f,.12f),new Color(.88f,.26f,.07f),new Color(1,.72f,.18f)}[i%3]);
                    if(source.name.Contains("Grass"))material.SetColor("_SeasonColor",season==3?new Color(1.45f,1.5f,1.55f):new Color(.95f,.64f,.28f));
                    if(source.IsKeywordEnabled("_ALPHATEST_ON"))material.EnableKeyword("_ALPHATEST_ON");
                }
                AssetDatabase.CreateAsset(material,Folder+"/"+material.name+".mat");variants[season]=material;
            }
            palettes.Add(new ForestSeasons.Palette{source=source,seasons=variants});
        }
        string[][] packPalettes={new[]{"Oak","OakBrown","OakSnow"},new[]{"Birch","BirchYellow","BirchSnow"},new[]{"Ash","AshYellow","AshSnow"},new[]{"Poplar","PoplarOrange","PoplarSnow"},new[]{"Bush","BushOrange","BushSnow"},new[]{"Spruce","Spruce","SpruceSnow"},new[]{"SpruceNeedles","SpruceNeedles","SpruceNeedlesSnow"}};
        foreach(var data in packPalettes)
        {
            string tree=data[0]=="SpruceNeedles"?"Spruce":data[0];var variants=data.Select(n=>AssetDatabase.LoadAssetAtPath<Material>(Pack+"Trees/"+tree+"/"+n+".mat")).ToArray();if(variants.Any(m=>m==null))throw new Exception("Imported seasonal material missing: "+data[0]);palettes.Add(new ForestSeasons.Palette{source=variants[0],seasons=new[]{variants[0],variants[0],variants[1],variants[2]}});
        }
        seasons.palettes=palettes.ToArray();EditorUtility.SetDirty(seasons);EditorUtility.SetDirty(game.clock);
        Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText(Source+"/Archive/Installers/setup.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{removedOutcrops=removed.Length,originalTargets=258,newOres=added.Count,ores=20,totalTargets=game.trees.Length,daysPerSeason=seasons.daysPerSeason,palettes=palettes.Count},Newtonsoft.Json.Formatting.Indented));
        FinishEntrance();CoverMine();Capture("MineInterior",new Vector3(0,3.2f,164),new Vector3(0,2,185));
        return "Saved four-season cycle, removed "+removed.Length+" exterior outcrops, marked entrance and increased mineable rocks to 20";
    }
}
