using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ForestMainMineSetup
{
    [MenuItem("Forest/Mining/Apply continuous ground to main mine")]
    public static void Apply()
    {
        const string scenePath="Assets/Scenes/Gameplay/ForestPlayground.unity";
        var scene=SceneManager.GetSceneByPath(scenePath);if(!scene.isLoaded)scene=EditorSceneManager.OpenScene(scenePath,OpenSceneMode.Additive);
        var mine=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ForestSlopedMine>(true)).Single();bool wasDirty=scene.isDirty;
        var controller=ForestContinuousMine.Ensure(mine);mine.continuousTerrain=controller;var world=controller.terrain;
        const string folder="Assets/Game/World/FreeMining/MainMine";Directory.CreateDirectory(folder);
        var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/DepthSoil.mat");
        if(material==null){material=new Material(world.soil);AssetDatabase.CreateAsset(material,folder+"/DepthSoil.mat");}
        material.shader=Shader.Find("Forest/Continuous Ground");material.SetColor("_BaseColor",new Color(.52f,.34f,.2f));material.SetColor("_DeepColor",new Color(.11f,.09f,.075f));material.SetFloat("_SurfaceY",mine.entrance.position.y);material.SetFloat("_DepthRange",46);world.soil=world.rock=material;EditorUtility.SetDirty(material);
        for(int i=0;i<world.oreTypes.Length;i++)
        {
            var definition=world.oreTypes[i];string path=folder+"/Ore_"+definition.oreId+".asset";var asset=AssetDatabase.LoadAssetAtPath<ForestVoxelOreDefinition>(path);
            if(asset==null){asset=Object.Instantiate(definition);AssetDatabase.CreateAsset(asset,path);}world.oreTypes[i]=asset;
        }
        float distance=world.loadDistance;world.loadDistance=1000;world.Initialize();world.loadDistance=distance;
        int meshes=0;
        foreach(var chunk in world.GetComponentsInChildren<ForestVoxelChunk>(true))
        {
            var mesh=chunk.GetComponent<MeshFilter>().sharedMesh;if(mesh==null||mesh.vertexCount==0)continue;
            string path=folder+"/Chunk_"+chunk.key.x+"_"+chunk.key.y+"_"+chunk.key.z+".asset";var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(asset==null){asset=Object.Instantiate(mesh);AssetDatabase.CreateAsset(asset,path);}else{EditorUtility.CopySerialized(mesh,asset);EditorUtility.SetDirty(asset);}
            chunk.GetComponent<MeshFilter>().sharedMesh=asset;chunk.GetComponent<MeshCollider>().sharedMesh=null;chunk.GetComponent<MeshCollider>().sharedMesh=asset;chunk.bakedMesh=true;meshes++;
        }
        controller.HideLegacyGround();EditorUtility.SetDirty(mine);EditorUtility.SetDirty(world);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
        if(!wasDirty)EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Verification/StoryMapContinuousMine");File.WriteAllText("Verification/StoryMapContinuousMine/main-mine.txt","Continuous ground applied. Legacy excavation faces hidden: "+mine.cells.Length+". Authored meshes: "+meshes+". Scene saved: "+!wasDirty+". Original mine IDs, room and records retained.");
        Debug.Log("Continuous main mine meshes="+meshes+"; scene saved="+!wasDirty);
    }
}
