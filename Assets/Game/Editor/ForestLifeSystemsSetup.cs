using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>씬에 생활 시스템과 임시 NPC를 한 번 배치합니다. 기존 모델/프리팹을 바꾸지 않습니다.</summary>
[InitializeOnLoad]
public static class ForestLifeSystemsSetup
{
    private const string Request = "Library/ForestLifeSystemsRequest.txt";
    private const string Report = "Library/ForestLifeSystemsReport.json";
    private static double nextPoll;
    static ForestLifeSystemsSetup() { EditorApplication.update += Poll; }
    private static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 1;
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string command = File.ReadAllText(Request).Trim(); File.Delete(Request);
        try
        {
            if (command == "setup") { Apply(); File.WriteAllText(Report, "{\"success\":true,\"action\":\"setup\"}"); }
            else if (command == "verify") File.WriteAllText(Report, ForestLifeSystemsVerification.Run());
            else if (command == "refresh") AssetDatabase.Refresh();
            else if (command == "play-verify") ForestLifePlayVerification.Begin();
            else if (command == "play") { EditorApplication.isPlaying = true; }
        }
        catch (Exception e) { File.WriteAllText(Report, JsonUtility.ToJson(new Failure { error = e.ToString() }, true)); Debug.LogException(e); }
    }
    [Serializable] private sealed class Failure { public bool success = false; public string error; }

    [MenuItem("Forest/Life Systems/Install in Gameplay Scene")]
    public static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/Scenes/Gameplay/ForestPlayground.unity") throw new InvalidOperationException("Open ForestPlayground in edit mode.");
        var game = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ForestGameSession>(true)).Single();
        Undo.RegisterFullObjectHierarchyUndo(game.gameObject, "Install Forest Life Systems");
        game.market = Get<ForestMarket>(game.gameObject);
        game.clock = Get<ForestWorldClock>(game.gameObject); game.clock.game = game;
        game.checkpoint = Get<ForestCheckpoint>(game.gameObject); game.checkpoint.game = game;
        game.clock.sun = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Light>(true)).FirstOrDefault(l => l.type == LightType.Directional && l.name != "Forest Moon");
        var moonObject = game.transform.Find("Forest Moon");
        if (moonObject == null) { var obj = new GameObject("Forest Moon"); obj.transform.SetParent(game.transform); moonObject = obj.transform; }
        game.clock.moon = Get<Light>(moonObject.gameObject);
        game.clock.moon.type = LightType.Directional; game.clock.moon.color = new Color(.48f, .63f, 1f);
        game.clock.moon.intensity = 0f; game.clock.moon.transform.rotation = Quaternion.Euler(45, 145, 0);
        game.clock.moon.shadows = LightShadows.None;
        if (game.clock.sun != null) RenderSettings.sun = game.clock.sun;
        string folder = "Assets/Game/Materials";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Game", "Materials");
        var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "/ForestGuideNpc.mat");
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.SetColor("_BaseColor", new Color(.22f, .73f, .55f));
            AssetDatabase.CreateAsset(material, folder + "/ForestGuideNpc.mat");
        }
        if (!scene.GetRootGameObjects().Any(r => r.name == "Forest Checkpoint NPCs"))
        {
            var root = new GameObject("Forest Checkpoint NPCs"); Undo.RegisterCreatedObjectUndo(root, "Create checkpoint NPCs");
            Vector3 spawn = game.player.transform.position;
            Vector3 home = spawn + game.player.transform.forward * 3f + game.player.transform.right * 2.5f;
            CreateNpc(root.transform, "숲지기 나루", Ground(home, spawn.y), material);
            var zone = game.zones.FirstOrDefault(z => z != null && (z.displayName.Contains("광") || z.name.Contains("Mining")));
            Vector3 field = zone != null ? zone.transform.position : spawn + Vector3.forward * 14f;
            Vector3 towardHome = Vector3.ProjectOnPlane(spawn - field, Vector3.up).normalized;
            var npc = CreateNpc(root.transform, "길잡이 모리", Ground(field + towardHome * 5f + Vector3.right * 2f, spawn.y), material);
            npc.lines = new[] { "작업장까지 잘 왔네요! 저는 길잡이 모리예요. 이곳에서도 진행을 저장할 수 있어요.", "힘들면 Esc 메뉴에서 저장 시점으로 돌아오세요. 저장 이후의 수확과 거래도 저장 당시로 돌아갑니다." };
        }
        foreach (var merchant in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ForestMerchant>(true)))
        { if (merchant.merchantName.Contains("?")) { merchant.merchantName = "도구 상인 · 로빈"; EditorUtility.SetDirty(merchant); } }
        EditorUtility.SetDirty(game); EditorUtility.SetDirty(game.market); EditorUtility.SetDirty(game.clock); EditorUtility.SetDirty(game.checkpoint);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("Forest life systems installed: dialogue, checkpoints, market, clock, collision view.");
    }
    private static T Get<T>(GameObject obj) where T : Component
    {
        var component = obj.GetComponent<T>();
        return component != null ? component : obj.AddComponent<T>();
    }
    private static Vector3 Ground(Vector3 position, float fallback)
    {
        position.y = fallback;
        if (Physics.Raycast(position + Vector3.up * 100f, Vector3.down, out RaycastHit hit, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) position.y = hit.point.y;
        return position;
    }
    private static ForestNpc CreateNpc(Transform parent, string name, Vector3 position, Material material)
    {
        var obj = new GameObject(name); obj.transform.SetParent(parent); obj.transform.position = position;
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere); sphere.name = "Placeholder Sphere";
        sphere.transform.SetParent(obj.transform, false); sphere.transform.localPosition = Vector3.up * 1.05f;
        sphere.transform.localScale = Vector3.one * 1.3f; sphere.GetComponent<Renderer>().sharedMaterial = material;
        var npc = obj.AddComponent<ForestNpc>(); npc.displayName = name;
        var anchor = new GameObject("Checkpoint Arrival"); anchor.transform.SetParent(obj.transform, false);
        anchor.transform.localPosition = Vector3.back * 2f; npc.respawnPoint = anchor.transform;
        var labelObj = new GameObject("Name"); labelObj.transform.SetParent(obj.transform, false); labelObj.transform.localPosition = Vector3.up * 2f;
        var label = labelObj.AddComponent<TextMesh>(); label.text = name + "\nE · 대화 / 저장"; label.characterSize = .07f; label.fontSize = 48;
        label.anchor = TextAnchor.MiddleCenter; label.color = new Color(.95f, .88f, .58f);
        labelObj.AddComponent<ForestNpcLabel>();
        return npc;
    }
}
