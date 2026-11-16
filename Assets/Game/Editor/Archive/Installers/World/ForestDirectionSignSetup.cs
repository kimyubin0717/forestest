using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ForestDirectionSignSetup
{
    private const string RootName = "Readable Junction Signs";
    private const string MaterialFolder = "Assets/Game/Materials";
    private const string MeshFolder = "Assets/Game/Models";
    private static readonly Vector2 Home = new Vector2(75, 78);
    private static readonly Vector2 Forest = new Vector2(25, 38);
    private static readonly Vector2 Mine = new Vector2(88, 30);
    private static readonly Vector2 Farm = new Vector2(132, 104);
    private static readonly Vector2 Carpentry = new Vector2(34, 137);
    private static readonly Vector2 Digging = new Vector2(101, 148);
    private static readonly Color ForestColor = new Color(.46f, .70f, .35f);
    private static readonly Color MineColor = new Color(.38f, .73f, .82f);
    private static readonly Color FarmColor = new Color(.86f, .70f, .34f);
    private static readonly Color CarpentryColor = new Color(.88f, .52f, .30f);
    private static readonly Color DiggingColor = new Color(.75f, .65f, .45f);

    private static Vector3 World(Vector2 p) { return new Vector3(p.x, 0, p.y); }
    private static float Length(params Vector2[] points)
    {
        float distance = 0;
        for (int i = 1; i < points.Length; i++) distance += Vector2.Distance(points[i - 1], points[i]);
        return distance;
    }
    private static ForestDirectionSign.Route Route(string destination, string purpose, Color color,
        Vector2 next, Vector2 end, params Vector2[] path)
    {
        return new ForestDirectionSign.Route { destination = destination, purpose = purpose,
            nextWaypoint = World(next), destinationPosition = World(end), color = color, routeDistance = Length(path) };
    }
    private static Material Material(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = name;
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", .12f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
    public static Material TextMaterial()
    {
        const string path = MaterialFolder + "/DirectionSignText.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Forest/WorldSignText");
        if (shader == null) throw new InvalidOperationException("WorldSignText shader has not been imported.");
        if (material == null)
        {
            material = new Material(shader); material.name = "Direction Sign Text";
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader) { material.shader = shader; EditorUtility.SetDirty(material); }
        return material;
    }
    private static Mesh ArrowMesh()
    {
        const string path = MeshFolder + "/DirectionSignArrow.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        // Arrow is a thick wooden board. Its local positive X points down the route.
        Vector2[] outline = { new Vector2(-1.18f, -.19f), new Vector2(.94f, -.19f),
            new Vector2(.94f, -.27f), new Vector2(1.24f, 0), new Vector2(.94f, .27f),
            new Vector2(.94f, .19f), new Vector2(-1.18f, .19f) };
        int n = outline.Length;
        var vertices = new Vector3[n * 2 + 2];
        for (int i = 0; i < n; i++)
        { vertices[i] = new Vector3(outline[i].x, outline[i].y, -.065f); vertices[i + n] = new Vector3(outline[i].x, outline[i].y, .065f); }
        vertices[n * 2] = new Vector3(0, 0, -.065f);
        vertices[n * 2 + 1] = new Vector3(0, 0, .065f);
        var triangles = new List<int>();
        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;
            triangles.AddRange(new[] { n * 2, next, i, n * 2 + 1, i + n, next + n,
                i, next, next + n, i, next + n, i + n });
        }
        var mesh = new Mesh { name = "Direction Sign Arrow", vertices = vertices, triangles = triangles.ToArray() };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
    private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool solid)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name; cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position; cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
        return cube;
    }
    private static TextMesh Label(Transform arrow, string text, bool back, bool distance)
    {
        var child = new GameObject((distance ? "Distance " : "Destination ") + (back ? "Back" : "Front"));
        child.transform.SetParent(arrow, false);
        // Keep the board's centre clear: the post must not hide letters from either face.
        child.transform.localPosition = new Vector3(distance ? .55f : -.58f, 0, back ? .073f : -.073f);
        child.transform.localRotation = back ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
        var label = child.AddComponent<TextMesh>();
        label.text = text; label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center;
        label.characterSize = .1f; label.fontSize = 72; label.fontStyle = FontStyle.Bold;
        label.color = new Color(.99f, .96f, .82f);
        child.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        child.GetComponent<Renderer>().receiveShadows = false;
        return label;
    }
    private static TextMesh[] RouteLabels(Transform arrow, ForestDirectionSign.Route route)
    {
        string distance = Mathf.RoundToInt(route.routeDistance) + "m";
        return new[] { Label(arrow, route.destination, false, false), Label(arrow, distance, false, true),
            Label(arrow, route.destination, true, false), Label(arrow, distance, true, true) };
    }
    private static void FitLabels(ForestDirectionSign sign)
    {
        sign.BindFonts();
        foreach (var label in sign.labels)
        {
            var size = label.GetComponent<Renderer>().localBounds.size;
            float maxWidth = label.name.StartsWith("Distance ", StringComparison.Ordinal) ? .70f : .94f;
            float factor = Mathf.Min(size.x > .001f ? maxWidth / size.x : 1, size.y > .001f ? .245f / size.y : 1);
            label.characterSize *= factor;
            EditorUtility.SetDirty(label);
        }
    }

    /// <summary>Updates existing signs without changing posts, board directions, or placement.</summary>
    public static string RefreshLabelLayout()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Use edit mode to refresh sign labels.");
        int signs = 0, boards = 0, labelsCreated = 0;
        var material = TextMaterial();
        foreach (var sign in UnityEngine.Object.FindObjectsByType<ForestDirectionSign>(FindObjectsSortMode.None))
        {
            var labels = new List<TextMesh>();
            foreach (var route in sign.routes)
            {
                var arrow = sign.transform.Find(route.destination + " Arrow");
                if (arrow == null) continue;
                foreach (var previous in arrow.GetComponentsInChildren<TextMesh>(true))
                    if (previous.transform.parent == arrow) Undo.DestroyObjectImmediate(previous.gameObject);
                labels.AddRange(RouteLabels(arrow, route));
                boards++;
            }
            sign.labels = labels.ToArray();
            sign.textMaterialTemplate = material;
            FitLabels(sign);
            labelsCreated += labels.Count;
            EditorUtility.SetDirty(sign);
            EditorSceneManager.MarkSceneDirty(sign.gameObject.scene);
            signs++;
        }
        AssetDatabase.SaveAssets();
        return "Split destination and distance labels: " + signs + " signs, " + boards + " boards, " + labelsCreated + " text meshes.";
    }
    private static void Sign(Transform root, ForestGameSession game, string name, string title,
        Vector2 junction, Vector2 postPosition, Material wood, Material postMaterial, Mesh arrowMesh,
        params ForestDirectionSign.Route[] routes)
    {
        var terrain = Terrain.activeTerrain;
        var obj = new GameObject(name); obj.transform.SetParent(root, false);
        Vector3 position = World(postPosition);
        position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
        obj.transform.position = position;
        var sign = obj.AddComponent<ForestDirectionSign>();
        sign.game = game; sign.readingTitle = title; sign.routes = routes;
        sign.textMaterialTemplate = TextMaterial();
        float top = 1.15f + (routes.Length - 1) * .43f;
        Cube("Wooden Post", obj.transform, Vector3.up * ((top + .38f) / 2),
            new Vector3(.16f, top + .38f, .16f), postMaterial, true);
        Cube("Stone Foot", obj.transform, Vector3.up * .1f, new Vector3(.4f, .2f, .4f),
            Material("DirectionSignStone", new Color(.39f, .40f, .36f)), false);
        var labels = new List<TextMesh>();
        for (int i = 0; i < routes.Length; i++)
        {
            Vector3 direction = routes[i].nextWaypoint - World(junction);
            direction.y = 0; direction.Normalize();
            var arrow = new GameObject(routes[i].destination + " Arrow");
            arrow.transform.SetParent(obj.transform, false);
            arrow.transform.localRotation = Quaternion.LookRotation(new Vector3(-direction.z, 0, direction.x), Vector3.up);
            arrow.transform.localPosition = new Vector3(0, top - i * .43f, 0) - arrow.transform.localRotation * Vector3.forward * .15f;
            arrow.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
            arrow.AddComponent<MeshRenderer>().sharedMaterial = wood;
            var stripe = Material("DirectionSignStripe" + routes[i].destination.Replace(" ", ""), routes[i].color);
            Cube("Route Color Front", arrow.transform, new Vector3(-1.075f, 0, -.072f), new Vector3(.06f, .28f, .018f), stripe, false);
            Cube("Route Color Back", arrow.transform, new Vector3(-1.075f, 0, .072f), new Vector3(.06f, .28f, .018f), stripe, false);
            labels.AddRange(RouteLabels(arrow.transform, routes[i]));
        }
        sign.labels = labels.ToArray(); sign.readingHeight = Mathf.Clamp(top - .3f, 1.35f, 1.9f);
        FitLabels(sign);
    }

    [MenuItem("Forest/Place Readable Junction Signs")]
    private static void ApplyFromMenu() { Apply(); }

    public static string Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Use edit mode to place junction signs.");
        var game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
        if (game == null || Terrain.activeTerrain == null) throw new InvalidOperationException("Gameplay scene and terrain are required.");
        if (GameObject.Find(RootName) != null) return "Readable junction signs already installed.";
        var root = new GameObject(RootName);
        var wood = Material("DirectionSignWood", new Color(.23f, .125f, .045f));
        var post = Material("DirectionSignPost", new Color(.33f, .19f, .075f));
        var mesh = ArrowMesh();
        Vector2 west = new Vector2(54, 78), forestTurn = new Vector2(54, 42);
        Vector2 mineTurn = new Vector2(110, 60), mineEast = new Vector2(110, 25), mineWest = new Vector2(88, 25);
        Vector2 farmTurn = new Vector2(112, 78), north = new Vector2(75, 119);
        Vector2 carpTurn = new Vector2(34, 131), digTurn = new Vector2(101, 142);
        Sign(root.transform, game, "Junction Home Hub", "집 앞 갈림길", Home, new Vector2(78.8f, 80.8f), wood, post, mesh,
            Route("벌목장", "도끼 · 모든 나무를 벌목", ForestColor, west, Forest, Home, west, forestTurn, Forest),
            Route("광산", "곡괭이로 채광 · 자원은 상인에게 판매", MineColor, mineTurn, Mine, Home, mineTurn, mineEast, mineWest, Mine),
            Route("농장", "괭이로 경작 · 수확물 판매", FarmColor, farmTurn, Farm, Home, farmTurn, Farm),
            Route("목공장", "망치로 목공 · 목재 판매", CarpentryColor, north, Carpentry, Home, north, carpTurn, Carpentry),
            Route("굴착장", "삽 · 땅 파기와 기초 작업", DiggingColor, north, Digging, Home, north, digTurn, Digging));
        Sign(root.transform, game, "Junction Northern Fork", "북쪽 작업장 갈림길", north, new Vector2(77.8f, 121.7f), wood, post, mesh,
            Route("목공장", "왼쪽 길 · 작업장 터와 목재 작업", CarpentryColor, carpTurn, Carpentry, north, carpTurn, Carpentry),
            Route("굴착장", "오른쪽 길 · 삽으로 굴착", DiggingColor, digTurn, Digging, north, digTurn, Digging),
            Route("우리 집", "도구와 휴식 · 시작 지점", new Color(.91f, .86f, .69f), Home, Home, north, Home));
        Sign(root.transform, game, "Forest Road West Bend", "벌목장으로 가는 길", west, new Vector2(51.2f, 80.6f), wood, post, mesh,
            Route("벌목장", "흙길을 따라 숲 안쪽으로", ForestColor, forestTurn, Forest, west, forestTurn, Forest),
            Route("우리 집", "집 앞 갈림길로 돌아가기", new Color(.91f, .86f, .69f), Home, Home, west, Home));
        Sign(root.transform, game, "Forest Road Inner Bend", "벌목장 입구", forestTurn, new Vector2(56.8f, 40), wood, post, mesh,
            Route("벌목장", "도끼 · 나무 줄기를 겨냥", ForestColor, Forest, Forest, forestTurn, Forest),
            Route("우리 집", "오른쪽 길을 따라 돌아가기", new Color(.91f, .86f, .69f), west, Home, forestTurn, west, Home));
        Sign(root.transform, game, "Mine Road Southern Bend", "광산으로 가는 길", mineTurn, new Vector2(112.8f, 62.2f), wood, post, mesh,
            Route("광산", "입구로 내려가 곡괭이로 채광하세요", MineColor, mineEast, Mine, mineTurn, mineEast, mineWest, Mine),
            Route("우리 집", "집 앞 갈림길로 돌아가기", new Color(.91f, .86f, .69f), Home, Home, mineTurn, Home));
        Sign(root.transform, game, "Mine Road Eastern Bend", "광산 입구 방향", mineEast, new Vector2(112.7f, 23.4f), wood, post, mesh,
            Route("광산", "흙길을 따라 왼쪽으로", MineColor, mineWest, Mine, mineEast, mineWest, Mine),
            Route("우리 집", "길을 따라 집으로", new Color(.91f, .86f, .69f), mineTurn, Home, mineEast, mineTurn, Home));
        Sign(root.transform, game, "Farm Road Bend", "농장으로 가는 길", farmTurn, new Vector2(113.8f, 75), wood, post, mesh,
            Route("농장", "평평한 작업장 · 삽 다음 괭이", FarmColor, Farm, Farm, farmTurn, Farm),
            Route("우리 집", "집 앞 갈림길로 돌아가기", new Color(.91f, .86f, .69f), Home, Home, farmTurn, Home));
        // Replace the former blank colored boards with readable destination markers.
        if (game.zones != null) for (int i = 0; i < game.zones.Length; i++)
        {
            var zone = game.zones[i];
            if (zone == null) continue;
            var emptyBoard = zone.transform.Find("Zone Sign");
            var oldPost = zone.transform.Find("Sign Post");
            if (emptyBoard != null) Undo.DestroyObjectImmediate(emptyBoard.gameObject);
            if (oldPost != null) Undo.DestroyObjectImmediate(oldPost.gameObject);
        }
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        AssetDatabase.SaveAssets();
        return "Placed 7 double-sided Korean route signs; home hub has all 5 destinations; north fork splits carpentry and digging.";
    }
}
