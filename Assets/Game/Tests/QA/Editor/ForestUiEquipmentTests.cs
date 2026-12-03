using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestUiEquipmentTests
{
    private Scene scene;
    private GameObject root;
    private Component inventory;
    private static Type T(string name)=>Type.GetType(name+", Assembly-CSharp",true);
    private object Call(string method,params object[] args)=>inventory.GetType().GetMethod(method).Invoke(inventory,args);
    private int Tool(int slot)=>(int)Call("EquipmentTool",slot);
    [SetUp]public void Setup()
    {
        scene=EditorSceneManager.NewPreviewScene();root=new GameObject("UI equipment check");SceneManager.MoveGameObjectToScene(root,scene);
        inventory=root.AddComponent(T("ForestPlayerInventory"));var models=new GameObject[8];
        for(int i=0;i<8;i++){models[i]=new GameObject("model "+i);SceneManager.MoveGameObjectToScene(models[i],scene);models[i].transform.SetParent(root.transform);}
        inventory.GetType().GetField("toolModels").SetValue(inventory,models);Call("ResetInventory");
    }
    [TearDown]public void Cleanup(){EditorSceneManager.ClosePreviewScene(scene);}
    [TestCase("Assets/Props/Veresen/BasicTools/Art/Models/axe.fbx")]
    [TestCase("Assets/Props/Veresen/BasicTools/Art/Models/hoe.fbx")]
    [TestCase("Assets/Props/Veresen/BasicTools/Art/Models/hammer.fbx")]
    [TestCase("Assets/Game/World/RoundMine/Models/PickaxeHeadVertical.asset")]
    public void HeldToolMeshesCanCookCollisionInStandalone(string path)
    {
        int meshes=0;
        foreach(var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))if(asset is Mesh mesh)
        {
            meshes++;
            Assert.That(mesh.isReadable,Is.True,path+" needs CPU mesh data for runtime convex collision cooking");
        }
        Assert.That(meshes,Is.GreaterThan(0),"Missing tool mesh asset");
    }
    // 2026-12-02: watering can is tool id 8, so new saves hold 9 owned IDs; 8-ID saves still restore (see Legacy test).
    [Test]public void InitialEquipmentHasThreeSlotsAndNineSaveIds()
    {
        Assert.That(inventory.GetType().GetField("EquipmentSlotCount").GetRawConstantValue(),Is.EqualTo(3));
        Assert.That(inventory.GetType().GetField("SlotCount").GetRawConstantValue(),Is.EqualTo(9));
        Call("GrantTool",0);Call("GrantTool",1);Call("GrantTool",2);
        Assert.That(new[]{Tool(0),Tool(1),Tool(2)},Is.EqualTo(new[]{0,1,2}));Assert.That(Tool(3),Is.EqualTo(-1));
        Assert.That(((bool[])Call("CaptureOwned")).Length,Is.EqualTo(9));
    }
    [Test]public void DiggingUpgradesReplaceOnlyTheMiningSlot()
    {
        Call("GrantTool",0);Call("GrantTool",1);Call("GrantTool",2);
        foreach(int upgrade in new[]{1,6,7}){Call("GrantTool",upgrade);Assert.That(Tool(1),Is.EqualTo(upgrade));Assert.That(Tool(0),Is.EqualTo(0));Assert.That(Tool(2),Is.EqualTo(2));}
        Call("SelectSlot",0);Assert.That(Tool(1),Is.EqualTo(7));
        Call("GrantTool",5);Assert.That(Tool(0),Is.EqualTo(5));Assert.That(Tool(1),Is.EqualTo(7));
    }
    [Test]public void ExistingToolsCanBeCycledWithoutAddingSlotsOrOwnership()
    {
        foreach(int id in new[]{0,1,6,2,3})Call("GrantTool",id);
        var owned=(bool[])Call("CaptureOwned");
        Assert.That(Call("NextEquipmentTool",1),Is.EqualTo(1));Call("SelectSlot",1);
        Assert.That(Call("NextEquipmentTool",1),Is.EqualTo(6));Assert.That(Call("NextEquipmentTool",2),Is.EqualTo(2));
        Assert.That((bool[])Call("CaptureOwned"),Is.EqualTo(owned));
        Assert.That(Call("NextEquipmentTool",-1),Is.EqualTo(-1));
    }
    [Test]public void LegacyRestoreKeepsRawSelectedIdAndShowsHighestOtherEquipment()
    {
        var owned=new[]{true,true,true,true,true,true,true,true};Call("Restore",owned,1,true,null);
        Assert.That(inventory.GetType().GetProperty("SelectedSlot").GetValue(inventory),Is.EqualTo(1));
        Assert.That(new[]{Tool(0),Tool(1),Tool(2)},Is.EqualTo(new[]{5,1,2}));
        Call("Restore",owned,0,true,null);Assert.That(Tool(1),Is.EqualTo(7));
        owned[4]=false;var expected=new bool[9];Array.Copy(owned,expected,8);Assert.That((bool[])Call("CaptureOwned"),Is.EqualTo(expected));
    }
    [Test]public void ResetClearsUpgradesAndRestoresThreeInitialEquipmentPositions()
    {
        foreach(int id in new[]{0,1,2,5,6,7})Call("GrantTool",id);Call("ResetInventory");
        Assert.That(new[]{Tool(0),Tool(1),Tool(2)},Is.EqualTo(new[]{0,1,2}));
        Assert.That((bool[])Call("CaptureOwned"),Is.EqualTo(new bool[9]));
    }
}
