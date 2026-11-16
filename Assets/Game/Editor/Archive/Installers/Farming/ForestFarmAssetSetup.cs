using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>임포트한 작물을 농사 구역에 정리합니다. 기존 삽/괭이 작업 단계는 유지합니다.</summary>
public static class ForestFarmAssetSetup
{
    private const string Pack = "Assets/Props/Farming/CartoonFarmCrops/Prefabs/Standard/";
    private const string GardenName = "Farm Crop Display";
    private const string HarvestName = "Harvest Display · 수확물 전시";
    private const string UndoName = "Apply imported farm crops";
    private static readonly string[] Crops = { "Carrot", "Corn", "Pumpkin", "Tomato", "Turnip", "Eggplant" };
    private static readonly string[] Labels = { "당근", "옥수수", "호박", "토마토", "순무", "가지" };
    private static readonly float[] Scales = { .60f, .42f, .65f, .52f, .60f, .50f };

    [MenuItem("Forest/Farming/Apply Imported Crop Assets")]
    private static void ApplyMenu() { Debug.Log(Apply()); }

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("작물 배치는 편집 모드에서 실행하세요.");

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var game = UnityEngine.Object.FindObjectsByType<ForestGameSession>(FindObjectsSortMode.None)
            .FirstOrDefault(item => item.gameObject.scene == scene);
        if (game == null) throw new InvalidOperationException("현재 씬에 ForestGameSession이 없습니다.");
        var farm = game.zones.FirstOrDefault(zone => zone != null && zone.GetComponentsInChildren<ForestFarmWork>(true).Length > 0);
        var terrain = Terrain.activeTerrain;
        if (farm == null || terrain == null) throw new InvalidOperationException("농사 구역과 지형 연결을 확인하세요.");

        // Validate dependencies before touching the scene. Original imported GUIDs remain intact.
        var prefabs = Crops.Select(crop => AssetDatabase.LoadAssetAtPath<GameObject>(Pack + crop + "_Plant.prefab")).ToArray();
        var earth = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/DiggingEarth.mat");
        var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/WeatheredFence.mat");
        if (prefabs.Any(prefab => prefab == null) || earth == null || wood == null)
            throw new InvalidOperationException("농작물 프리팹 또는 밭 재질이 누락되었습니다.");

        var garden = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(item => item.name == GardenName);
        if (garden == null) throw new InvalidOperationException("기존 Farm Crop Display를 찾을 수 없습니다.");
        if (garden.parent == farm.transform && Crops.Select((crop, i) => garden.Find(Labels[i] + " · " + crop)).All(bed => bed != null))
            return "이미 적용됨: 농사 구역의 6품종 재배밭과 수확물 전시를 유지했습니다.";

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        Undo.SetTransformParent(garden, farm.transform, true, UndoName);
        var oldBeds = garden.GetComponentsInChildren<Transform>(true)
            .Where(item => item.name == "Demonstration Soil Bed").ToArray();

