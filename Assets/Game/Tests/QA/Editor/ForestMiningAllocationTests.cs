using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestMiningAllocationTests
{
    private Scene scene;
    private Component world;
    private ScriptableObject definition;
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static Type T(string name) => Type.GetType(name + ", Assembly-CSharp", true);
    private static object Get(object target, string name) => target.GetType().GetField(name, Instance).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Instance).SetValue(target, value);
    private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name).Invoke(target, args);
    private string Save() => JsonUtility.ToJson(Call(world, "Capture"));
    private Action Refresh() => (Action)Delegate.CreateDelegate(typeof(Action), world, world.GetType().GetMethod("RefreshOres", Instance));
    private Action<bool> Stream() => (Action<bool>)Delegate.CreateDelegate(typeof(Action<bool>), world, world.GetType().GetMethod("Stream", Instance));
    [SetUp] public void Setup()
    {
        scene = EditorSceneManager.NewPreviewScene();
        var root = new GameObject("Mining allocation check"); SceneManager.MoveGameObjectToScene(root, scene);
        world = root.AddComponent(T("ForestVoxelWorld")); ((Behaviour)world).enabled = false;
        Set(world, "cells", new Vector3Int(16, 16, 16)); Set(world, "spacing", 1f); Set(world, "loadDistance", 100f);
        Call(world, "Initialize"); definition = ScriptableObject.CreateInstance(T("ForestVoxelOreDefinition"));
    }
    [TearDown] public void Cleanup()
    {
        EditorSceneManager.ClosePreviewScene(scene); UnityEngine.Object.DestroyImmediate(definition);
    }
    private object AddOre(Vector3 position, float scale)
    {
        var ores = (IList)Get(world, "ores"); var ore = Activator.CreateInstance(T("ForestVoxelWorld+Ore"), true);
        Set(ore, "id", ores.Count); Set(ore, "position", position); Set(ore, "scale", scale);
        Set(ore, "definition", definition); Set(ore, "remaining", 3); ores.Add(ore); return ore;
    }
    private static void NoAllocations(Action action)
    {
        for (int i = 0; i < 8; i++) action();
        using (var recorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GC.Alloc", 1,
            ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.CollectOnlyOnCurrentThread))
        {
            if (!recorder.Valid) throw new InvalidOperationException("GC.Alloc recorder unavailable");
            // Keep NUnit and delegate construction outside the measured section.
            for (int i = 0; i < 32; i++) action();
            recorder.Stop();
            long count = recorder.Count == 0 ? 0 : recorder.GetSample(0).Count;
            Assert.That(count, Is.Zero, "Settled mining work allocated managed memory after warm-up");
        }
    }
    [Test] public void BuriedOreRefreshDoesNotAllocateOrChangeState()
    {
        for (int i = 0; i < 128; i++) AddOre(new Vector3(2 + i % 8, 2, 2 + i / 16), .35f);
        string before = Save(); NoAllocations(Refresh()); Assert.That(Save(), Is.EqualTo(before));
    }
    [Test] public void SettledStreamingReusesMemoryAndReloadsCollidersWithoutChangingState()
    {
        var stream = Stream(); string before = Save(); int colliders = world.GetComponentsInChildren<MeshCollider>().Length;
        Assert.That(colliders, Is.GreaterThan(0)); NoAllocations(() => stream(false));
        var observer = new GameObject("test observer"); SceneManager.MoveGameObjectToScene(observer, scene);
        Set(world, "observer", observer.transform); observer.transform.position = Vector3.one * 1000; stream(false);
        Assert.That(world.GetComponentsInChildren<MeshCollider>(), Is.Empty);
        observer.transform.position = new Vector3(8, 16, 8); stream(true);
        Assert.That(world.GetComponentsInChildren<MeshCollider>().Length, Is.EqualTo(colliders));
        Assert.That(Save(), Is.EqualTo(before));
    }
    [Test] public void AllSixExposureDirectionsPreserveTierAndHitRules()
    {
        var centre = new Vector3(8, 4, 8); var ore = AddOre(centre, 1f);
        var field = world.GetType().GetProperty("Field").GetValue(world);
        var changes = (IDictionary)Get(field, "Changes");
        Assert.That((string)Call(world, "OreStatus", 0, 2), Does.Contain("주변 흙"));
        foreach (var axis in new[] {Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back})
        {
            changes.Clear(); Set(ore, "hits", 0);
            changes.Add(Call(field, "Key", Vector3Int.RoundToInt(centre + axis)), -1f);
            Assert.That((string)Call(world, "OreStatus", 0, 1), Does.Contain("T2"));
            Assert.That(Call(world, "HitOre", 0, 1), Is.False);
            Assert.That(Call(world, "HitOre", 0, 2), Is.True);
            Assert.That(Get(ore, "hits"), Is.EqualTo(1)); Assert.That(Get(ore, "remaining"), Is.EqualTo(3));
        }
    }
}
