using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Interior finish and doorway lighting for the final record chamber.</summary>
internal sealed class ForestTruthRoom : MonoBehaviour
{
    private readonly List<Material> materials = new List<Material>();
    private readonly List<Mesh> meshes = new List<Mesh>();
    private Texture2D falloff;
    private Material haze;
    private Light doorwayLight;
    private Vector3 bookCenter;
    private ForestSlopedMine mine;
    private Transform doorHinge;
    private BoxCollider doorCollider;
    private float halfWidth, depth, height;
    internal const string DoorPrompt = "이상한 문 열기 · E";

    internal static ForestTruthRoom Create(ForestSlopedMine mine, Bounds bounds)
    {
        if (mine == null || mine.route == null || mine.route.Length < 2 || bounds.size == Vector3.zero) return null;
        var record = System.Array.Find(mine.game.expedition.records, r => r != null && r.index == 3);
        if (record == null) return null;

        var book = System.Array.Find(record.GetComponentsInChildren<Transform>(true), t => t.name == "MG14_TruthBook_Pose");
        var timber = System.Array.Find(mine.GetComponentsInChildren<Renderer>(true), r => r.name.EndsWith("TruthRoom_Open_TimberFrames"));
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (book == null || timber == null || shader == null || book.GetComponentInChildren<Renderer>(true) == null) return null;

        var inside = mine.route[mine.route.Length - 1].position;
        var previous = mine.route[mine.route.Length - 2].position;
        var forward = Vector3.ProjectOnPlane(inside - previous, Vector3.up).normalized;
        if (forward == Vector3.zero) return null;
        var right = Vector3.Cross(Vector3.up, forward);
        float halfDepth = Vector3.Dot(Abs(forward), bounds.extents);
        float halfWidth = Vector3.Dot(Abs(right), bounds.extents) - .55f;
        float depth = halfDepth * 2f - .2f;
        float height = Mathf.Min(4.65f, bounds.size.y - .55f);

        var entrance = bounds.center - forward * (halfDepth - .12f);
        entrance.y = inside.y + .035f;
        var root = new GameObject("White truth chamber");
        root.transform.SetParent(mine.transform, false);
        root.transform.SetPositionAndRotation(entrance, Quaternion.LookRotation(forward));
        var room = root.AddComponent<ForestTruthRoom>();
        room.mine = mine;
        room.halfWidth = halfWidth;
        room.depth = depth;
        room.height = height;
        var exterior = System.Array.Find(timber.transform.parent.GetComponentsInChildren<Renderer>(true),
            r => r.name.EndsWith("TruthRoom_Open_EarthEnd"));
        room.Build(shader, halfWidth, depth, height, exterior != null ? exterior.sharedMaterial : null);
        room.PlaceBook(record, book, entrance.y);

        var original = timber.transform.parent;
        if (original.parent != null && original.parent.name == "MG14_TruthRoom_Open Placement") original = original.parent;
        foreach (var renderer in original.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
        foreach (var collider in original.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var light in original.GetComponentsInChildren<Light>(true)) light.enabled = false;
        return room;
    }

    private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    private void Build(Shader shader, float halfWidth, float depth, float height, Material exterior)
    {
        var floor = Finish(shader, "Ivory floor", new Color(.88f, .876f, .862f));
        var walls = Finish(shader, "White walls", new Color(.96f, .956f, .948f));
        var returnWall = Finish(shader, "White side wall", new Color(.925f, .934f, .94f));
        var ceiling = Finish(shader, "White ceiling", new Color(.98f, .981f, .983f));
        float width = halfWidth * 2f;
        const float thickness = .18f;
        const float openingHalfWidth = 1.9f;
        const float openingHeight = 3.35f;

        Panel("Floor", new Vector3(0, -thickness * .5f, depth * .5f), new Vector3(width, thickness, depth), floor);
        Panel("Ceiling", new Vector3(0, height + thickness * .5f, depth * .5f), new Vector3(width, thickness, depth), ceiling);
        Panel("Rear wall", new Vector3(0, height * .5f, depth), new Vector3(width + thickness * 2f, height, thickness), walls);
        Panel("Left wall", new Vector3(-halfWidth - thickness * .5f, height * .5f, depth * .5f), new Vector3(thickness, height, depth), returnWall);
        Panel("Right wall", new Vector3(halfWidth + thickness * .5f, height * .5f, depth * .5f), new Vector3(thickness, height, depth), walls);
        float jambWidth = halfWidth - openingHalfWidth;
        float jamb = openingHalfWidth + jambWidth * .5f;
        Panel("Doorway left wall", new Vector3(-jamb, height * .5f, 0), new Vector3(jambWidth, height, thickness), returnWall);
        Panel("Doorway right wall", new Vector3(jamb, height * .5f, 0), new Vector3(jambWidth, height, thickness), walls);
        Panel("Doorway header", new Vector3(0, (height + openingHeight) * .5f, 0), new Vector3(openingHalfWidth * 2, height - openingHeight, thickness), walls);
        if (exterior != null)
        {
            const float skin = .022f;
            float front = -(thickness + skin) * .5f;
            Panel("Rock outside the left jamb", new Vector3(-jamb, height * .5f, front), new Vector3(jambWidth, height, skin), exterior, false);
            Panel("Rock outside the right jamb", new Vector3(jamb, height * .5f, front), new Vector3(jambWidth, height, skin), exterior, false);
            Panel("Rock outside the header", new Vector3(0, (height + openingHeight) * .5f, front),
                new Vector3(openingHalfWidth * 2, height - openingHeight, skin), exterior, false);
        }
        doorHinge = new GameObject("Hidden stone door hinge").transform;
        doorHinge.SetParent(transform, false);
        doorHinge.localPosition = new Vector3(-1.88f, 0, 0);
        var stone = Finish(shader, "Sealed stone door", new Color(.30f, .29f, .27f));
        var trim = Finish(shader, "Stone door seam", new Color(.42f, .40f, .36f));
        var door = Panel("Hidden stone door", Vector3.zero, new Vector3(3.76f, 3.29f, .23f), stone);
        door.SetParent(doorHinge, false);
        door.localPosition = new Vector3(1.88f, 1.67f, 0);
        doorCollider = door.GetComponent<BoxCollider>();
        var seam = Panel("Hidden stone door inset", new Vector3(0, 1.67f, -.124f),
            new Vector3(3.24f, 2.80f, .022f), trim, false);
        seam.SetParent(doorHinge, false);
        seam.localPosition = new Vector3(1.88f, 1.67f, -.128f);
        var inside = Panel("White door interior", Vector3.zero, new Vector3(3.75f, 3.28f, .022f), walls, false);
        inside.SetParent(doorHinge, false);
        inside.localPosition = new Vector3(1.88f, 1.67f, .128f);
        BuildSpill(shader);
    }

    private void PlaceBook(ForestRecord record, Transform book, float floorHeight)
    {
        var bookRenderers = book.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in record.GetComponentsInChildren<Renderer>(true))
            if (!renderer.transform.IsChildOf(book)) renderer.enabled = false;
        book.localScale *= .64f;
        book.rotation = Quaternion.LookRotation(transform.forward, Vector3.up) * Quaternion.Euler(-90f, 0, 0);
        var bounds = BookBounds(bookRenderers);
        book.position += Vector3.up * (floorHeight + .015f - bounds.min.y);
        bounds = BookBounds(bookRenderers);
        bookCenter = bounds.center;

        var interaction = record.GetComponent<BoxCollider>();
        if (interaction != null)
        {
            interaction.center = record.transform.InverseTransformPoint(bookCenter + Vector3.up * .075f);
            interaction.size = new Vector3(.88f, .32f, .62f);
        }

        var bookLight = new GameObject("Soft light on the record").AddComponent<Light>();
        bookLight.transform.SetParent(transform, false);
        bookLight.transform.position = bookCenter + new Vector3(.2f, 2.25f, .75f);
        bookLight.type = LightType.Point;
        bookLight.color = new Color(1, .97f, .91f);
        bookLight.range = 4.75f;
        bookLight.intensity = 8;
        bookLight.shadows = LightShadows.None;

        var shade = Transparent(haze.shader, "Record contact shadow");
        shade.SetColor("_BaseColor", new Color(.24f, .22f, .19f, .28f));
        Vector3 center = transform.InverseTransformPoint(bookCenter);
        center.y = .006f;
        Quad("Record contact shadow", shade, center + new Vector3(-.68f, 0, -.4f),
            center + new Vector3(.68f, 0, -.4f), center + new Vector3(.68f, 0, .4f), center + new Vector3(-.68f, 0, .4f));
    }

