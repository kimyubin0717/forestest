using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestResourceWorldSetup
{
    [MenuItem("Forest/Resources/Apply NPC Inventory and Drops")]
    public static void Apply()
    {
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
        if(Application.isPlaying||game==null||game.gameObject.scene.isDirty)throw new InvalidOperationException("Use a saved gameplay scene in edit mode");
        if(game.resources==null)game.resources=game.player.GetComponent<ForestResourceInventory>()??game.player.gameObject.AddComponent<ForestResourceInventory>();
        var ui=game.GetComponent<ForestGameUI>();
        if(ui.inventoryPanel==null){var panel=new GameObject("Resource Inventory");panel.transform.SetParent(ui.transform,false);ui.inventoryPanel=panel.AddComponent<ForestInventoryUI>();ui.inventoryPanel.ui=ui;}
        var rig=game.tool.GetComponent<ForestTwoHandGrip>();
        rig.upperGrip=-.12f;rig.lowerGrip=-.12f;
        rig.leftArmOrigin=new Vector3(-.32f,-.43f,.06f);rig.rightArmOrigin=new Vector3(.32f,-.43f,.06f);
        game.tool.holdPosition = new Vector3(0f, -.28f, 1.10f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(rig);
        for(int i=0;i<game.inventory.efficiencies.Length;i++)game.inventory.efficiencies[i]=1;
        PrefabUtility.RecordPrefabInstancePropertyModifications(game.inventory);
        var targets=UnityEngine.Object.FindObjectsByType<ForestWorkTree>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        foreach(var target in targets)
        {
            target.requiredHits=20;
            if(target.kind==ForestWorkTree.WorkKind.Tree||target.kind==ForestWorkTree.WorkKind.Ore||target.kind==ForestWorkTree.WorkKind.Carpentry||target.kind==ForestWorkTree.WorkKind.Digging&&!target.preparationOnly)
            {
                var yield=target.GetComponent<ForestResourceYield>()??target.gameObject.AddComponent<ForestResourceYield>();
                yield.item=target.kind==ForestWorkTree.WorkKind.Tree||target.kind==ForestWorkTree.WorkKind.Carpentry?ForestResource.Wood:target.kind==ForestWorkTree.WorkKind.Ore?ForestResource.Stone:ForestResource.Soil;
                yield.amount=3;
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
        string[] crops={"Carrot","Corn","Pumpkin","Tomato","Turnip","Eggplant"};
        var plants=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>crops.Any(c=>x.name==c+"_Plant")&&x.GetComponentInParent<ForestWorkZone>()!=null).ToArray();
        foreach(var plant in plants)
        {
            int index=Array.FindIndex(crops,x=>plant.name==x+"_Plant");
            var target=plant.GetComponent<ForestWorkTree>()??plant.gameObject.AddComponent<ForestWorkTree>();
            var rules=plant.GetComponent<ForestCropWork>()??plant.gameObject.AddComponent<ForestCropWork>();
            target.behaviour=rules;target.game=game;target.kind=ForestWorkTree.WorkKind.Soil;target.requiredHits=20;target.reward=0;target.visual=plant.gameObject;
            var box=plant.GetComponent<BoxCollider>();if(box==null)box=plant.gameObject.AddComponent<BoxCollider>();
            var renderers=plant.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            box.center=plant.InverseTransformPoint(bounds.center);
            var size=plant.InverseTransformVector(bounds.size);box.size=new Vector3(Mathf.Max(.22f,Mathf.Abs(size.x)),Mathf.Max(.22f,Mathf.Abs(size.y)),Mathf.Max(.22f,Mathf.Abs(size.z)));box.enabled=true;box.isTrigger=false;
            target.workCollider=box;
            var yield=plant.GetComponent<ForestResourceYield>()??plant.gameObject.AddComponent<ForestResourceYield>();
            yield.item=(ForestResource)((int)ForestResource.Carrot+index);yield.amount=2;
            yield.dropPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Props/Farming/CartoonFarmCrops/Prefabs/Standard/"+crops[index]+"_Fruit.prefab");
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);PrefabUtility.RecordPrefabInstancePropertyModifications(box);
        }
        if(UnityEngine.Object.FindFirstObjectByType<ForestMerchant>()==null)CreateMerchant(game);
        game.trees=UnityEngine.Object.FindObjectsByType<ForestWorkTree>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(x=>x.gameObject.scene==game.gameObject.scene&&!x.preparationOnly).ToArray();
        if(PrefabUtility.IsAddedComponentOverride(game.resources))PrefabUtility.ApplyAddedComponent(game.resources,"Assets/Game/Prefabs/ForestPlayer.prefab",InteractionMode.AutomatedAction);
        using(var scope=new PrefabUtility.EditPrefabContentsScope("Assets/Game/Prefabs/ForestPlayer.prefab"))
        {
            var player=scope.prefabContentsRoot;var grip=player.GetComponent<ForestTwoHandGrip>();grip.upperGrip=rig.upperGrip;grip.lowerGrip=rig.lowerGrip;grip.leftArmOrigin=rig.leftArmOrigin;grip.rightArmOrigin=rig.rightArmOrigin;
            if(player.GetComponent<ForestResourceInventory>()==null)player.AddComponent<ForestResourceInventory>();
            var inventory=player.GetComponent<ForestPlayerInventory>();for(int i=0;i<inventory.efficiencies.Length;i++)inventory.efficiencies[i]=1;
        }
        foreach(string name in new[]{"PrototypeOre","PrototypeSoil"})
        using(var scope=new PrefabUtility.EditPrefabContentsScope("Assets/Game/Prefabs/"+name+".prefab"))
        {var work=scope.prefabContentsRoot.GetComponent<ForestWorkTree>();if(work!=null)work.requiredHits=20;}
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);EditorSceneManager.SaveScene(game.gameObject.scene);AssetDatabase.SaveAssets();
    }
    private static void CreateMerchant(ForestGameSession game)
    {
        var root=new GameObject("Tool Merchant · Robin");root.transform.position=new Vector3(72,1.0071f,74);
        root.AddComponent<ForestMerchant>();var hit=root.AddComponent<CapsuleCollider>();hit.center=new Vector3(0,.9f,0);hit.height=1.8f;hit.radius=.32f;
        var shirt=Mat("MerchantShirt",new Color(.18f,.32f,.42f));var skin=Mat("MerchantSkin",new Color(.76f,.55f,.33f));var dark=Mat("MerchantBoots",new Color(.09f,.12f,.10f));var apron=Mat("MerchantApron",new Color(.55f,.27f,.10f));var gold=Mat("MerchantGold",new Color(1.10f,.73f,.16f));
        Part("Body",root.transform,PrimitiveType.Capsule,new Vector3(0,.98f,0),new Vector3(.5f,.36f,.35f),shirt);
        Part("Head",root.transform,PrimitiveType.Sphere,new Vector3(0,1.53f,0),Vector3.one*.38f,skin);
        Part("Hat Brim",root.transform,PrimitiveType.Cylinder,new Vector3(0,1.71f,0),new Vector3(.50f,.035f,.50f),apron);
        Part("Hat",root.transform,PrimitiveType.Cylinder,new Vector3(0,1.80f,0),new Vector3(.32f,.09f,.32f),apron);
        Part("Apron",root.transform,PrimitiveType.Cube,new Vector3(0,.91f,-.19f),new Vector3(.37f,.55f,.035f),apron);
        for(int i=-1;i<=1;i+=2){Part("Eye",root.transform,PrimitiveType.Sphere,new Vector3(i*.065f,1.56f,-.176f),Vector3.one*.04f,dark);Part("Boot",root.transform,PrimitiveType.Capsule,new Vector3(i*.15f,.35f,0),new Vector3(.19f,.35f,.22f),dark);Part("Sleeve",root.transform,PrimitiveType.Capsule,new Vector3(i*.34f,1.01f,0),new Vector3(.17f,.26f,.17f),shirt);Part("Hand",root.transform,PrimitiveType.Sphere,new Vector3(i*.34f,.72f,-.01f),Vector3.one*.17f,skin);}
        Part("Shop Coin",root.transform,PrimitiveType.Sphere,new Vector3(0,2.15f,0),new Vector3(.28f,.28f,.065f),gold);
        var stand=Part("Merchant Counter",root.transform,PrimitiveType.Cube,new Vector3(0,.50f,-.8f),new Vector3(1.8f,1,.55f),apron);stand.gameObject.AddComponent<BoxCollider>();
        var sign=Part("Shop Sign",root.transform,PrimitiveType.Cube,new Vector3(0,1.1f,-.79f),new Vector3(1.4f,.3f,.08f),dark);
        // A simple coin emblem remains legible without a runtime font asset.
        Part("Sign Coin",sign,PrimitiveType.Sphere,new Vector3(0,0,-1),new Vector3(.16f,.75f,.5f),gold);
    }
    private static Material Mat(string name,Color color){string path="Assets/Game/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat!=null)return mat;mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.1f);AssetDatabase.CreateAsset(mat,path);return mat;}
    private static Transform Part(string name,Transform root,PrimitiveType kind,Vector3 p,Vector3 s,Material mat){var go=GameObject.CreatePrimitive(kind);go.name=name;go.transform.SetParent(root,false);go.transform.localPosition=p;go.transform.localScale=s;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=mat;return go.transform;}
}
