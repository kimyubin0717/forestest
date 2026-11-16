using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestImpactSetup
{
    private const string Folder="Assets/Game/Models/Prototypes";
    private static Material Material(string name,Color color,float metallic=0)
    {
        string path="Assets/Game/Materials/"+name+".mat";
        var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing!=null)return existing;
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name=name;
        mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.15f);mat.SetFloat("_Metallic",metallic);
        AssetDatabase.CreateAsset(mat,path);return mat;
    }
    private static Mesh RockMesh(string name,int seed)
    {
        string path=Folder+"/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing!=null)return existing;
        float t=(1+Mathf.Sqrt(5))/2;
        var points=new[]{new Vector3(-1,t,0),new Vector3(1,t,0),new Vector3(-1,-t,0),new Vector3(1,-t,0),new Vector3(0,-1,t),new Vector3(0,1,t),new Vector3(0,-1,-t),new Vector3(0,1,-t),new Vector3(t,0,-1),new Vector3(t,0,1),new Vector3(-t,0,-1),new Vector3(-t,0,1)};
        var faces=new[]{0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
        var random=new System.Random(seed);
        for(int i=0;i<points.Length;i++)points[i]=points[i].normalized*(.82f+(float)random.NextDouble()*.35f);
        var vertices=new Vector3[faces.Length];var indices=new int[faces.Length];var uv=new Vector2[faces.Length];
        for(int i=0;i<faces.Length;i++){vertices[i]=points[faces[i]];indices[i]=i;uv[i]=new Vector2(vertices[i].x,vertices[i].z);}
        var mesh=new Mesh();mesh.name=name;mesh.vertices=vertices;mesh.triangles=indices;mesh.uv=uv;mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    private static GameObject Part(string name,Transform parent,Mesh mesh,Material mat,Vector3 position,Vector3 scale)
    {
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.transform.localScale=scale;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=mat;return obj;
    }
    [MenuItem("Forest/Apply Mining and Impact Feedback")]
    public static void Apply()
    {
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
        if(Application.isPlaying||game.gameObject.scene.isDirty)throw new InvalidOperationException("Use the saved gameplay scene in edit mode.");
        if(game.tool.feedback!=null)return;
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Game/Models","Prototypes");
        var rock=RockMesh("LowPolyOreRock",31);var shard=RockMesh("LowPolyChip",9);
        var stone=Material("PrototypeStone",new Color(.26f,.30f,.31f));
        var ore=Material("PrototypeOreCrystal",new Color(.18f,.61f,.64f),.6f);
        var wood=Material("WoodChips",new Color(.61f,.35f,.13f));
        var dirt=Material("SoilChips",new Color(.25f,.13f,.055f));
        var spark=Material("ImpactSpark",new Color(1,.69f,.18f),.2f);spark.EnableKeyword("_EMISSION");spark.SetColor("_EmissionColor",new Color(2,1,.2f));
        var feedback=game.gameObject.AddComponent<ForestImpactFeedback>();feedback.debrisMesh=shard;feedback.woodMaterial=wood;feedback.stoneMaterial=stone;feedback.soilMaterial=dirt;feedback.sparkMaterial=spark;
        game.tool.feedback=feedback;
        var parent=new GameObject("Prototype Work Models");var targets=game.trees.ToList();
        var spawn=game.player.transform.position;
        for(int i=0;i<2;i++)
        {
            var pos=spawn+new Vector3(i==0?0:5,0,i==0?7:4);
            pos.y=Terrain.activeTerrain.SampleHeight(pos)+Terrain.activeTerrain.transform.position.y;
            var job=new GameObject("Ore Work "+(i+1));job.transform.SetParent(parent.transform);job.transform.position=pos;
            var target=job.AddComponent<ForestWorkTree>();target.kind=ForestWorkTree.WorkKind.Ore;target.game=game;target.requiredHits=4;target.reward=700;
            var visual=new GameObject("Low Poly Ore");visual.transform.SetParent(job.transform,false);
            Part("Rock",visual.transform,rock,stone,new Vector3(0,.55f,0),new Vector3(.82f,.65f,.85f));
            for(int j=0;j<4;j++)
            {
                float angle=j*Mathf.PI*.5f;
                var crystal=Part("Ore Vein "+j,visual.transform,shard,ore,new Vector3(Mathf.Cos(angle)*.5f,.55f+j*.1f,Mathf.Sin(angle)*.5f),new Vector3(.15f,.28f,.16f));
                crystal.transform.localRotation=Quaternion.Euler(j*18,j*65,25);
            }
            target.visual=visual;var collider=job.AddComponent<SphereCollider>();collider.center=new Vector3(0,.6f,0);collider.radius=.8f;target.workCollider=collider;
            targets.Add(target);
            if(i==0)PrefabUtility.SaveAsPrefabAsset(visual,"Assets/Game/Prefabs/PrototypeOre.prefab");
        }
        {
            var pos=spawn+new Vector3(-5,0,3);pos.y=Terrain.activeTerrain.SampleHeight(pos)+Terrain.activeTerrain.transform.position.y;
            var job=new GameObject("Soil Work");job.transform.SetParent(parent.transform);job.transform.position=pos;
            var target=job.AddComponent<ForestWorkTree>();target.kind=ForestWorkTree.WorkKind.Soil;target.game=game;target.requiredHits=3;target.reward=450;
            var visual=new GameObject("Soil Plot");visual.transform.SetParent(job.transform,false);
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);var mesh=cube.GetComponent<MeshFilter>().sharedMesh;UnityEngine.Object.DestroyImmediate(cube);
            Part("Soil",visual.transform,mesh,dirt,new Vector3(0,.045f,0),new Vector3(1.7f,.09f,1.7f));
            for(int i=0;i<5;i++)Part("Soil Ridge "+i,visual.transform,shard,wood,new Vector3(-.6f+i*.3f,.10f,0),new Vector3(.045f,.03f,.75f));
            target.visual=visual;var collider=job.AddComponent<BoxCollider>();collider.center=new Vector3(0,.09f,0);collider.size=new Vector3(1.8f,.2f,1.8f);target.workCollider=collider;
            targets.Add(target);PrefabUtility.SaveAsPrefabAsset(visual,"Assets/Game/Prefabs/PrototypeSoil.prefab");
        }
        game.trees=targets.ToArray();game.GetComponent<ForestGameUI>().uiScale=.78f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(game.tool);
        ForestComponentSetup.ConfigureScene(game.gameObject.scene);
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);EditorSceneManager.SaveScene(game.gameObject.scene);AssetDatabase.SaveAssets();
    }
}