    private static Bounds BookBounds(Renderer[] renderers)
    {
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private Material Finish(Shader shader, string name, Color color)
    {
        var material = new Material(shader) { name = name };
        material.SetColor("_BaseColor", color);
        materials.Add(material);
        return material;
    }

    private Transform Panel(string name, Vector3 center, Vector3 size, Material material, bool solid = true)
    {
        var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = name;
        panel.transform.SetParent(transform, false);
        panel.transform.localPosition = center;
        panel.transform.localScale = size;
        panel.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!solid)
        {
            var collider = panel.GetComponent<BoxCollider>();
            collider.enabled = false;
            Destroy(collider);
        }
        return panel.transform;
    }

    private Material Transparent(Shader shader, string name)
    {
        var material = Finish(shader, name, Color.white);
        material.SetTexture("_BaseMap", falloff);
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetFloat("_Surface", 1);
        material.SetFloat("_Cull", (int)CullMode.Off);
        material.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (int)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        return material;
    }

    private void BuildSpill(Shader shader)
    {
        const int size = 64;
        falloff = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { name = "Soft doorway falloff", wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; ++y)
        for (int x = 0; x < size; ++x)
        {
            Vector2 p = new Vector2(x, y) * (2f / (size - 1)) - Vector2.one;
            float alpha = Mathf.SmoothStep(0, 1, 1 - p.magnitude);
            pixels[x + y * size] = new Color32(255, 255, 255, (byte)(alpha * 255));
        }
        falloff.SetPixels32(pixels);
        falloff.Apply(false, true);
        haze = Transparent(shader, "White doorway light");

        Quad("Doorway diffusion", haze, new Vector3(-2.13f, -.12f, -.115f), new Vector3(2.13f, -.12f, -.115f),
            new Vector3(2.13f, 3.58f, -.115f), new Vector3(-2.13f, 3.58f, -.115f));
        for (int side = -1; side <= 1; side += 2)
        {
            float center = side * 1.86f;
            Quad("White light along the door edge", haze, new Vector3(center - .53f, -.46f, -.13f),
                new Vector3(center + .53f, -.46f, -.13f), new Vector3(center + .53f, 3.81f, -.13f), new Vector3(center - .53f, 3.81f, -.13f));
        }
        Quad("Light pooling beyond the door", haze, new Vector3(-3.2f, .065f, -6.5f), new Vector3(3.2f, .065f, -6.5f),
            new Vector3(1.95f, .064f, .5f), new Vector3(-1.95f, .064f, .5f));
        Quad("Light in the passage", haze, new Vector3(-3.5f, .28f, -6.2f), new Vector3(3.5f, .28f, -6.2f),
            new Vector3(1.9f, 2.05f, .06f), new Vector3(-1.9f, 2.05f, .06f));

        doorwayLight = new GameObject("White light spilling into the tunnel").AddComponent<Light>();
        doorwayLight.transform.SetParent(transform, false);
        doorwayLight.transform.localPosition = new Vector3(0, 1.75f, -.58f);
        doorwayLight.type = LightType.Point;
        doorwayLight.color = new Color(1f, .963f, .91f);
        doorwayLight.range = 10f;
        doorwayLight.shadows = LightShadows.None;
        SetSpill(0);
    }

