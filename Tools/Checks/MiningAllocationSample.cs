var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var definition = UnityEngine.ScriptableObject.CreateInstance<ForestVoxelOreDefinition>();
try
{
    var root = new UnityEngine.GameObject("Arena06 isolated cost check");
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    var world = root.AddComponent<ForestVoxelWorld>(); world.enabled = false;
    world.cells = new UnityEngine.Vector3Int(16, 16, 16); world.spacing = 1; world.loadDistance = 100;
    world.Initialize();
    var type = typeof(ForestVoxelWorld);
    var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    var ores = (System.Collections.IList)type.GetField("ores", flags).GetValue(world);
    var oreType = type.GetNestedType("Ore", System.Reflection.BindingFlags.NonPublic);
    for (int i = 0; i < 128; i++)
    {
        var ore = System.Activator.CreateInstance(oreType, true);
        oreType.GetField("id").SetValue(ore, i);
        oreType.GetField("remaining").SetValue(ore, 3);
        oreType.GetField("definition").SetValue(ore, definition);
        oreType.GetField("scale").SetValue(ore, .35f);
        oreType.GetField("position").SetValue(ore, new UnityEngine.Vector3(2 + i % 8, 2, 2 + i / 16));
        ores.Add(ore);
    }
    var refresh = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), world, type.GetMethod("RefreshOres", flags));
    var stream = (System.Action<bool>)System.Delegate.CreateDelegate(typeof(System.Action<bool>), world, type.GetMethod("Stream", flags));
    var before = UnityEngine.JsonUtility.ToJson(world.Capture());
    var results = new System.Collections.Generic.List<string>();
    foreach (var name in new[] { "RefreshOres", "StreamSettled" })
    {
        System.Action action = name == "RefreshOres" ? refresh : (System.Action)(() => stream(false));
        for (int i = 0; i < 8; i++) action();
        for (int trial = 0; trial < 3; trial++)
        {
            const int calls = 32;
            var recorder = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Internal, "GC.Alloc", 1,
                Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame | Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            if (!recorder.Valid) throw new System.Exception("GC.Alloc recorder unavailable");
            long began = System.Diagnostics.Stopwatch.GetTimestamp();
            for (int i = 0; i < calls; i++) action();
            double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - began) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            recorder.Stop();
            long allocations = recorder.Count == 0 ? 0 : recorder.GetSample(0).Count;
            recorder.Dispose();
            results.Add(name + " trial=" + trial + " calls=" + calls + " allocations=" + allocations + " totalMs=" + ms.ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
        }
    }
    if (before != UnityEngine.JsonUtility.ToJson(world.Capture())) throw new System.Exception("Cost check changed ore or terrain state");
    return "PASS state unchanged; 128 buried ores, 16x16x16 cells, editor=" + UnityEngine.Application.unityVersion + "\n" + string.Join("\n", results);
}
finally
{
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    UnityEngine.Object.DestroyImmediate(definition);
}
