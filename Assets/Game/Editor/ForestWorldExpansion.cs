using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestWorldExpansion
{
    private static readonly Vector3 Hub=new Vector3(58,0,58);
    private static readonly Vector3[] Centers={new Vector3(25,0,38),new Vector3(88,0,30),new Vector3(86,0,78),new Vector3(25,0,90),new Vector3(60,0,101)};
    private static Vector3 Ground(Vector3 p){p.y=Terrain.activeTerrain.SampleHeight(p)+Terrain.activeTerrain.transform.position.y;return p;}
    private static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b){var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude));}
    private static bool Path(float x,float z){var p=new Vector2(x,z);return Centers.Any(c=>SegmentDistance(p,new Vector2(Hub.x,Hub.z),new Vector2(c.x,c.z))<2.1f)||Vector2.Distance(p,new Vector2(Hub.x,Hub.z))<5;}
    private static Material Mat(string name,Color color)
    {
        var path="Assets/Game/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat!=null)return mat;
        mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name=name;mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.1f);AssetDatabase.CreateAsset(mat,path);return mat;
    }
    private static GameObject Cube(string name,Transform parent,Vector3 position,Vector3 scale,Material material)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.transform.localScale=scale;obj.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());return obj;
    }
    private static void Tree(List<ForestWorkTree> jobs,Transform parent,ForestGameSession game,GameObject prefab,Vector3 position,float width,float height,float angle,int index)
    {
        var root=new GameObject("Interactive Tree "+index);root.transform.SetParent(parent);root.transform.position=Ground(position);root.transform.rotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(prefab);visual.transform.SetParent(root.transform,false);visual.transform.localScale=new Vector3(width,height,width);
        foreach(var c in visual.GetComponentsInChildren<Collider>())c.enabled=false;
        var job=root.AddComponent<ForestWorkTree>();job.game=game;job.kind=ForestWorkTree.WorkKind.Tree;job.visual=visual;job.renewDelay=35;
        var trunk=root.AddComponent<CapsuleCollider>();trunk.radius=.42f*width;trunk.height=5.8f*height;trunk.center=Vector3.up*trunk.height*.5f;job.workCollider=trunk;jobs.Add(job);
    }
    [MenuItem("Forest/Expand World and Tool Zones")]
    public static void Apply()
    {
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();var scene=game.gameObject.scene;
        if(Application.isPlaying||scene.isDirty)throw new InvalidOperationException("Use the saved gameplay scene in edit mode.");
        if(GameObject.Find("Expanded Work Zones")!=null)return;
        var terrain=Terrain.activeTerrain;var original=terrain.terrainData;
        var instances=original.treeInstances;var prototypes=original.treePrototypes;
        var data=UnityEngine.Object.Instantiate(original);data.name="Expanded Forest Ground";
        var originalHeights=original.GetHeights(0,0,513,513);data.heightmapResolution=1025;data.size=new Vector3(120,600,120);
        var heights=new float[1025,1025];
        for(int z=0;z<1025;z++)for(int x=0;x<1025;x++)
        {
            float h=originalHeights[Mathf.Min(z,512),Mathf.Min(x,512)];
            if(x>512||z>512)h+=Mathf.PerlinNoise(x*.014f,z*.014f)*.0012f;
            heights[z,x]=h;
        }
        data.SetHeights(0,0,heights);data.treeInstances=new TreeInstance[0];
        int alpha=1024;var originalAlpha=original.GetAlphamaps(0,0,alpha,alpha);var colors=new float[alpha,alpha,original.alphamapLayers];
        for(int z=0;z<alpha;z++)for(int x=0;x<alpha;x++)
        {
            bool path=Path(x*120f/(alpha-1),z*120f/(alpha-1));
            for(int layer=0;layer<original.alphamapLayers;layer++)colors[z,x,layer]=path?(layer==1?1:0):(x<512&&z<512?originalAlpha[z*2,x*2,layer]:(layer==0?1:0));
        }
        data.SetAlphamaps(0,0,colors);
        for(int layer=0;layer<original.detailPrototypes.Length;layer++)
        {
            var source=original.GetDetailLayer(0,0,1024,1024,layer);var details=new int[1024,1024];
            for(int z=0;z<1024;z++)for(int x=0;x<1024;x++)
            {
                if(Path(x*120f/1023,z*120f/1023))continue;
                details[z,x]=x<512&&z<512?source[z*2,x*2]:((x+z)%5==0&&Mathf.PerlinNoise(x*.025f,z*.025f)>.35f?1:0);
            }
            data.SetDetailLayer(0,0,layer,details);
        }
        AssetDatabase.CreateAsset(data,"Assets/Game/Terrain/ExpandedForestGround.asset");terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;
        var world=new GameObject("Expanded Work Zones");var forest=new GameObject("Interactive Forest");forest.transform.SetParent(world.transform);
        var jobs=new List<ForestWorkTree>();
        foreach(var old in game.trees)
        {
            if(old.kind==ForestWorkTree.WorkKind.Tree)Undo.DestroyObjectImmediate(old.gameObject);else jobs.Add(old);
        }
        for(int i=0;i<instances.Length;i++)
        {
            var tree=instances[i];var p=Vector3.Scale(tree.position,original.size)+terrain.transform.position;
            Tree(jobs,forest.transform,game,prototypes[tree.prototypeIndex].prefab,p,tree.widthScale,tree.heightScale,tree.rotation,i+1);
        }
        var random=new System.Random(33);
        for(int i=0;i<36;i++)
        {
            var p=new Vector3(8+(float)random.NextDouble()*38,0,62+(float)random.NextDouble()*14);
            if(Path(p.x,p.z))continue;
            float scale=.48f+(float)random.NextDouble()*.22f;
            Tree(jobs,forest.transform,game,prototypes[0].prefab,p,scale,scale,(float)random.NextDouble()*Mathf.PI*2,instances.Length+i+1);
        }
        var zoneNames=new[]{"벌목 구역","채광 구역","농사 구역","목공 구역","굴착 구역"};
        var hints=new[]{"1 도끼 / 6 개량 도끼","2 곡괭이","3 괭이","4 망치","5 삽"};
        var palette=new[]{new Color(.36f,.56f,.29f),new Color(.24f,.55f,.65f),new Color(.64f,.48f,.22f),new Color(.71f,.38f,.22f),new Color(.47f,.38f,.28f)};
        game.zones=new ForestWorkZone[5];
        for(int i=0;i<5;i++)
        {
            var zone=new GameObject(zoneNames[i]);zone.transform.SetParent(world.transform);zone.transform.position=Ground(Centers[i]);
            var marker=zone.AddComponent<ForestWorkZone>();marker.displayName=zoneNames[i];marker.toolHint=hints[i];marker.color=palette[i];marker.radius=20;game.zones[i]=marker;
            var mat=Mat("ZoneMarker"+i,palette[i]);Cube("Sign Post",zone.transform,new Vector3(0,1.2f,0),new Vector3(.12f,2.4f,.12f),mat);Cube("Zone Sign",zone.transform,new Vector3(0,2.25f,0),new Vector3(2.2f,.65f,.13f),mat);
        }
        var ores=jobs.Where(j=>j.kind==ForestWorkTree.WorkKind.Ore).ToArray();var soils=jobs.Where(j=>j.kind==ForestWorkTree.WorkKind.Soil).ToArray();
        for(int i=0;i<6;i++)
        {
            var job=i<ores.Length?ores[i]:UnityEngine.Object.Instantiate(ores[0],world.transform);job.name="Mining Rock "+(i+1);job.game=game;job.transform.position=Ground(Centers[1]+new Vector3(-6+i%3*5,0,4+i/3*5));if(i>=ores.Length)jobs.Add(job);
            job.transform.SetParent(game.zones[1].transform,true);
        }
        for(int i=0;i<4;i++)
        {
            var job=i<soils.Length?soils[i]:UnityEngine.Object.Instantiate(soils[0],world.transform);job.name="Farm Plot "+(i+1);job.game=game;job.transform.position=Ground(Centers[2]+new Vector3(-4+i%2*5,0,4+i/2*5));if(i>=soils.Length)jobs.Add(job);
            job.transform.SetParent(game.zones[2].transform,true);
        }
        var wood=Mat("CarpentryWood",new Color(.58f,.33f,.12f));var dirt=Mat("DiggingEarth",new Color(.31f,.19f,.08f));
        for(int kind=3;kind<=4;kind++)for(int i=0;i<4;i++)
        {
            var root=new GameObject((kind==3?"Carpentry Bench ":"Digging Mound ")+(i+1));root.transform.SetParent(game.zones[kind].transform);root.transform.position=Ground(Centers[kind]+new Vector3(-4+i%2*5,0,4+i/2*5));
            var visual=new GameObject("Work Visual");visual.transform.SetParent(root.transform,false);
            var job=root.AddComponent<ForestWorkTree>();job.game=game;job.kind=(ForestWorkTree.WorkKind)kind;job.visual=visual;job.requiredHits=3;job.reward=500;
            if(kind==3)
            {
                Cube("Timber",visual.transform,new Vector3(0,.85f,0),new Vector3(1.4f,.22f,.65f),wood);
                Cube("Bench Legs",visual.transform,new Vector3(0,.36f,0),new Vector3(1.05f,.72f,.4f),wood);
            }
            else
            {
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Models/Prototypes/LowPolyOreRock.asset");var mound=new GameObject("Earth Mound");mound.transform.SetParent(visual.transform,false);mound.transform.localPosition=Vector3.up*.35f;mound.transform.localScale=new Vector3(.7f,.45f,.7f);mound.AddComponent<MeshFilter>().sharedMesh=mesh;mound.AddComponent<MeshRenderer>().sharedMaterial=dirt;
            }
            var box=root.AddComponent<BoxCollider>();box.center=Vector3.up*(kind==3?.55f:.35f);box.size=new Vector3(1.4f,kind==3?1.1f:.7f,.9f);job.workCollider=box;jobs.Add(job);
        }
        game.trees=jobs.ToArray();game.player.ResetPosition(Ground(Hub)+Vector3.up*.08f,Quaternion.identity);
        game.pickup.transform.position=Ground(Hub+Vector3.forward*2.1f)+Vector3.up*1.25f;
        var limiter=game.player.gameObject.AddComponent<ForestToolContactLimiter>();limiter.tool=game.tool;game.tool.contactLimiter=limiter;
        game.tool.pickaxeGripEuler=Vector3.zero;game.tool.pickaxeContactPoint=new Vector3(0,.48f,.39f);
        game.tool.viewCamera.farClipPlane=260;
        PrefabUtility.RecordPrefabInstancePropertyModifications(game.tool);PrefabUtility.RecordPrefabInstancePropertyModifications(game.player.transform);
        ForestComponentSetup.ConfigureScene(scene);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
}
