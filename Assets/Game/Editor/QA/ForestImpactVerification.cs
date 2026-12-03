using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Development-only, part-scoped checks. Does not write user saves or the gameplay scene.
public static class ForestImpactVerification
{
    public static string Status { get; private set; } = "idle";
    private static Exception failure;
    private static readonly string Folder = "C:/work/forest/Verification/CropEffects20261201";
    public static void Start()
    {
        if (!Application.isPlaying || Status == "running") throw new InvalidOperationException("Play mode, one check at a time");
        failure = null; Status = "running"; Directory.CreateDirectory(Folder);
        UnityEngine.Object.FindFirstObjectByType<ForestGameSession>().StartCoroutine(Run());
    }
    private static bool Step(IEnumerator routine)
    {
        try { return routine != null && routine.MoveNext(); }
        catch (Exception e) { failure = e; return false; }
    }
    private static IEnumerator Invoke(object fixture, string name)
    {
        try { return (IEnumerator)fixture.GetType().GetMethod(name).Invoke(fixture, null); }
        catch (Exception e) { failure = e; return null; }
    }
    private static IEnumerator Run()
    {
        var log = new System.Collections.Generic.List<string>();
        var native = Native(); while (Step(native)) yield return native.Current;
        if (failure == null) log.Add("PASS native particles: meshes, contact position, reuse, limits, idle restart, lifetime, screenshots");
        var crop = CropCycle(); if (failure == null) { while (Step(crop)) yield return crop.Current; }
        if (failure == null) log.Add("PASS actual crop: harvest, empty plot focus/can water/30s growth, regrowth, state restore, reward once");
        var type = Type.GetType("ForestToolInteractionTests, ForestQA.PlayMode", true);
        foreach (string name in new[] {"ManualToolsDispatchMouseStrokesToCorrectWorkAndRewardOnce", "SolidWallBlocksManualToolFromWorkingTargetBehindIt", "PoweredDrillsRequireUnblockedTipTierButtonAndCooldown", "GroundFarmRequiresPickaxePreparationThenHoe"})
        {
            if (failure != null) break;
            var fixture = Activator.CreateInstance(type);
            var setup = Invoke(fixture, "Setup"); while (Step(setup)) yield return setup.Current;
            if (failure == null) { var test = Invoke(fixture, name); while (Step(test)) yield return test.Current; }
            var cleanup = Invoke(fixture, "Cleanup"); while (Step(cleanup)) yield return cleanup.Current;
            if (failure == null) log.Add("PASS " + name);
        }
        Status = failure == null ? "complete" : "failed: " + failure;
        File.WriteAllLines(Path.Combine(Folder, "play-checks.txt"), log.Concat(new[] {Status}));
    }
    private static void Require(bool condition, string reason) { if (!condition) throw new InvalidOperationException(reason); }
    private static IEnumerator Native()
    {
        var fx = ForestWorkEffects.Instance; var point = new Vector3(5000, 1, 5000);
        foreach (var kind in new[] {ForestWorkEffects.Effect.Wood, ForestWorkEffects.Effect.Ore, ForestWorkEffects.Effect.Soil}) ForestWorkEffects.Play(kind, point, Vector3.back);
        var systems = fx.GetComponentsInChildren<ParticleSystem>(); int objects = fx.transform.childCount;
        Require(systems.Length == 8, "Missing reusable particle systems");
        yield return new WaitForSeconds(2.6f);
        foreach (var ps in systems) Require(ps.particleCount == 0 && ps.isPlaying, "Expired particles survived or idle pool stopped");
        foreach (string name in new[] {"Impact wood shards", "Impact stone chips", "Impact soil clods"})
        {
            var ps = systems.Single(p => p.name == name); var renderer = ps.GetComponent<ParticleSystemRenderer>();
            Require(renderer.renderMode == ParticleSystemRenderMode.Mesh && renderer.mesh != null && renderer.sharedMaterial.shader.isSupported, "Missing mesh/material " + name);
        }
        ForestWorkEffects.Play(ForestWorkEffects.Effect.Wood, point, Vector3.back);
        var wood = systems.Single(p => p.name == "Impact wood shards");
        var particles = new ParticleSystem.Particle[96]; int count = wood.GetParticles(particles);
        Require(count > 0 && wood.isPlaying, "Idle pool did not emit");
        for (int i = 0; i < count; i++) Require(Vector3.Distance(point, particles[i].position) < .12f, "Particle missed contact point");
        var feedback = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>().tool.feedback;
        int plays = fx.PlayCount;
        for (int i = 0; i < 32; i++) feedback.Emit(point, Vector3.back, ForestWorkTree.WorkKind.Tree, true);
        Require(fx.PlayCount == plays + 32 && fx.transform.childCount == objects, "A contact created duplicate systems or effects");
        Require(!feedback.GetComponentsInChildren<Transform>().Any(t => t.name == "Work fragment" || t.name == "Stone fragment"), "Per-hit fragment objects created");
        foreach (var ps in systems) Require(ps.particleCount <= ps.main.maxParticles, "Particle budget exceeded");
        var stage = new GameObject("Impact screenshot check"); stage.transform.position = point - Vector3.up;
        var cam = new GameObject("Impact check camera").AddComponent<Camera>(); cam.transform.SetParent(stage.transform);
        cam.transform.position = point + new Vector3(.35f, .28f, -1.65f); cam.transform.LookAt(point); cam.fieldOfView = 48; cam.nearClipPlane = .05f; cam.farClipPlane = 8;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.12f, .18f, .2f); cam.enabled = false;
        var target = GameObject.CreatePrimitive(PrimitiveType.Cube); target.transform.SetParent(stage.transform); target.transform.position = point + Vector3.forward * .16f; target.transform.localScale = new Vector3(1.2f, 1.2f, .3f);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); target.GetComponent<Renderer>().sharedMaterial = mat;
        yield return null;
        try
        {
            foreach (var kind in new[] {ForestWorkEffects.Effect.Wood, ForestWorkEffects.Effect.Ore, ForestWorkEffects.Effect.Soil})
            {
                foreach (var ps in systems) { ps.Clear(); ps.Play(); }
                mat.SetColor("_BaseColor", kind == ForestWorkEffects.Effect.Wood ? new Color(.36f,.21f,.1f) : kind == ForestWorkEffects.Effect.Ore ? new Color(.3f,.33f,.36f) : new Color(.25f,.16f,.08f));
                ForestWorkEffects.Play(kind, point, Vector3.back, 1.5f);
                foreach (var ps in systems) ps.Simulate(.08f, false, false, false);
                Capture(cam, kind.ToString().ToLowerInvariant());
                foreach (var ps in systems) ps.Play();
            }
        }
        finally { UnityEngine.Object.Destroy(stage); UnityEngine.Object.Destroy(mat); foreach (var ps in systems) { ps.Clear(); ps.Play(); } }
    }
    private static void Capture(Camera camera, string name)
    {
        var rt = new RenderTexture(640, 360, 24); var previous = RenderTexture.active; var old = camera.targetTexture;
        var tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
        try { camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0,0,640,360),0,0); tex.Apply(); File.WriteAllBytes(Path.Combine(Folder,name+".png"),tex.EncodeToPNG()); }
        finally { camera.targetTexture = old; RenderTexture.active = previous; UnityEngine.Object.Destroy(tex); UnityEngine.Object.Destroy(rt); }
    }
    private static IEnumerator CropCycle()
    {
        var game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>(); var source = UnityEngine.Object.FindObjectsByType<ForestCropWork>(FindObjectsSortMode.None).First(c=>c.plant!=null&&c.InSeason);
        var copy = UnityEngine.Object.Instantiate(source.gameObject); copy.name = "Crop collision interaction check"; copy.transform.position = new Vector3(5200,0,5000);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.position=copy.transform.position-Vector3.up*.1f; floor.transform.localScale=new Vector3(20,.2f,20);
        try
        {
            var rules=copy.GetComponent<ForestCropWork>();var plant=rules.plant;var work=copy.GetComponent<ForestWorkTree>();work.game=game;
            game.Resume();game.inventory.GrantTool(2);game.inventory.SelectSlot(2);game.tool.SetEquipped(true);game.view.CaptureCursor();
            game.player.ResetPosition(copy.transform.position+Vector3.up*.06f,Quaternion.identity);game.view.pitch=70;game.view.ApplyLookDelta(Vector2.zero);Physics.SyncTransforms();
            int itemBefore=game.resources.Count(plant.item),jobs=game.CompletedJobs;int amount=work.GetComponent<ForestResourceYield>().amount;
            for(int n=0;n<work.requiredHits+2&&!work.Completed;n++){game.view.CaptureCursor();Require(work.TryHit(78000+n),"Actual crop harvest rejected");}
            Require(work.Completed&&game.resources.Count(plant.item)==itemBefore+amount&&game.CompletedJobs==jobs+1,"Harvest reward missing/duplicated");
            work.TryHit(79999);Require(game.resources.Count(plant.item)==itemBefore+amount,"Completed crop paid twice");
            Physics.SyncTransforms();Require(ForestCropPlant.Focused(game)==plant,"Empty plot lost E focus");
            game.GrantTool(ForestPlayerInventory.WateringCan);game.SelectSlot(ForestPlayerInventory.WateringCan);game.view.CaptureCursor();Require(plant.InteractGrowth(game),"Watering can failed");
            var box=(BoxCollider)work.workCollider;Require(box.enabled&&box.size.y<=.041f,"Growing plot blocks movement");
            var save=plant.CaptureGrowth();var workSave=work.CaptureState("crop-cycle-check");work.RestoreState(workSave);plant.RestoreGrowth(JsonUtility.FromJson<ForestFarmProgress.PlotState>(JsonUtility.ToJson(save)));Require(box.size.y<=.041f,"Loading growing plot restored wall");
            plant.AdvanceSeconds(ForestCropPlant.GrowSeconds);game.SelectSlot(2);game.view.CaptureCursor();
            rules.RefreshSeason();Require(plant.Mature&&box.size.y>.1f,"Mature harvest collider not restored");
            int secondBefore=game.resources.Count(plant.item);
            for(int n=0;n<work.requiredHits+2&&!work.Completed;n++){game.view.CaptureCursor();Require(work.TryHit(82000+n),"Regrown crop cannot be harvested");}
            Require(work.Completed&&game.resources.Count(plant.item)==secondBefore+amount&&box.size.y<=.041f,"Second harvest reward or walkable plot failed");
            File.WriteAllText(Path.Combine(Folder,"crop-cycle.txt"),"PASS actual first harvest, empty plot focus/can water/30s growth, work+growth save restore, regrowth, second harvest, walkable collider, exact rewards");
            yield return null;
        }
        finally { UnityEngine.Object.Destroy(copy); UnityEngine.Object.Destroy(floor);game.ReturnToTitle(); }
    }
}