        for (int i = 0; i < Crops.Length; i++)
        {
            var plants = garden.GetComponentsInChildren<Transform>(true)
                .Where(item => item.name == Crops[i] + "_Plant").Select(item => item.gameObject).ToList();
            var bed = Group(Labels[i] + " · " + Crops[i], garden);
            var position = farm.transform.position + new Vector3(-9.5f + (i % 2) * 2.7f, 0, 3 + (i / 2) * 4.2f);
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
            bed.position = position;

            GameObject soil = i < oldBeds.Length ? oldBeds[i].gameObject : Box("Demonstration Soil Bed", bed, earth);
            Undo.SetTransformParent(soil.transform, bed, false, UndoName);
            Undo.RecordObject(soil.transform, UndoName);
            soil.transform.localPosition = Vector3.up * .05f;
            soil.transform.localRotation = Quaternion.identity;
            soil.transform.localScale = new Vector3(2f, .1f, 3.15f);
            soil.GetComponent<Renderer>().sharedMaterial = earth;

            while (plants.Count < 6)
            {
                var plant = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i], scene);
                Undo.RegisterCreatedObjectUndo(plant, UndoName);
                plants.Add(plant);
            }
            for (int j = 0; j < plants.Count; j++)
            {
                var plant = plants[j];
                Undo.SetTransformParent(plant.transform, bed, false, UndoName);
                Undo.RecordObject(plant.transform, UndoName);
                plant.transform.localScale = prefabs[i].transform.localScale * Scales[i];
                plant.transform.localRotation = Quaternion.Euler(0, (j % 2 == 0 ? -12 : 12), 0);
                plant.transform.localPosition = new Vector3(j % 2 == 0 ? -.45f : .45f, .1f, -1f + j / 2);
                var bounds = BoundsOf(plant);
                plant.transform.position += Vector3.up * (position.y + .10f - bounds.min.y);
                DisableColliders(plant);
                PrefabUtility.RecordPrefabInstancePropertyModifications(plant.transform);
            }
            Edge(bed, wood, new Vector3(-1.02f, .09f, 0), new Vector3(.06f, .18f, 3.22f));
            Edge(bed, wood, new Vector3(1.02f, .09f, 0), new Vector3(.06f, .18f, 3.22f));
            Edge(bed, wood, new Vector3(0, .09f, -1.59f), new Vector3(2.1f, .18f, .06f));
            Edge(bed, wood, new Vector3(0, .09f, 1.59f), new Vector3(2.1f, .18f, .06f));
        }

        var details = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Home and World Details");
        var table = details == null ? null : details.transform.Find("Human_Table");
        if (table != null)
        {
            var harvest = Group(HarvestName, farm.transform);
            var fruits = Crops.Select(crop => details.transform.Find(crop + "_Fruit")).ToArray();
            Undo.SetTransformParent(table, harvest, true, UndoName);
            Undo.RecordObject(table, UndoName);
            table.rotation = Quaternion.Euler(0, 90, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(table);
            float surface = BoundsOf(table.gameObject).max.y;
            for (int i = 0; i < fruits.Length; i++)
            {
                var fruit = fruits[i];
                if (fruit == null) continue;
                Undo.SetTransformParent(fruit, harvest, true, UndoName);
                Undo.RecordObject(fruit, UndoName);
                fruit.rotation = i < 2 ? Quaternion.Euler(0, 0, 90) : Quaternion.identity;
                fruit.localScale = Vector3.one * .8f;
                var size = BoundsOf(fruit.gameObject).size;
                fruit.localScale *= Mathf.Min(1f, .6f / Mathf.Max(size.x, size.z));
                fruit.position = table.position + new Vector3(-.82f + (i % 3) * .82f, 0, i < 3 ? -.28f : .28f);
                fruit.position += Vector3.up * (surface + .005f - BoundsOf(fruit.gameObject).min.y);
                DisableColliders(fruit.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(fruit);
            }
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        return "농사 구역: 6품종 × 6개 상시 표시 작물, 품종별 밭, 수확물 전시. 기존 작업 밭 4개 유지. 씬 저장이 필요합니다.";
    }

    private static Transform Group(string name, Transform parent)
    {
        var group = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(group, UndoName);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    private static Bounds BoundsOf(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<Renderer>(true);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static void DisableColliders(GameObject obj)
    {
        foreach (var collider in obj.GetComponentsInChildren<Collider>(true))
        {
            Undo.RecordObject(collider, UndoName);
            collider.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
        }
    }

    private static GameObject Box(string name, Transform parent, Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        Undo.RegisterCreatedObjectUndo(obj, UndoName);
        obj.transform.SetParent(parent, false);
        obj.GetComponent<Renderer>().sharedMaterial = material;
        Undo.DestroyObjectImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static void Edge(Transform parent, Material material, Vector3 position, Vector3 scale)
    {
        var edge = Box("Bed Border", parent, material);
        edge.transform.localPosition = position;
        edge.transform.localScale = scale;
    }
}
