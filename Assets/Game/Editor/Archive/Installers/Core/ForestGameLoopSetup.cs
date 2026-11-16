using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestGameLoopSetup
{
    [MenuItem("Forest/Apply Game Loop and UI")]
    public static void Apply()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(Application.isPlaying||scene.isDirty||scene.name!="ForestPlayground")throw new InvalidOperationException("Open the saved gameplay scene in edit mode.");
        if(UnityEngine.Object.FindFirstObjectByType<ForestGameSession>()!=null)return;
        var player=UnityEngine.Object.FindFirstObjectByType<ForestPlayerController>();
        var tool=player.GetComponent<ForestFirstPersonTool>();var view=player.GetComponent<ForestFirstPersonView>();
        var root=new GameObject("Game Systems");var game=root.AddComponent<ForestGameSession>();
        game.player=player;game.tool=tool;game.view=view;game.pickup=UnityEngine.Object.FindFirstObjectByType<ForestToolPickup>();
        player.game=game;tool.game=game;view.game=game;
        var oldHUD=player.GetComponent<ForestControlsHUD>();if(oldHUD!=null)oldHUD.enabled=false;
        root.AddComponent<ForestGameUI>().game=game;
        game.toolModels=new GameObject[8];game.toolModels[0]=tool.heldTool;
        var paths=new[]{"pickaxe","hoe","hammer","shovel","axe"};
        var upgradeMat=new Material(Shader.Find("Universal Render Pipeline/Lit"));upgradeMat.name="Improved Axe Metal";
        upgradeMat.SetColor("_BaseColor",new Color(.26f,.37f,.31f));upgradeMat.SetFloat("_Metallic",.6f);upgradeMat.SetFloat("_Smoothness",.3f);
        AssetDatabase.CreateAsset(upgradeMat,"Assets/Game/Materials/ImprovedAxe.mat");
        for(int i=1;i<=5;i++)
        {
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Props/Veresen/BasicTools/Prefabs/"+paths[i-1]+".prefab"));
            model.name="Held "+game.toolNames[i];model.transform.SetParent(tool.toolPivot,false);model.transform.localScale=Vector3.one*.65f;
            foreach(var child in model.GetComponentsInChildren<Transform>())child.gameObject.layer=2;
            foreach(var collider in model.GetComponentsInChildren<Collider>())collider.enabled=false;
            if(i==5)
            {
                model.transform.localScale=Vector3.one*.72f;
                foreach(var renderer in model.GetComponentsInChildren<Renderer>())
                {
                    var mats=renderer.sharedMaterials;
                    for(int j=0;j<mats.Length;j++)if(mats[j]!=null&&mats[j].name.ToLower().Contains("metal"))mats[j]=upgradeMat;
                    renderer.sharedMaterials=mats;
                }
            }
            model.SetActive(false);game.toolModels[i]=model;
        }
        var jobs=new GameObject("Work Trees");var trees=new System.Collections.Generic.List<ForestWorkTree>();
        var sourceTree=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Environment/FantasyForest/Meshes/Prefabs/tree_1.prefab");
        var spawn=player.transform.position;
        var offsets=new[]{new Vector3(-2,0,4),new Vector3(2,0,5),new Vector3(-4,0,8),new Vector3(4,0,9)};
        for(int i=0;i<offsets.Length;i++)
        {
            var position=spawn+offsets[i];position.y=Terrain.activeTerrain.SampleHeight(position)+Terrain.activeTerrain.transform.position.y;
            var job=new GameObject("Work Tree "+(i+1));job.transform.SetParent(jobs.transform);job.transform.position=position;
            var tree=job.AddComponent<ForestWorkTree>();tree.game=game;
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(sourceTree);visual.transform.SetParent(job.transform,false);visual.name="Tree Visual";
            visual.transform.localScale=Vector3.one*.55f;
            foreach(var collider in visual.GetComponentsInChildren<Collider>())collider.enabled=false;
            tree.visual=visual;
            var hitbox=job.AddComponent<CapsuleCollider>();hitbox.center=new Vector3(0,1.4f,0);hitbox.height=2.8f;hitbox.radius=.38f;tree.workCollider=hitbox;
            trees.Add(tree);
        }
        game.trees=trees.ToArray();
        // Cross-scene references stay in the scene; update the reusable player instance as well.
        PrefabUtility.RecordPrefabInstancePropertyModifications(player);
        PrefabUtility.RecordPrefabInstancePropertyModifications(tool);
        PrefabUtility.RecordPrefabInstancePropertyModifications(view);
        if(oldHUD!=null)PrefabUtility.RecordPrefabInstancePropertyModifications(oldHUD);
        ForestComponentSetup.ConfigureScene(scene);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
}