    private void Quad(string name, Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        var mesh = new Mesh { name = name };
        mesh.vertices = new[] { a, b, c, d };
        mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        meshes.Add(mesh);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    internal void SetSpill(float amount)
    {
        haze.SetColor("_BaseColor", new Color(1f, .976f, .93f, amount));
        doorwayLight.intensity = amount * 29f;
        doorwayLight.enabled = amount > 0;
    }

    internal void SetDoor(float open)
    {
        doorHinge.localRotation = Quaternion.Euler(0, -88f * open, 0);
        doorCollider.enabled = open < .99f;
    }

    internal bool Contains(Vector3 point)
    {
        var local = transform.InverseTransformPoint(point);
        return Mathf.Abs(local.x) < halfWidth && local.z > .15f && local.z < depth &&
            local.y > -.4f && local.y < height;
    }

    internal void Enter(ForestGameSession game)
    {
        game.tool.SetEquipped(false);
        Vector3 feet = transform.TransformPoint(new Vector3(0, .05f, Mathf.Min(2.62f, depth * .45f)));
        Vector3 direction = bookCenter + Vector3.up * .25f - (feet + Vector3.up * 1.6f);
        Vector3 horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
        game.player.ResetPosition(feet, Quaternion.LookRotation(horizontal.sqrMagnitude > .01f ? horizontal : transform.forward));
        game.view.pitch = -Mathf.Atan2(direction.y, Mathf.Max(.1f, horizontal.magnitude)) * Mathf.Rad2Deg;
        game.view.ApplyLookDelta(Vector2.zero);
        Physics.SyncTransforms();
    }

    internal static ForestTruthRoom FocusedDoor(ForestGameSession game)
    {
        var camera = game?.tool?.viewCamera;
        if (camera == null || !Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 3.5f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
        var room = hit.collider.GetComponentInParent<ForestTruthRoom>();
        return room != null && room.mine.game == game && room.doorCollider == hit.collider ? room : null;
    }

    internal void Interact()
    {
        var game = mine.game;
        if (!game.CanControl) return;
        if (game.expedition.EndingBSeen) { SetDoor(1f); return; }
        if (Contains(game.player.transform.position))
        {
            game.NotifyImportant("문이 열리지 않는다. 바닥의 일지를 읽어보자.");
            return;
        }
        mine.continuousTerrain?.OpenTruthDoor(this);
    }

    private void OnDestroy()
    {
        foreach (var material in materials) Destroy(material);
        foreach (var mesh in meshes) Destroy(mesh);
        if (falloff != null) Destroy(falloff);
    }
}
