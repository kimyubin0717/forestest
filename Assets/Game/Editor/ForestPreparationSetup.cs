using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestPreparationSetup
{
    static Material earth;
    static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, bool collider = false)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name;
        obj.transform.SetParent(parent,false); obj.transform.localPosition = position; obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = earth;
        if(!collider) UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }
    static ForestWorkTree Prepare(ForestGameSession game, string name, Vector3 p)
    {
        var root = new GameObject(name); root.transform.position = p;
        root.transform.SetParent(GameObject.Find("Expanded Work Zones").transform);
        var job = root.AddComponent<ForestWorkTree>(); job.game = game; job.kind = ForestWorkTree.WorkKind.Digging;
        job.needsShovelPreparation = true; job.preparationOnly = true; job.preparationName = name; job.requiredHits = 3;
        job.visual = Cube("Unprepared Earth",root.transform,new Vector3(0,.3f,0),new Vector3(2,.6f,2));
        var box = root.AddComponent<BoxCollider>(); box.center = Vector3.up*.3f; box.size = new Vector3(2,.6f,2); job.workCollider = box;
        job.preparedVisual = Cube("Level Ground",root.transform,Vector3.up*.025f,new Vector3(2,.05f,2)); job.preparedVisual.SetActive(false);
        return job;
    }
    public static string Apply()
    {
        if(EditorApplication.isPlaying) return "Stop play mode first";
        var game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
        if(GameObject.Find("집터 평탄화") != null) return "Already applied";
        earth = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/DiggingEarth.mat");
        var source = game.trees.First(x=>x.kind == ForestWorkTree.WorkKind.Tree).visual.GetComponentsInChildren<MeshFilter>().First(x=>x.sharedMesh.name.Contains("LOD0"));
        var bark = new Mesh(); bark.name = "Tree Bark Collision"; bark.vertices = source.sharedMesh.vertices; bark.triangles = source.sharedMesh.GetTriangles(0); bark.RecalculateBounds();
        AssetDatabase.CreateAsset(bark,"Assets/Game/Models/TreeBarkCollision.asset");
        foreach(var tree in game.trees.Where(x=>x.kind == ForestWorkTree.WorkKind.Tree))
        {
            tree.workCollider.enabled = false;
            var filter = tree.visual.GetComponentsInChildren<MeshFilter>().First(x=>x.sharedMesh.name.Contains("LOD0"));
            var obj = new GameObject("Actual Bark Collider"); obj.transform.SetParent(filter.transform,false);
            var shape = obj.AddComponent<MeshCollider>(); shape.sharedMesh = bark; tree.workCollider = shape;
        }
        foreach(var soil in game.trees.Where(x=>x.kind == ForestWorkTree.WorkKind.Soil))
        {
            soil.needsShovelPreparation = true; soil.preparationName = "밭 파내기·평탄화"; soil.requiredHits = 3;
            soil.preparedVisual = Cube("Flattened Soil",soil.transform,Vector3.up*.04f,new Vector3(2,.08f,2)); soil.preparedVisual.SetActive(false);
            var farmland = new GameObject("Finished Farmland"); farmland.transform.SetParent(soil.transform,false);
            Cube("Farm Base",farmland.transform,Vector3.up*.025f,new Vector3(2,.05f,2));
            for(int i=0;i<5;i++) Cube("Cultivated Ridge",farmland.transform,new Vector3(-.8f+i*.4f,.10f,0),new Vector3(.2f,.15f,1.9f));
            soil.finishedVisual = farmland; farmland.SetActive(false);
        }
        var terrain = Terrain.activeTerrain;
        var house = Prepare(game,"집터 평탄화",new Vector3(25,0,93)); house.transform.position += Vector3.up*terrain.SampleHeight(house.transform.position);
        var foundation = new GameObject("Prepared House Foundation"); foundation.transform.SetParent(house.transform,false);
        Cube("Foundation",foundation.transform,new Vector3(0,.08f,3),new Vector3(5,.16f,4),true);
        foundation.SetActive(false); house.unlockObjects = new[]{foundation};
        foreach(var bench in game.trees.Where(x=>x.kind == ForestWorkTree.WorkKind.Carpentry)) bench.prerequisite = house;
        var mine = Prepare(game,"채광 진입부 굴착",new Vector3(88,0,31)); mine.transform.position += Vector3.up*terrain.SampleHeight(mine.transform.position);
        var data = terrain.terrainData; int resolution = data.holesResolution;
        var holes = data.GetHoles(0,0,resolution,resolution);
        for(int z=0;z<resolution;z++) for(int x=0;x<resolution;x++)
        {
            float wx=terrain.transform.position.x+(x+.5f)*data.size.x/resolution;
            float wz=terrain.transform.position.z+(z+.5f)*data.size.z/resolution;
            if(wx>79 && wx<96 && wz>32 && wz<43) holes[z,x]=false;
        }
        data.SetHoles(0,0,holes);
        var pit = new GameObject("Mining Pit"); pit.transform.position = new Vector3(87.5f,terrain.SampleHeight(new Vector3(88,0,35)),37.5f);
        pit.transform.SetParent(game.zones[1].transform);
        Cube("Pit Floor",pit.transform,new Vector3(0,-1.95f,0),new Vector3(17,.3f,11),true);
        Cube("West Wall",pit.transform,new Vector3(-8.6f,-.85f,0),new Vector3(.3f,2,11),true);
        Cube("East Wall",pit.transform,new Vector3(8.6f,-.85f,0),new Vector3(.3f,2,11),true);
        Cube("Back Wall",pit.transform,new Vector3(0,-.85f,5.6f),new Vector3(17,2,.3f),true);
        for(int i=0;i<7;i++) Cube("Descending Step "+i,pit.transform,new Vector3(.5f,-.15f-i*.25f,-5.3f+i*.5f),new Vector3(3,.3f,.55f),true);
        var cover = Cube("Soil Before Excavation",pit.transform,new Vector3(0,-.1f,0),new Vector3(17,.25f,11),true);
        // The full soil cover is removed only after the entrance has been excavated.
        var controller = mine.gameObject.AddComponent<ForestPreparationCover>(); controller.preparation = mine; controller.cover = cover;
        foreach(var ore in game.trees.Where(x=>x.kind == ForestWorkTree.WorkKind.Ore))
        { ore.prerequisite = mine; var p=ore.transform.position; p.y=pit.transform.position.y-1.8f; ore.transform.position=p; }
        game.trees = game.trees.Concat(new[]{house,mine}).ToArray();
        game.zones[1].toolHint = "5 삽으로 진입부 굴착 → 내려가서 2 곡괭이";
        game.zones[2].toolHint = "5 삽으로 평탄화 → 3 괭이로 농경지";
        game.zones[3].toolHint = "5 삽으로 집터 평탄화 → 4 망치";
        game.tool.contactLimiter.movementStep=.012f; game.tool.contactLimiter.angleStep=2; game.tool.contactLimiter.separation=.015f;
        ForestComponentSetup.ConfigureScene(game.gameObject.scene);
        EditorUtility.SetDirty(data); EditorSceneManager.MarkSceneDirty(game.gameObject.scene); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(game.gameObject.scene);
        return "115 bark colliders; 4 staged farm plots; house and descending mine preparation added";
    }
}
