using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestFinishTests
{
    private Scene scene;
    private GameObject root;
    private static Type T(string n) => Type.GetType(n + ", Assembly-CSharp", true);
    private static object Get(object o,string n) => o.GetType().GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    private static void Set(object o,string n,object v) => o.GetType().GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,v);
    private static object Call(object o,string n,params object[] a) => o.GetType().GetMethod(n).Invoke(o,a);
    private Component Add(string n) => root.AddComponent(T(n));
    [SetUp]public void Setup(){scene=EditorSceneManager.NewPreviewScene();root=new GameObject("Finish check");SceneManager.MoveGameObjectToScene(root,scene);}
    [TearDown]public void Cleanup(){EditorSceneManager.ClosePreviewScene(scene);}
    private object Vehicle(string id,bool owned)
    {
        var go=new GameObject(id);SceneManager.MoveGameObjectToScene(go,scene);go.transform.SetParent(root.transform);
        var v=go.AddComponent(T("ForestVehicle"));Set(v,"vehicleId",id);Set(v,"startsOwned",owned);Call(v,"ResetVehicle");return v;
    }
    [Test]public void VehicleSlotSelectsOnlyOwnedAndRoundTripsWithLegacyFallback()
    {
        var expedition=Add("ForestExpedition");var mine=Add("ForestSlopedMine");Set(expedition,"mine",mine);
        var bicycle=Vehicle("forest-bicycle",true);var excavator=Vehicle("forest-excavator",false);
        var vehicles=Array.CreateInstance(T("ForestVehicle"),2);vehicles.SetValue(bicycle,0);vehicles.SetValue(excavator,1);Set(expedition,"vehicles",vehicles);
        Assert.That(Call(expedition,"SelectVehicle","forest-excavator"),Is.False);
        Assert.That(Call(expedition,"SelectVehicle","unknown"),Is.False);
        Assert.That(Call(expedition,"SelectVehicle","forest-bicycle"),Is.True);
        var state=Call(expedition,"Capture");Assert.That(Get(state,"selectedVehicle"),Is.EqualTo("forest-bicycle"));
        Call(expedition,"Restore",state);Assert.That(expedition.GetType().GetProperty("SelectedVehicle").GetValue(expedition),Is.SameAs(bicycle));
        Set(state,"selectedVehicle",null);Call(expedition,"Restore",state);
        Assert.That(expedition.GetType().GetProperty("SelectedVehicle").GetValue(expedition),Is.SameAs(bicycle));
        Set(bicycle,"startsOwned",false);Call(expedition,"ResetProgress");
        Assert.That(expedition.GetType().GetProperty("SelectedVehicle").GetValue(expedition),Is.Null);
    }
    [Test]public void SelectedVehicleSaveRejectsUnknownOrUnownedIds()
    {
        var state=Activator.CreateInstance(T("ForestExpedition+State"));Set(state,"cells",new[]{0});Set(state,"found",new bool[4]);Set(state,"read",new bool[4]);
        var vehicles=Array.CreateInstance(T("ForestVehicle+State"),2);
        for(int i=0;i<2;i++){var v=Activator.CreateInstance(T("ForestVehicle+State"));Set(v,"id",i==0?"forest-bicycle":"forest-excavator");Set(v,"rotation",Quaternion.identity);Set(v,"owned",i==0);vehicles.SetValue(v,i);}
        Set(state,"vehicles",vehicles);var valid=T("ForestExpedition").GetMethod("ValidState");
        Assert.That(valid.Invoke(null,new[]{state}),Is.True);
        foreach(string id in new[]{"unknown","forest-excavator"}){Set(state,"selectedVehicle",id);Assert.That(valid.Invoke(null,new[]{state}),Is.False);}
        Set(state,"selectedVehicle","forest-bicycle");Assert.That(valid.Invoke(null,new[]{state}),Is.True);
    }
    [Test]public void OrePromptExplainsTierHitsAndFullBagWithoutChangingRewards()
    {
        var world=Add("ForestVoxelWorld");var definition=ScriptableObject.CreateInstance(T("ForestVoxelOreDefinition"));
        try
        {
            var ore=Activator.CreateInstance(T("ForestVoxelWorld+Ore"),true);Set(ore,"definition",definition);Set(ore,"remaining",3);
            var ores=(System.Collections.IList)Get(world,"ores");ores.Add(ore);
            Set(ore,"hits",3);Assert.That((string)Call(world,"OreStatus",0,1),Does.Contain("가방 공간"));
            Set(ore,"remaining",0);Assert.That((string)Call(world,"OreStatus",0,5),Does.Contain("획득 완료"));
            Assert.That(Call(world,"OreStatus",-1,1),Is.EqualTo(""));
            Assert.That(Get(ore,"hits"),Is.EqualTo(3));Assert.That(Get(ore,"remaining"),Is.EqualTo(0));
        }
        finally{UnityEngine.Object.DestroyImmediate(definition);}
    }
    [Test]public void AutoDigRequiresControlledMountedVehicleAndDoesNotStartFromMenu()
    {
        var game=Add("ForestGameSession");var mine=Add("ForestSlopedMine");var continuous=Add("ForestContinuousMine");var world=Add("ForestVoxelWorld");
        Set(mine,"game",game);Set(continuous,"mine",mine);Set(continuous,"terrain",world);
        Assert.That(Call(continuous,"TryAutoExcavate"),Is.False);
        Assert.That(continuous.GetType().GetProperty("Busy").GetValue(continuous),Is.False);
    }
    [Test]public void DialogueAdvanceRevealsBeforeAdvancingAndRejectsTheOpeningInput()
    {
        float old=(float)T("ForestAccessibility").GetProperty("TextSpeed").GetValue(null);
        try
        {
            T("ForestAccessibility").GetProperty("TextSpeed").SetValue(null,60f);
            var reader=Activator.CreateInstance(T("ForestDialogueReader"));Call(reader,"Begin","one",new string('가',200));
            Assert.That(Call(reader,"Advance"),Is.False);Assert.That(reader.GetType().GetProperty("Complete").GetValue(reader),Is.False);
            Set(reader,"nextInput",-1f);Assert.That(Call(reader,"Advance"),Is.False);Assert.That(reader.GetType().GetProperty("Complete").GetValue(reader),Is.True);
            Assert.That(Call(reader,"Advance"),Is.False,"Double click must not advance a page");
            Set(reader,"nextInput",-1f);Assert.That(Call(reader,"Advance"),Is.True);
            Call(reader,"Begin","two",new string('나',200));Assert.That(reader.GetType().GetProperty("Complete").GetValue(reader),Is.False);
        }
        finally{T("ForestAccessibility").GetProperty("TextSpeed").SetValue(null,old);}
    }
}
