using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestNatureQualitySetup
{
    public const string Source="C:/Users/pkt10/Documents/Codex3D/Models/NaturePolish20261104";
    public const string Folder="Assets/Game/World/NatureQuality";
    [Serializable] public class MaterialEntry { public string name,texture,normal; public float[] color; public bool alpha; public float metallic; }
    [Serializable] public class Catalog { public MaterialEntry[] materials; }
    [Serializable] public class Placement { public string id,model; public Vector3 position,scale; public float yaw; }
    [Serializable] public class Report { public string[] checks; public Placement[] work; }
    static readonly List<string> checks=new List<string>();
    static void Check(bool pass,string message){if(!pass)throw new InvalidOperationException(message);checks.Add(message);}
    static float RandomRange(System.Random r,float min,float max)=>min+(float)r.NextDouble()*(max-min);
    static void FolderAsset(string path){if(AssetDatabase.IsValidFolder(path))return;int s=path.LastIndexOf('/');FolderAsset(path.Substring(0,s));AssetDatabase.CreateFolder(path.Substring(0,s),path.Substring(s+1));}
    public static Dictionary<string,GameObject> ImportAssets()
    {
        FolderAsset(Folder);FolderAsset(Folder+"/Materials");FolderAsset(Folder+"/Prefabs");
        foreach(string p in Directory.GetFiles(Folder+"/Textures"))
        {
            if(p.EndsWith(".meta"))continue;AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport);
            var ti=AssetImporter.GetAtPath(p) as TextureImporter;if(ti==null)continue;ti.maxTextureSize=2048;ti.anisoLevel=8;ti.mipmapEnabled=true;
            if(p.Contains("Normal")){ti.textureType=TextureImporterType.NormalMap;ti.sRGBTexture=false;}
            ti.SaveAndReimport();
        }
        var catalog=JsonUtility.FromJson<Catalog>(File.ReadAllText(Source+"/unity-materials.json"));var materials=new Dictionary<string,Material>();
        foreach(var e in catalog.materials)
        {
            string materialPath=Folder+"/Materials/"+e.name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(materialPath);bool create=m==null;if(create)m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=e.name;m.color=new Color(e.color[0],e.color[1],e.color[2],1);m.SetFloat("_Smoothness",.17f);m.SetFloat("_Metallic",e.metallic);m.enableInstancing=true;
            if(!string.IsNullOrEmpty(e.texture))m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/"+e.texture));
            if(!string.IsNullOrEmpty(e.normal)){m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/"+e.normal));m.SetFloat("_BumpScale",.45f);m.EnableKeyword("_NORMALMAP");}
            if(e.alpha){m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.32f);m.SetFloat("_Cull",0);m.EnableKeyword("_ALPHATEST_ON");m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=2450;}
            if(create)AssetDatabase.CreateAsset(m,materialPath);else EditorUtility.SetDirty(m);materials.Add(e.name,m);
        }
        var prefabs=new Dictionary<string,GameObject>();
        foreach(string file in Directory.GetFiles(Source,"NQ_*.fbx").OrderBy(x=>x))
        {
            string name=Path.GetFileNameWithoutExtension(file),path="Assets/Generated/Blender/"+name+".fbx";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var mi=(ModelImporter)AssetImporter.GetAtPath(path);mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;mi.isReadable=true;
            foreach(var m in materials)mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),m.Key),m.Value);mi.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);var instance=(GameObject)PrefabUtility.InstantiatePrefab(model);instance.name=name;
            foreach(var r in instance.GetComponentsInChildren<MeshRenderer>(true)){r.gameObject.SetActive(true);r.enabled=!r.name.StartsWith("COL_");}
            if(name.StartsWith("NQ_Tree_"))
            {
                var lod=instance.GetComponent<LODGroup>()??instance.AddComponent<LODGroup>();var levels=new LOD[3];
                for(int i=0;i<3;i++)levels[i]=new LOD(new[]{.35f,.14f,.012f}[i],instance.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.Contains("LOD"+i)).ToArray());
                lod.SetLODs(levels);lod.RecalculateBounds();
                var filter=instance.GetComponentsInChildren<MeshFilter>(true).First(x=>x.name.StartsWith("COL_"));filter.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
            }
            prefabs[name]=PrefabUtility.SaveAsPrefabAsset(instance,Folder+"/Prefabs/"+name+".prefab");UnityEngine.Object.DestroyImmediate(instance);
        }
        Check(prefabs.Count>=21,"Asset-derived model prefabs imported");return prefabs;
    }
    static GameObject Spawn(GameObject prefab,Transform parent,Vector3 position,Quaternion rotation,Vector3 scale)
    {
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab);obj.transform.SetParent(parent,false);obj.transform.position=position;obj.transform.rotation=rotation;obj.transform.localScale=scale;return obj;
    }
    static float Ground(float x,float z,bool tunnel=false)
    {
        var hits=Physics.RaycastAll(new Vector3(x,tunnel?4:120,z),Vector3.down,tunnel?10:180,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        foreach(var h in hits.OrderBy(h=>h.distance))if(h.collider.name.StartsWith("COL_SpringTerrain")||h.collider.name=="COL_NorthMineTunnel")return h.point.y;
        throw new InvalidOperationException("Missing ground at "+x+","+z);
    }
    static void ReplaceVisual(ForestWorkTree w,GameObject prefab,Vector3 position,float yaw,float scale)
    {
        if(w.visual!=null&&w.visual!=w.gameObject)UnityEngine.Object.DestroyImmediate(w.visual);
        foreach(var r in w.GetComponents<Renderer>())r.enabled=false;
        foreach(var c in w.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
        w.transform.position=position;w.transform.rotation=Quaternion.Euler(0,yaw,0);w.transform.localScale=Vector3.one;
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab);obj.transform.SetParent(w.transform,false);obj.transform.localPosition=Vector3.zero;obj.transform.localRotation=Quaternion.identity;obj.transform.localScale=Vector3.one*scale;w.visual=obj;
        if(w.kind==ForestWorkTree.WorkKind.Tree)w.workCollider=obj.GetComponentInChildren<MeshCollider>();
        else if(w.kind==ForestWorkTree.WorkKind.Ore){var mf=obj.GetComponentInChildren<MeshFilter>();var mc=mf.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=mf.sharedMesh;w.workCollider=mc;}
        else
        {
            var renderers=obj.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            var c=w.gameObject.AddComponent<BoxCollider>();c.center=w.transform.InverseTransformPoint(bounds.center);c.size=new Vector3(Mathf.Max(.45f,bounds.size.x),Mathf.Max(.25f,bounds.size.y),Mathf.Max(.45f,bounds.size.z));w.workCollider=c;
        }
        w.ResetWork();EditorUtility.SetDirty(w);EditorUtility.SetDirty(w.transform);
    }
    public static void FinishVisuals()
    {
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();var decoration=GameObject.Find("Nature Quality Dressing");
        Check(!Application.isPlaying&&game!=null&&decoration!=null,"Finish nature visuals in edit mode");
        if(GameObject.Find("Natural mine rock shell")==null)
        {
            var shell=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Prefabs/NQ_MineSurround.prefab"));shell.name="Natural mine rock shell";shell.transform.SetParent(decoration.transform,false);shell.transform.position=new Vector3(0,1,154);
        }
        GameObject.Find("COL_NorthMineTunnel").GetComponent<MeshRenderer>().enabled=false;
        string soilPath=Folder+"/Materials/NQ_FarmSoil.mat";var soil=AssetDatabase.LoadAssetAtPath<Material>(soilPath);
        if(soil==null){soil=new Material(Shader.Find("Universal Render Pipeline/Lit"));soil.name="NQ_FarmSoil";AssetDatabase.CreateAsset(soil,soilPath);}
        soil.SetColor("_BaseColor",new Color(.67f,.53f,.37f));soil.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Environment/FantasyForest/Textures/dirt01.tga"));soil.mainTextureScale=Vector2.one*5;soil.SetFloat("_Smoothness",.08f);EditorUtility.SetDirty(soil);
        foreach(var r in decoration.GetComponentsInChildren<Renderer>())if(r.name.EndsWith("cultivated bed"))r.sharedMaterial=soil;
        string meadowPath=Folder+"/Materials/NQ_MeadowGrass.mat";var meadow=AssetDatabase.LoadAssetAtPath<Material>(meadowPath);
        if(meadow==null){meadow=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/World/SpringVillage/Materials/SV_Grass.mat"));meadow.name="NQ_MeadowGrass";AssetDatabase.CreateAsset(meadow,meadowPath);}
        meadow.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/MeadowSpring.png"));meadow.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Environment/FantasyForest/Textures/grass01_b.tga"));meadow.SetFloat("_BumpScale",.25f);meadow.EnableKeyword("_NORMALMAP");meadow.color=new Color(1.15f,1.65f,.95f);meadow.mainTextureScale=Vector2.one*1.4f;EditorUtility.SetDirty(meadow);
        foreach(var r in GameObject.Find("Spring Village and Three Districts").GetComponentsInChildren<MeshRenderer>())
        {
            var ms=r.sharedMaterials;for(int i=0;i<ms.Length;i++)if(ms[i]!=null&&(ms[i].name.Contains("Grass")||ms[i].name=="SV_Meadow"))ms[i]=meadow;r.sharedMaterials=ms;
        }
        foreach(var w in game.trees.Where(w=>w.GetComponent<ForestCropWork>()!=null))
        {
            var renderers=w.visual.GetComponentsInChildren<Renderer>();var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);var c=(BoxCollider)w.workCollider;c.center=w.transform.InverseTransformPoint(b.center);c.size=new Vector3(Mathf.Max(.5f,b.size.x),Mathf.Max(.3f,b.size.y),Mathf.Max(.5f,b.size.z));EditorUtility.SetDirty(c);
        }
        foreach(var v in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None)){v.sharedProfile=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Game/Rendering/ForestAtmosphere.asset");EditorUtility.SetDirty(v);}
    }
    [MenuItem("Forest/Nature/Apply Asset Quality and Natural Scatter")]
    public static string Apply()
    {
        checks.Clear();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        Check(!Application.isPlaying&&scene.path=="Assets/Scenes/Gameplay/ForestPlayground.unity","Saved forest gameplay scene is in edit mode");
        Check(GameObject.Find("Nature Quality Dressing")==null,"Quality pass not already applied");
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();Check(game!=null&&game.trees.Length==258&&game.story!=null,"258 existing targets and resident story connected");
        EditorSceneManager.SaveScene(scene);if(!File.Exists(Source+"/ForestPlayground.before-nature.unity"))File.Copy(scene.path,Source+"/ForestPlayground.before-nature.unity",false);
        if(File.Exists(game.checkpoint.SavePath)&&!File.Exists(Source+"/checkpoint-before-nature.json"))File.Copy(game.checkpoint.SavePath,Source+"/checkpoint-before-nature.json",false);
        string[] ids=game.trees.Select(w=>ForestCheckpoint.StableId(w.transform)).ToArray();
        var prefabs=ImportAssets();var decoration=new GameObject("Nature Quality Dressing");
        var random=new System.Random(11049);var points=new List<Vector2>();var placements=new List<Placement>();
        foreach(var w in game.trees)foreach(var c in w.GetComponentsInChildren<Collider>(true))c.enabled=false;
        Physics.SyncTransforms();
        var centers=new[]{new Vector2(-226,-70),new Vector2(-190,-48),new Vector2(-126,-70),new Vector2(-92,-38),new Vector2(-219,36),new Vector2(-171,60),new Vector2(-115,46),new Vector2(-248,77),new Vector2(-239,-11),new Vector2(-148,94)};
        int index=0;
        foreach(var w in game.trees.Where(w=>w.kind==ForestWorkTree.WorkKind.Tree))
        {
            Vector2 p=Vector2.zero;bool found=false;
            for(int attempt=0;attempt<20000;attempt++)
            {
                var center=centers[random.Next(centers.Length)];double a=random.NextDouble()*Math.PI*2,radius=Math.Sqrt(random.NextDouble())*(attempt<6000?26:42);
                p=center+new Vector2((float)Math.Cos(a),(float)Math.Sin(a))*(float)radius;
                float trail=39+13*Mathf.Sin((p.x+230)*.027f);
                if(p.x<-273||p.x>-77||p.y<-105||p.y>111||Mathf.Abs(p.y)<7||Mathf.Abs(p.y-trail)<2.3f||points.Any(q=>Vector2.Distance(p,q)<5.8f))continue;
                found=true;break;
            }
            Check(found,"Natural tree position "+index);points.Add(p);int variant=index%3;float scale=RandomRange(random,.82f,1.18f),yaw=RandomRange(random,0,360);
            ReplaceVisual(w,prefabs["NQ_Tree_"+variant],new Vector3(p.x,Ground(p.x,p.y)-.035f,p.y),yaw,scale);
            w.GetComponent<ForestResourceYield>().dropPrefab=prefabs["NQ_Drop_Wood"];
            placements.Add(new Placement{id=ids[Array.IndexOf(game.trees,w)],model="NQ_Tree_"+variant,position=w.transform.position,yaw=yaw,scale=Vector3.one*scale});index++;
        }
        Vector2[] orePositions={new Vector2(-13,148),new Vector2(11,153),new Vector2(-4.4f,164),new Vector2(4.1f,176),new Vector2(-3.9f,188),new Vector2(4.4f,158)};
        index=0;
        foreach(var w in game.trees.Where(w=>w.kind==ForestWorkTree.WorkKind.Ore))
        {
            Vector2 p=orePositions[index];float yaw=RandomRange(random,0,360),scale=RandomRange(random,.8f,1.1f);string model="NQ_Ore_"+(index%4);
            ReplaceVisual(w,prefabs[model],new Vector3(p.x,Ground(p.x,p.y,index>=2)-.03f,p.y),yaw,scale);w.GetComponent<ForestResourceYield>().dropPrefab=prefabs["NQ_Drop_Stone"];
            placements.Add(new Placement{id=ids[Array.IndexOf(game.trees,w)],model=model,position=w.transform.position,yaw=yaw,scale=Vector3.one*scale});index++;
        }
        var oldBeds=GameObject.Find("VIS_EastFarmBeds");if(oldBeds!=null)oldBeds.SetActive(false);
        ForestResource[] crops={ForestResource.Carrot,ForestResource.Corn,ForestResource.Pumpkin,ForestResource.Tomato,ForestResource.Turnip,ForestResource.Eggplant};
        for(int crop=0;crop<6;crop++)
        {
            string name=crops[crop].ToString();var works=game.trees.Where(w=>w.GetComponent<ForestCropWork>()!=null&&w.GetComponent<ForestResourceYield>().item==crops[crop]).ToArray();
            float cx=123+crop%3*26,cz=crop<3?-24:24;
            var soil=GameObject.CreatePrimitive(PrimitiveType.Cube);soil.name=name+" · cultivated bed";soil.transform.SetParent(decoration.transform);soil.transform.position=new Vector3(cx,1.025f,cz);soil.transform.localScale=new Vector3(17,.05f,12);soil.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/World/SpringVillage/Materials/SV_Soil.mat");UnityEngine.Object.DestroyImmediate(soil.GetComponent<Collider>());
            for(int i=0;i<works.Length;i++)
            {
                var w=works[i];float x=cx-6.3f+i%4*4.2f+RandomRange(random,-.35f,.35f),z=cz-3.5f+i/4*3.5f+RandomRange(random,-.35f,.35f),yaw=RandomRange(random,0,360),scale=RandomRange(random,.85f,1.16f);
                ReplaceVisual(w,prefabs["NQ_"+name+"_Plant"],new Vector3(x,1.06f,z),yaw,scale);w.GetComponent<ForestResourceYield>().dropPrefab=prefabs["NQ_"+name+"_Fruit"];
                placements.Add(new Placement{id=ids[Array.IndexOf(game.trees,w)],model="NQ_"+name+"_Plant",position=w.transform.position,yaw=yaw,scale=Vector3.one*scale});
                // Companion plants share the work root, so the complete patch disappears on harvest.
                for(int k=0;k<2;k++)
                {
                    var companion=(GameObject)PrefabUtility.InstantiatePrefab(prefabs["NQ_"+name+"_Plant"]);companion.transform.SetParent(w.visual.transform,false);companion.transform.localPosition=new Vector3(k==0?-.65f:.65f,0,RandomRange(random,-.35f,.35f));companion.transform.localRotation=Quaternion.Euler(0,RandomRange(random,0,360),0);companion.transform.localScale=Vector3.one*RandomRange(random,.64f,.87f);
                }
            }
            var label=new GameObject(name+" · crop sign");label.transform.SetParent(decoration.transform);label.transform.position=new Vector3(cx,2,cz-7);var text=label.AddComponent<TextMesh>();text.text=ForestResourceInventory.Name(crops[crop]);text.characterSize=.09f;text.fontSize=48;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(.9f,.86f,.61f);label.AddComponent<ForestNpcLabel>();
        }
        // Rocks, ferns and fallen wood mix through gaps; the main road and winding trail stay clear.
        string[] floorProps={"FEP_45_FernPatch","FEP_46_Bush","FEP_47_MushroomPatch","FEP_35_TreeStump"};
        for(int i=0;i<190;i++)
        {
            var center=points[random.Next(points.Count)];var p=center+new Vector2(RandomRange(random,-3.5f,3.5f),RandomRange(random,-3.5f,3.5f));float trail=39+13*Mathf.Sin((p.x+230)*.027f);
            if(Mathf.Abs(p.y)<8||Mathf.Abs(p.y-trail)<2.3f||points.Any(q=>Vector2.Distance(p,q)<1.5f))continue;
            GameObject prefab=i%7==0?prefabs["NQ_Ore_2"]:AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/ForestEssentials50/Prefabs/"+floorProps[i%4]+".prefab");
            if(prefab==null)continue;float scale=i%7==0?RandomRange(random,.22f,.55f):RandomRange(random,.6f,1.4f);
            var o=Spawn(prefab,decoration.transform,new Vector3(p.x,Ground(p.x,p.y),p.y),Quaternion.Euler(0,RandomRange(random,0,360),0),Vector3.one*scale);o.name="Forest floor · "+i;
        }
        for(int i=0;i<26;i++)
        {
            float x=(i%2==0?-1:1)*RandomRange(random,17,28),z=RandomRange(random,141,204);var o=Spawn(prefabs["NQ_Ore_"+(i%4)],decoration.transform,new Vector3(x,Ground(x,z)-.12f,z),Quaternion.Euler(RandomRange(random,-12,12),RandomRange(random,0,360),0),Vector3.one*RandomRange(random,.7f,2.3f));o.name="Mine outcrop · "+i;
        }
        Check(game.trees.Select(w=>ForestCheckpoint.StableId(w.transform)).SequenceEqual(ids),"All existing work IDs and save connections preserved");
        Check(game.trees.All(w=>w.visual!=w.gameObject&&w.workCollider!=null&&w.GetComponent<ForestResourceYield>().dropPrefab!=null),"258 independent visuals, colliders and asset drop prefabs connected");
        Check(points.All(p=>Mathf.Abs(p.y)>7),"Main west road remains clear of trees");
        Check(points.Select(p=>Mathf.RoundToInt(p.x*100)).Distinct().Count()>160,"Tree coordinates do not form straight repeated columns");
        Check(points.Select(p=>Mathf.RoundToInt(p.y*100)).Distinct().Count()>160,"Tree coordinates do not form straight repeated rows");
        foreach(var w in game.trees)EditorUtility.SetDirty(w.GetComponent<ForestResourceYield>());
        FinishVisuals();
        File.WriteAllText(Source+"/placement-report.json",JsonUtility.ToJson(new Report{checks=checks.ToArray(),work=placements.ToArray()},true));
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Nature quality applied: 3 tree variants with LODs; 180 irregular clustered trees; 4 rock/ore variants and scattered entrance outcrops; 6 compact crop gardens; model-based drops; all 258 work IDs preserved.";
    }
}
