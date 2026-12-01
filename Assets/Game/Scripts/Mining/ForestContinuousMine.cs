using System;
using System.Collections.Generic;
using UnityEngine;

// One density volume replaces the authored excavation faces; their legacy IDs remain for old saves.
public sealed class ForestContinuousMine : MonoBehaviour
{
    public ForestSlopedMine mine;
    public ForestVoxelWorld terrain;
    public GameObject wallLantern;   // FEP_26_Lantern; hung on the cavern walls after the auto-dig
    [Tooltip("입구 방 목재 아치(RM_TimberFrames). 이 바닥 범위 안에서만 지표까지 팔 수 있다.")]
    public Renderer roofOpening;
    /// <summary>Chamber floor footprint in voxel-local xz (empty when unset = no roof protection).</summary>
    public Rect OpenRoofLocal()
    {
        if (roofOpening == null || terrain == null) return default;
        var b = roofOpening.bounds; var o = terrain.transform.position;
        return Rect.MinMaxRect(b.min.x - o.x, b.min.z - o.z, b.max.x - o.x, b.max.z - o.z);
    }
    // Diggable soil (user 2026-11-25): a round tube around the route, entrance to secret room. Nothing else exists;
    // digging it all out leaves the ramp down to the room. Radius covers the ×2 timber frames (16.4 m wide, ~10 m high).
    // TubeFloorDepth 0 (user 2026-11-26): the ramp floor is the bottom of the tube, so the path itself cannot be dug.
    public const float TubeRadius = 8.5f, TubeAxisHeight = 3.5f, TubeFloorDepth = 0f;
    private const float TubeBin = 4f;
    private Vector3[] tubeA, tubeAB; private List<int>[] tubeBins; private int tubeBinsX, tubeBinsZ;
    /// <summary>Signed distance (voxel-local) to the tube: capsules of TubeRadius around the route lifted by TubeAxisHeight,
    /// cut flat TubeFloorDepth under the ramp floor.</summary>
    public Func<Vector3, float> BuildDigTube()
    {
        if (mine == null || terrain == null || mine.route.Length < 2) return null;
        var o = terrain.transform.position; var size = (Vector3)terrain.cells * terrain.spacing; int n = mine.route.Length - 1;
        tubeA = new Vector3[n]; tubeAB = new Vector3[n];
        tubeBinsX = Mathf.CeilToInt(size.x / TubeBin) + 1; tubeBinsZ = Mathf.CeilToInt(size.z / TubeBin) + 1;
        tubeBins = new List<int>[tubeBinsX * tubeBinsZ];
        float reach = TubeRadius + 8f;   // queries come from chunk centres up to ~4 m outside the wall
        for (int i = 0; i < n; i++)
        {
            Vector3 a = mine.route[i].position - o, b = mine.route[i + 1].position - o; tubeA[i] = a; tubeAB[i] = b - a;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach) / TubeBin)), x1 = Mathf.Min(tubeBinsX - 1, Mathf.FloorToInt((Mathf.Max(a.x, b.x) + reach) / TubeBin));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, b.z) - reach) / TubeBin)), z1 = Mathf.Min(tubeBinsZ - 1, Mathf.FloorToInt((Mathf.Max(a.z, b.z) + reach) / TubeBin));
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { var bin = tubeBins[x + tubeBinsX * z] ?? (tubeBins[x + tubeBinsX * z] = new List<int>()); bin.Add(i); }
        }
        MapChamberSlab(o);
        return TubeDistance;
    }
    // Under the entrance chamber's floor slab (outside its opening) the top SlabSkin metres stay solid: digging there
    // made a thin gap under the slab where the player got stuck and saw the void below (user 2026-11-26).
    private const float SlabSkin = 2.5f, SlabCell = .5f, MinHeadroom = 2.6f;
    private bool[] slab; private Vector2 slabOrigin; private int slabW, slabH; private float chamberTop;
    private void MapChamberSlab(Vector3 o)
    {
        slab = null; var roof = OpenRoofLocal(); if (roof.width <= 0) return;
        chamberTop = terrain.surfaceY - .15f - o.y;
        slabOrigin = roof.min; slabW = Mathf.CeilToInt(roof.width / SlabCell) + 1; slabH = Mathf.CeilToInt(roof.height / SlabCell) + 1; slab = new bool[slabW * slabH];
        float top = terrain.surfaceY + 4f;
        for (int j = 0; j < slabH; j++) for (int i = 0; i < slabW; i++)
        {
            var p = new Vector3(o.x + slabOrigin.x + i * SlabCell, top, o.z + slabOrigin.y + j * SlabCell);
            foreach (var hit in Physics.RaycastAll(p, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponent<ForestVoxelChunk>() == null && hit.collider.name.Contains("Floor")) { slab[i + slabW * j] = true; break; }
        }
    }
    /// <summary>Chunks (voxel-local box) holding the soil that fills the chamber floor opening: kept built whenever the
    /// player is near the mine, so the opening never shows the timbers and the void below (user 2026-11-26).</summary>
    public bool CoversOpening(Bounds localBox)
    {
        if (slab == null || localBox.max.y < chamberTop - 3f || localBox.min.y > chamberTop + 1f) return false;
        var roof = OpenRoofLocal(); if (localBox.max.x < roof.xMin || localBox.min.x > roof.xMax || localBox.max.z < roof.yMin || localBox.min.z > roof.yMax) return false;
        for (float z = localBox.min.z; z <= localBox.max.z; z += SlabCell) for (float x = localBox.min.x; x <= localBox.max.x; x += SlabCell)
        { var q = new Vector3(x, chamberTop, z); if (!UnderSlab(q) && x >= roof.xMin && x <= roof.xMax && z >= roof.yMin && z <= roof.yMax) return true; }
        return false;
    }
    public const float OpeningPreloadDistance = 80f;
    private bool UnderSlab(Vector3 q)
    {
        if (slab == null) return false;
        int i = Mathf.RoundToInt((q.x - slabOrigin.x) / SlabCell), j = Mathf.RoundToInt((q.z - slabOrigin.y) / SlabCell);
        return i >= 0 && j >= 0 && i < slabW && j < slabH && slab[i + slabW * j];
    }
    /// <summary>Nearest route segment in plan view: horizontal distance and the ramp floor height there (voxel-local).</summary>
    private bool NearestFloor(Vector3 q, out float distance, out float floor)
    {
        distance = float.MaxValue; floor = 0;
        if (tubeBins == null) return false;
        int bx = Mathf.FloorToInt(q.x / TubeBin), bz = Mathf.FloorToInt(q.z / TubeBin);
        if (bx < 0 || bz < 0 || bx >= tubeBinsX || bz >= tubeBinsZ || tubeBins[bx + tubeBinsX * bz] == null) return false;
        var q2 = new Vector2(q.x, q.z); float best = float.MaxValue;
        foreach (int i in tubeBins[bx + tubeBinsX * bz])
        {
            var a = new Vector2(tubeA[i].x, tubeA[i].z); var ab = new Vector2(tubeAB[i].x, tubeAB[i].z);
            float t = ab.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(q2 - a, ab) / ab.sqrMagnitude) : 0;
            float d = (q2 - (a + ab * t)).magnitude; float y = tubeA[i].y + tubeAB[i].y * t;
            // Where the spiral passes over itself (entrance slope 40 m above the last slope), a ramp only counts for
            // points within its own tube height; otherwise the upper floor won and left a hole at route 46.
            float score = d + (q.y < y - 3f || q.y > y + TubeAxisHeight + TubeRadius + 1f ? 1000f : 0f);
            if (score < best) { best = score; distance = d; floor = y; }
        }
        return distance < float.MaxValue;
    }
    /// <summary>Top of the stone path along the ramp (drawn with the path material instead of soil).</summary>
    public bool IsPathSurface(Vector3 local) => NearestFloor(local, out float d, out float floor) && d < RampHalfWidth && Mathf.Abs(local.y - floor) < .75f;
    /// <summary>An ore of this size would sit on or in the path slab.</summary>
    public bool TouchesPath(Vector3 local, float size) => NearestFloor(local, out float d, out float floor) && d < RampHalfWidth + size && local.y > floor - 1f - size && local.y < floor + size + .3f;
    // The round part is the union of the segment capsules; the floor is ONE height, the ramp straight below/above in plan
    // view. (Per-segment floors let the next, lower segment's clamped end reach back under the upper ramp, which opened
    // diggable soil below the path near the entrance and showed the void under the map — user 2026-11-26.)
    private float TubeDistance(Vector3 q)
    {
        int bx = Mathf.FloorToInt(q.x / TubeBin), bz = Mathf.FloorToInt(q.z / TubeBin);
        if (bx < 0 || bz < 0 || bx >= tubeBinsX || bz >= tubeBinsZ || tubeBins[bx + tubeBinsX * bz] == null) return 99f;
        float round = 99f;
        foreach (int i in tubeBins[bx + tubeBinsX * bz])
        {
            var ab = tubeAB[i]; float t = ab.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(q - tubeA[i], ab) / ab.sqrMagnitude) : 0;
            round = Mathf.Min(round, (q - tubeA[i] - ab * t - Vector3.up * TubeAxisHeight).magnitude - TubeRadius);
        }
        float d = round; bool hasFloor = NearestFloor(q, out _, out float floor);
        if (hasFloor) d = Mathf.Max(d, floor - TubeFloorDepth - q.y);
        if (UnderSlab(q))
        {
            float ceiling = chamberTop - SlabSkin;
            // Where the room left under the slab is lower than a standing player, close the whole column: a 0.7 m crawl
            // wedge there let a jumping player be pushed through the wall and fall under the map (escape test 2026-11-26).
            if (hasFloor && ceiling - floor < MinHeadroom) return Mathf.Max(d, SlabCell * 1.5f);
            d = Mathf.Max(d, q.y - ceiling);
        }
        return d;
    }
    /// <summary>The tube as it was when the ore list was generated (2026-11-25): keeps ore IDs and today's saves valid.</summary>
    public float OreTubeDistance(Vector3 q)
    {
        int bx = Mathf.FloorToInt(q.x / TubeBin), bz = Mathf.FloorToInt(q.z / TubeBin);
        if (tubeBins == null || bx < 0 || bz < 0 || bx >= tubeBinsX || bz >= tubeBinsZ || tubeBins[bx + tubeBinsX * bz] == null) return 99f;
        float best = 99f;
        foreach (int i in tubeBins[bx + tubeBinsX * bz])
        {
            var ab = tubeAB[i]; float t = ab.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(q - tubeA[i], ab) / ab.sqrMagnitude) : 0;
            var floor = tubeA[i] + ab * t;
            best = Mathf.Min(best, Mathf.Max((q - floor - Vector3.up * TubeAxisHeight).magnitude - TubeRadius, floor.y - .5f - q.y));
        }
        return best;
    }
    /// <summary>The secret room's timber box (world); its inside is opened as air whatever size the room is scaled to.</summary>
    public Bounds RoomBox()
    {
        if (mine != null) foreach (var r in mine.GetComponentsInChildren<Renderer>(true)) if (r.name.EndsWith("TruthRoom_Open_TimberFrames")) return r.bounds;
        return default;
    }
    public Bounds RoomAirLocal()
    {
        var b = RoomBox(); if (b.size == Vector3.zero || terrain == null) return default;
        float floor = mine.route.Length > 0 ? mine.route[mine.route.Length - 1].position.y : b.min.y;
        // a little past the timbers, so the frames stand free inside the room instead of in the soil
        var air = new Bounds(); air.SetMinMax(new Vector3(b.min.x - .4f, floor, b.min.z - .4f), new Vector3(b.max.x + .4f, b.max.y + .3f, b.max.z));
        air.center -= terrain.transform.position; return air;
    }
    public void HideLegacyGround()
    {
        foreach(var cell in mine.cells)if(cell!=null)
        {if(cell.face!=null)cell.face.SetActive(false);foreach(var collider in cell.GetComponentsInChildren<Collider>(true))collider.enabled=false;}
        foreach(Transform module in mine.transform)
        {
            if(!module.name.StartsWith("SM14_Slope")&&!module.name.StartsWith("MG14_Bend")&&!module.name.StartsWith("MG14_Passing"))continue;
            foreach(var collider in module.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            foreach(var renderer in module.GetComponentsInChildren<Renderer>(true))
                foreach(var material in renderer.sharedMaterials)
                    if(material!=null&&(material.name.Contains("Soil")||material.name.Contains("Earth")||material.name.Contains("Rock")||material.name.Contains("Stone"))){renderer.enabled=false;break;}
        }
    }
    private void OnEnable(){if(mine!=null)HideLegacyGround();if(Application.isPlaying&&GetComponent<ForestMineSections>()==null)gameObject.AddComponent<ForestMineSections>();}
    public static ForestContinuousMine Ensure(ForestSlopedMine mine)
    {
        var existing=mine.GetComponentInChildren<ForestContinuousMine>(true);if(existing!=null){existing.HideLegacyGround();return existing;}
        var go=new GameObject("Continuous excavatable ground");go.transform.SetParent(mine.transform,false);go.transform.rotation=Quaternion.identity;go.transform.localScale=Vector3.one;
        var controller=go.AddComponent<ForestContinuousMine>();controller.mine=mine;
        var world=go.AddComponent<ForestVoxelWorld>();controller.terrain=world;world.game=mine.game;world.observer=mine.game.player.transform;world.worldId="main-continuous-mine";world.spacing=.5f;world.loadDistance=16;world.depthGated=true;world.surfaceY=mine.entrance.position.y;
        Vector3 min=mine.entrance.position,max=min;foreach(var point in mine.route){min=Vector3.Min(min,point.position);max=Vector3.Max(max,point.position);}
        min-=new Vector3(6,7,6);max+=new Vector3(6,5,6);go.transform.position=min;
        world.cells=Vector3Int.CeilToInt((max-min)/world.spacing);world.cells=Vector3Int.Max(Vector3Int.one*8,Vector3Int.Min(Vector3Int.one*256,world.cells));
        var openings=new List<Vector4>();
        for(float z=min.z-1;z<=mine.entrance.position.z+2;z+=.5f)
        {var p=new Vector3(mine.entrance.position.x,mine.entrance.position.y+1.4f,z)-min;openings.Add(new Vector4(p.x,p.y,p.z,1.65f));}
        if(mine.route.Length>0)
        {
            var center=mine.route[mine.route.Length-1].position+Vector3.up*1.05f-min;
            // Keep the room's ceiling below the T5 boundary so an upper-tier roof cannot be bypassed.
            for(float z=-3;z<=3;z+=.5f)for(float x=-3;x<=3;x+=.5f)openings.Add(new Vector4(center.x+x,center.y,center.z+z,1.2f));
        }
        world.initialAir=openings.ToArray();
        var shader=Shader.Find("Forest/Continuous Ground");if(shader==null)shader=Shader.Find("Universal Render Pipeline/Lit");
        var material=new Material(shader){name="Continuous soil depth gradient"};material.SetColor("_BaseColor",new Color(.52f,.34f,.2f));material.SetColor("_DeepColor",new Color(.11f,.09f,.075f));material.SetFloat("_SurfaceY",world.surfaceY);material.SetFloat("_DepthRange",23);world.soil=world.rock=material;
        var definitions=new List<ForestVoxelOreDefinition>();
        if(mine.game.expedition!=null)for(int i=0;i<mine.game.expedition.mineralModels.Length;i++)
        {
            var d=ScriptableObject.CreateInstance<ForestVoxelOreDefinition>();d.item=(ForestResource)((int)ForestResource.Coal+i);d.oreId=d.item.ToString();d.displayName=ForestResourceInventory.Name(d.item);d.prefab=mine.game.expedition.mineralModels[i];d.probability=.08f;d.depthRange=new Vector2(i<3?1:8,30);d.requiredTier=i<3?2:i<5?3:4;d.salePrice=i<3?80:180;definitions.Add(d);
        }
        world.oreTypes=definitions.ToArray();var anchor=new GameObject("Continuous mine safe return").transform;anchor.SetParent(go.transform);anchor.position=mine.entrance.position-mine.entrance.forward*3+Vector3.up*.15f;anchor.rotation=mine.entrance.rotation;world.returnPoint=anchor;
        controller.HideLegacyGround();return controller;
    }
    // ── Excavator auto-dig: mounted click clears every bit of soil, leaving the roof, the spiral ramp and the secret (truth) room. ──
    public static bool AnyBusy { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetBusy() { AnyBusy = false; }
    public bool Busy { get; private set; }
    // Ramp and walk tunnel ×2 (user 2026-11-25: "통로의 크기를 2배로"); was 2.6 / 1.65.
    private const float RampHalfWidth = 5.2f, RoofThickness = 3.5f, TunnelRadius = 3.3f, RoomWall = 1.4f;   // shell 1 m beyond the room air (air reaches .4 m past the timbers)
    private float[] excavation; private ForestVoxelField excavationField; private Bounds roomBox;
    public bool TryAutoExcavate()
    {
        var game = mine != null ? mine.game : null;
        if (game == null || !game.CanControl || Busy || AnyBusy || terrain == null) return false;
        if (terrain.Excavated) { game.Notify("이미 비밀의 방까지 모두 파냈습니다"); return false; }
        var ex = game.expedition != null ? System.Linq.Enumerable.FirstOrDefault(game.expedition.vehicles, v => v.kind == ForestVehicle.VehicleKind.Excavator) : null;
        if (ex == null || !ex.Owned || ForestVehicle.Mounted(game) != ex) { game.Notify("미니 굴착기에 탑승한 뒤 본 광산에서 좌클릭하세요"); return false; }
        if (!mine.Contains(ex.transform.position) && !terrain.Contains(ex.transform.position)) { game.Notify("본 광산 안에서 자동 굴착할 수 있습니다"); return false; }
        // Park on the ramp where it opens into the cavern, facing down the ramp (facing the room put the bucket into the buried masonry).
        int view = Mathf.Min(17, mine.route.Length - 2);
        Vector3 spot = mine.route[view].position;
        Vector3 look = mine.route[view + 1].position - spot; look.y = 0;
        var facing = Quaternion.LookRotation(look.sqrMagnitude > .01f ? look : Vector3.forward);
        // No PrepareLanding here: the coroutine builds every chunk a few per frame, and driving is locked until it finishes.
        var mounted = ForestVehicle.Mounted(game); if (mounted != null) mounted.ReleaseRider(false);
        var state = ex.Capture(); state.position = spot + Vector3.up * .05f; state.rotation = facing; ex.Restore(state);
        game.player.ResetPosition(spot + facing * Vector3.left * 1.6f, facing);
        Physics.SyncTransforms();
        if (!ex.TryMount()) { game.Notify("굴착기에 탑승할 수 없습니다"); return false; }
        game.player.transform.rotation = facing;
        StartCoroutine(AutoExcavate());
        return true;
    }
    private const string CavernLights = "Excavated cavern lights";
    /// <summary>Tunnel kit pieces only make sense inside soil; after the auto-dig they would float, so swap them for cavern lights.</summary>
    public void ShowExcavatedLayout(bool excavated)
    {
        if (mine == null) return;
        foreach (Transform module in mine.transform)
            if (module.name.StartsWith("SM14_Slope") || module.name.StartsWith("MG14_Bend") || module.name.StartsWith("MG14_Passing")) module.gameObject.SetActive(!excavated);
        var old = transform.Find(CavernLights);
        // Detach before Destroy: a reset and a load in one frame would otherwise find the dying root and skip rebuilding.
        if (!excavated) { if (old != null) { old.SetParent(null); Destroy(old.gameObject); } return; }
        if (old != null || mine.route.Length == 0) return;
        var root = new GameObject(CavernLights).transform; root.SetParent(transform, false);
        void Add(Vector3 position, float range, float intensity, Color color)
        { var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = position; l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = color; l.shadows = LightShadows.None; }
        for (int i = 4; i < mine.route.Length - 4; i += 8) Add(mine.route[i].position + Vector3.up * 3.5f, 24, 14f, new Color(1f, .78f, .5f));
        var room = mine.route[mine.route.Length - 1].position;
        Add(room + Vector3.up * 2f, 11, 3.5f, new Color(.75f, .9f, 1f));   // the secret room glows cooler than the warm ramp lamps
        if (wallLantern != null) StartCoroutine(HangWallLanterns(root));
    }
    /// <summary>Hangs lanterns on the soil walls beside the ramp. A reload builds chunks over time, so unplaced slots retry until their wall exists.</summary>
    private System.Collections.IEnumerator HangWallLanterns(Transform root)
    {
        var slots = new List<(Vector3 from, Vector3 dir)>();
        for (int i = 2; i < mine.route.Length - 3; i += 3)
        {
            Vector3 a = mine.route[i].position, along = mine.route[i + 1].position - a; along.y = 0; along.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, along);
            slots.Add((a + Vector3.up * 2f, side)); slots.Add((a + Vector3.up * 2f, -side));
        }
        for (int attempt = 0; attempt < 120 && slots.Count > 0 && root != null; attempt++)
        {
            if (terrain.Excavated && !Busy)
                for (int i = slots.Count - 1; i >= 0; i--)
                {
                    var (from, dir) = slots[i];
                    if (!Physics.Raycast(from + dir * 1.5f, dir, out var hit, 5.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                        hit.collider.GetComponent<ForestVoxelChunk>() == null || Mathf.Abs(hit.normal.y) > .5f) continue;
                    var normal = new Vector3(hit.normal.x, 0, hit.normal.z).normalized;
                    Vector3 at = hit.point + normal * .22f + Vector3.down * .3f;   // lantern radius .19, hook a little below the probe
                    var lantern = Instantiate(wallLantern, at, Quaternion.LookRotation(normal), root); lantern.name = "Wall lantern";
                    foreach (var c in lantern.GetComponentsInChildren<Collider>()) Destroy(c);
                    var bracket = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(bracket.GetComponent<Collider>());
                    bracket.name = "Bracket"; bracket.transform.SetParent(lantern.transform, false);
                    bracket.transform.localPosition = new Vector3(0, .63f, -.16f); bracket.transform.localScale = new Vector3(.05f, .05f, .36f);
                    bracket.GetComponent<Renderer>().sharedMaterial = lantern.GetComponentInChildren<Renderer>().sharedMaterial;
                    var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(lantern.transform, false); l.transform.localPosition = new Vector3(0, .35f, .5f);
                    // URP point lights fall off with distance²; 16 reaches the far side of the 5 m ramp.
                    l.type = LightType.Point; l.range = 14; l.intensity = 16f; l.color = new Color(1f, .76f, .45f); l.shadows = LightShadows.None;
                    slots.RemoveAt(i);
                }
            yield return new WaitForSeconds(.5f);
        }
    }
    // ── Auto-dig cinematic (user 2026-11-25: 15 s, film-like) ──
    // The finished shape is computed first, under a black title card. During the show the soil shader hides everything
    // below a descending soil plane, so the cavern can be revealed top-down without rebuilding chunks once per layer.
    // Only chunks whose surface really changes are rebuilt (solid -> air chunks have no mesh before or after), nearest first;
    // the plane never passes a nearby chunk that is not finished yet.
    public const float CinematicSeconds = 15f;
    // The tube mine has ~1,000 chunks to rebuild, so the dig barely waits for them; 8.6 s keeps the film at ~15 s (measured 2026-11-25).
    private const float TitleSeconds = 1.6f, DigSeconds = 8.6f, FlySeconds = 2.3f, RoomSeconds = 1.4f, ReturnSeconds = .9f, BuildMs = 26f;
    private System.Collections.IEnumerator AutoExcavate()
    {
        var game = mine.game; Busy = AnyBusy = true; terrain.HoldStreaming = true;
        var f = terrain.Field; int cs = terrain.chunkSize; var origin = terrain.transform.position; float step = f.Spacing;
        var film = ForestMineCinematic.Begin(game.tool != null && game.tool.viewCamera != null ? game.tool.viewCamera : Camera.main).transform;
        GameObject cap = null; var pending = new List<Vector3Int>(); bool finished = false;
        var lamps = new List<(Light light, float intensity)>(); Light roomLight = null;
        try
        {
            // Keep the driver's view visible while the target shape is calculated.
            float start = Time.time;
            ForestMineCinematic.Caption = "미니 굴착기 · 전면 굴착";
            var grid = (f.Size - Vector3Int.one) / cs + Vector3Int.one;
            var changed = new bool[grid.x * grid.y * grid.z]; var air = new bool[changed.Length]; var solid = new bool[changed.Length];
            int Index(int x, int y, int z) => x + grid.x * (y + grid.y * z);
            var budget = System.Diagnostics.Stopwatch.StartNew();
            for (int y = f.Size.y - 1; y >= 0; y--)
            {
                for (int z = 0; z <= f.Size.z; z++) for (int x = 0; x <= f.Size.x; x++)
                {
                    var p = new Vector3Int(x, y, z); float now = f.At(p), d = now;
                    bool inside = x >= 1 && z >= 1 && y >= 1 && x < f.Size.x && z < f.Size.z;
                    if (inside) { d = ExcavatedDensity(p); if (d < now) f.Changes[f.Key(p)] = d; else d = now; }
                    // a chunk's mesh reads its cells plus one on each side
                    int x0 = Mathf.Max(0, (x - 1) / cs), x1 = Mathf.Min(grid.x - 1, (x + 1) / cs), y0 = Mathf.Max(0, (y - 1) / cs), y1 = Mathf.Min(grid.y - 1, (y + 1) / cs), z0 = Mathf.Max(0, (z - 1) / cs), z1 = Mathf.Min(grid.z - 1, (z + 1) / cs);
                    for (int cz = z0; cz <= z1; cz++) for (int cy = y0; cy <= y1; cy++) for (int cx = x0; cx <= x1; cx++)
                    { int i = Index(cx, cy, cz); if (d > 0) solid[i] = true; else air[i] = true; if (d < now) changed[i] = true; }
                }
                ForestMineCinematic.Letterbox = Mathf.Clamp01((Time.time - start) / .6f); ForestMineCinematic.Black = .22f * Mathf.Clamp01((Time.time - start) / .5f);
                ForestMineCinematic.CaptionAlpha = Mathf.Clamp01((Time.time - start - .4f) / .4f);
                if (budget.ElapsedMilliseconds > 60) { yield return null; budget.Restart(); }
            }
            for (int cz = 0; cz < grid.z; cz++) for (int cy = 0; cy < grid.y; cy++) for (int cx = 0; cx < grid.x; cx++)
            {
                int i = Index(cx, cy, cz); var key = new Vector3Int(cx, cy, cz);
                // rebuild where a surface appears, or where a loaded chunk's old surface must go
                if (changed[i] && ((air[i] && solid[i]) || terrain.HasChunk(key))) pending.Add(key);
            }
            terrain.RetireOresInAir();
            for (int i = 0; i + 1 < mine.route.Length; i++)   // ores in the ramp edge would block the walkway
                terrain.RetireOresInLegacyTunnel(mine.route[i].position + Vector3.up * TunnelRadius, mine.route[i + 1].position + Vector3.up * TunnelRadius, RampHalfWidth);
            ShowExcavatedLayout(true);
            var root = transform.Find(CavernLights);
            var roomPos = mine.route[mine.route.Length - 1].position;
            if (root != null) foreach (var l in root.GetComponentsInChildren<Light>())
            { if ((l.transform.position - roomPos).sqrMagnitude < 9f) roomLight = l; else lamps.Add((l, l.intensity)); l.intensity = 0; }
            float shapeDone = Time.time - start;
            while (!ForestMineCinematic.SkipRequested && Time.time - start < TitleSeconds) { ForestMineCinematic.CaptionAlpha = Mathf.Clamp01((Time.time - start - .4f) / .4f); yield return null; }
            Debug.Log("[Auto-dig film] shape " + shapeDone.ToString("F2") + "s, chunks to rebuild " + pending.Count + ", title ends " + (Time.time - start).ToString("F2") + "s");

            // 2. The dig — a crane shot circling under the roof, following the soil plane down.
            float top = terrain.surfaceY - .15f - RoofThickness, bottom = roomPos.y - .1f;
            Vector3 size = (Vector3)f.Size * step, centre = origin + size * .5f;
            float radius = Mathf.Min(size.x, size.z) * .3f, turn = Mathf.Atan2(mine.entrance.position.z - centre.z, mine.entrance.position.x - centre.x);
            // Still black: finish the ground around the first camera position so the fade-in shows no gaps.
            var opening = new Vector3(centre.x + Mathf.Cos(turn) * radius, Mathf.Clamp(top + 7f, bottom + 3f, top - 1.2f), centre.z + Mathf.Sin(turn) * radius);
            film.position = opening; film.rotation = Quaternion.LookRotation(new Vector3(centre.x, top - 1f, centre.z) - opening);
            for (float wait = 0; !ForestMineCinematic.SkipRequested && wait < 1.5f && LowestReady(pending, opening, origin, cs * step, 20f) > top; wait += Time.deltaTime)
            { BuildNear(pending, opening, 40, top); yield return null; }
            cap = SoilPlane(origin, size);
            float front = top, dig = 0, nextDust = 0; var random = new System.Random(terrain.seed); int lastBeat = -1;
            Vector3 camPos = film.position;
            // The view opens out of darkness: the camera sees 14 m at first and widens only as far as the ground is finished.
            var lens = film.GetComponent<Camera>(); float sight = 14f; lens.farClipPlane = sight;
            // A slow shape pass (just after loading) comes out of the dig, so the film stays near 15 s.
            float digSlot = Mathf.Max(5f, DigSeconds - Mathf.Max(0f, shapeDone - TitleSeconds));
            while (!ForestMineCinematic.SkipRequested && (front > bottom + .01f || dig < digSlot))
            {
                dig += Time.deltaTime; float k = Mathf.Clamp01(dig / digSlot);
                float target = Mathf.Lerp(top, bottom, k * k * (3 - 2 * k));
                BuildNear(pending, film.position, BuildMs, front);
                if (LowestReady(pending, film.position, origin, cs * step, sight + 10f) <= front + .01f) sight = Mathf.Min(ForestMineCinematic.FarClip, sight + Time.deltaTime * 14f);
                lens.farClipPlane = sight;
                front = Mathf.Max(target, LowestReady(pending, film.position, origin, cs * step, sight + 6f), bottom);
                ForestMineCinematic.Reveal(true, front); cap.transform.position = new Vector3(0, front + .01f, 0);
                // camera: slow orbit, a few metres above the plane, always under the roof
                float angle = turn + dig * .09f, height = Mathf.Clamp(front + 7f, bottom + 3f, top - 1.2f);
                Vector3 want = new Vector3(centre.x + Mathf.Cos(angle) * radius, height, centre.z + Mathf.Sin(angle) * radius);
                camPos = Vector3.Lerp(camPos, want, dig < .05f ? 1f : 1f - Mathf.Exp(-Time.deltaTime * 2.5f));
                film.position = camPos; film.rotation = Quaternion.Slerp(film.rotation, Quaternion.LookRotation(new Vector3(centre.x, front - 1f, centre.z) - camPos), 1f - Mathf.Exp(-Time.deltaTime * 3f));
                ForestMineCinematic.Black = .22f * Mathf.Clamp01(1f - dig / .7f); ForestMineCinematic.CaptionAlpha = Mathf.Clamp01(1f - (dig - .5f) / .6f);
                // dust bursts and dig thumps, closer together as the pit deepens
                if (dig >= nextDust)
                {
                    for (int n = 0; n < 3; n++)
                    {
                        var at = new Vector3(centre.x + ((float)random.NextDouble() - .5f) * radius * 1.6f, front + .2f, centre.z + ((float)random.NextDouble() - .5f) * radius * 1.6f);
                        ForestWorkEffects.Play(ForestWorkEffects.Effect.Soil, at, Vector3.up, 3f);
                    }
                    ForestSounds.Play(ForestSoundId.SoilDig, null, .55f, .12f);
                    nextDust = dig + Mathf.Lerp(.5f, .16f, k);
                }
                // ramp lamps light up as the soil above them is gone
                for (int i = 0; i < lamps.Count; i++) { var (l, full) = lamps[i]; if (l != null && l.transform.position.y > front + 1.5f) l.intensity = Mathf.MoveTowards(l.intensity, full, full * Time.deltaTime * 2f); }
#if UNITY_EDITOR
                int beat = Mathf.FloorToInt(dig / 2f); if (beat != lastBeat) { lastBeat = beat; ForestMineCinematic.DebugCapture("dig-" + (dig).ToString("00.0") + "s"); }
#endif
                yield return null;
            }
            Debug.Log("[Auto-dig film] dig ends " + (Time.time - start).ToString("F2") + "s, chunks left " + pending.Count);
            ForestMineCinematic.Reveal(false, 0); Destroy(cap); cap = null;
            foreach (var (l, full) in lamps) if (l != null) l.intensity = full;

            // 3. Fly down the last stretch of the ramp to the secret room.
            int from = Mathf.Max(0, mine.route.Length - 12), door = Mathf.Max(0, mine.route.Length - 3);
            if (!ForestMineCinematic.SkipRequested && game.tool != null && game.tool.viewCamera != null)
            {
                film.SetPositionAndRotation(game.tool.viewCamera.transform.position, game.tool.viewCamera.transform.rotation);
                film.GetComponent<Camera>().farClipPlane = ForestMineCinematic.FarClip;
                ForestMineCinematic.ShowFilm();
            }
            Vector3 flyStart = film.position; Quaternion flyLook = film.rotation;
            for (float t = 0; t < FlySeconds && !ForestMineCinematic.SkipRequested; t += Time.deltaTime)
            {
                float k = t / FlySeconds, e = k * k * (3 - 2 * k);
                float along = Mathf.Lerp(from, door, e); int a = Mathf.FloorToInt(along), b = Mathf.Min(a + 1, mine.route.Length - 1);
                Vector3 onRamp = Vector3.Lerp(mine.route[a].position, mine.route[b].position, along - a) + Vector3.up * 2.6f;
                film.position = Vector3.Lerp(flyStart, onRamp, Mathf.Clamp01(k * 2.2f));
                Vector3 ahead = Vector3.Lerp(mine.route[Mathf.Min(b + 2, mine.route.Length - 1)].position, roomPos, e) + Vector3.up * 1.4f;
                film.rotation = Quaternion.Slerp(flyLook, Quaternion.LookRotation(ahead - film.position), Mathf.Clamp01(k * 3f));
                BuildNear(pending, film.position, 22);
#if UNITY_EDITOR
                if (k > .5f && lastBeat < 100) { lastBeat = 100; ForestMineCinematic.DebugCapture("fly"); }
#endif
                yield return null;
            }

            // 4. The room lights up.
            ForestSounds.Play(ForestSoundId.MineSectionClear);
            ForestMineCinematic.Caption = "비밀의 방이 드러났습니다";
            float roomFull = roomLight != null ? 3.5f : 0;
            for (float t = 0; t < RoomSeconds && !ForestMineCinematic.SkipRequested; t += Time.deltaTime)
            {
                float k = t / RoomSeconds;
                if (roomLight != null) roomLight.intensity = k < .35f ? Mathf.Lerp(0, roomFull * 2.6f, k / .35f) : Mathf.Lerp(roomFull * 2.6f, roomFull, (k - .35f) / .65f);   // flare, then settle
                film.position = Vector3.Lerp(film.position, roomPos + (film.position - roomPos).normalized * 5f + Vector3.up * .4f, Time.deltaTime * .8f);
                film.rotation = Quaternion.Slerp(film.rotation, Quaternion.LookRotation(roomPos + Vector3.up * 1.2f - film.position), Time.deltaTime * 3f);
                ForestMineCinematic.CaptionAlpha = Mathf.Clamp01(k * 4f);
                BuildNear(pending, film.position, 22);
#if UNITY_EDITOR
                if (k > .4f && lastBeat < 101) { lastBeat = 101; ForestMineCinematic.DebugCapture("room"); }
#endif
                yield return null;
            }
            if (roomLight != null) roomLight.intensity = roomFull;

            // 5. Fade through black back to the driver's seat.
            if(ForestMineCinematic.SkipRequested)
            {
                ForestMineCinematic.ReturnToPlayer();
                ForestMineCinematic.Black=.22f;
                ForestMineCinematic.Caption="발밑과 하차 공간을 준비하고 있습니다";
                ForestMineCinematic.CaptionAlpha=1;
            }
            Vector3 landing = game.player.transform.position;
            while(LowestReady(pending,landing,origin,cs*step,18f)>float.NegativeInfinity)
            { BuildNear(pending,landing,BuildMs); yield return null; }
            terrain.SetExcavated(true); finished = true;
            if (!ForestMineCinematic.SkipRequested)
            {
                for (float t = 0; t < ReturnSeconds * .45f; t += Time.deltaTime) { ForestMineCinematic.Black = t / (ReturnSeconds * .45f); BuildNear(pending, film.position, 22); yield return null; }
                ForestMineCinematic.Black = 1f; ForestMineCinematic.ReturnToPlayer();
            }
            ForestMineCinematic.CaptionAlpha = 0;
            var seat = game.player.transform.position;
            for (float t = 0; t < ReturnSeconds * .55f; t += Time.deltaTime)
            {
                float k = t / (ReturnSeconds * .55f);
                ForestMineCinematic.Black = (ForestMineCinematic.SkipRequested ? .22f : 1f) * (1f - k); ForestMineCinematic.Letterbox = 1f - k;
                BuildNear(pending, seat, 12);   // the driver's own view first
                yield return null;
            }
            Debug.Log("[Auto-dig film] back to the player " + (Time.time - start).ToString("F2") + "s, chunks left " + pending.Count);
        }
        finally
        {
            if (cap != null) Destroy(cap);
            if (!finished) { terrain.SetExcavated(true); foreach (var (l, full) in lamps) if (l != null) l.intensity = full; if (roomLight != null) roomLight.intensity = 3.5f; }
            ForestMineCinematic.End(); Busy = AnyBusy = false; terrain.HoldStreaming = false;
            if (pending.Count > 0) StartCoroutine(FinishInBackground(pending));
        }
        game.Notify("비밀의 방이 드러났습니다 · E로 하차한 뒤 경사로를 따라 내려가세요");
    }
    /// <summary>Flat soil cap covering the whole volume; the cavern below it is still "in the ground".</summary>
    private GameObject SoilPlane(Vector3 origin, Vector3 size)
    {
        var mesh = new Mesh { name = "Auto-dig soil plane" };
        mesh.vertices = new[] { new Vector3(origin.x, 0, origin.z), new Vector3(origin.x + size.x, 0, origin.z), new Vector3(origin.x + size.x, 0, origin.z + size.z), new Vector3(origin.x, 0, origin.z + size.z) };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 }; mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject("Auto-dig soil plane"); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = terrain.soil;
        return go;
    }
    /// <summary>Rebuild the pending chunks nearest the camera for up to `ms` milliseconds this frame.</summary>
    private void BuildNear(List<Vector3Int> pending, Vector3 camera, float ms, float front = float.NegativeInfinity)
    {
        if (pending.Count == 0) return;
        float chunk = terrain.chunkSize * terrain.Field.Spacing; var o = terrain.transform.position;
        // chunks the plane is about to uncover come first, then whatever is nearest the camera
        float Score(Vector3Int k) => (o + ((Vector3)k + Vector3.one * .5f) * chunk - camera).sqrMagnitude + (o.y + (k.y + 1) * chunk > front - chunk ? 0f : 1e6f);
        pending.Sort((a, b) => Score(a).CompareTo(Score(b)));
        var sw = System.Diagnostics.Stopwatch.StartNew(); int done = 0;
        while (done < pending.Count && sw.Elapsed.TotalMilliseconds < ms) terrain.RebuildChunk(pending[done++]);
        pending.RemoveRange(0, done);
        if (done > 0) Physics.SyncTransforms();
    }
    /// <summary>The plane may not pass below the top of any unfinished chunk near the camera.</summary>
    private static float LowestReady(List<Vector3Int> pending, Vector3 camera, Vector3 origin, float chunk, float range)
    {
        float lowest = float.NegativeInfinity;
        foreach (var key in pending)
        {
            var c = origin + ((Vector3)key + Vector3.one * .5f) * chunk;
            if ((c - camera).sqrMagnitude < range * range) lowest = Mathf.Max(lowest, origin.y + (key.y + 1) * chunk);
        }
        return lowest;
    }
    /// <summary>Far chunks the show never looked at are finished quietly afterwards (unloaded ones stream in with the new shape).</summary>
    private System.Collections.IEnumerator FinishInBackground(List<Vector3Int> pending)
    {
        while (pending.Count > 0)
        {
            if (Busy) yield break;
            Vector3 observer = mine != null && mine.game != null && mine.game.player != null ? mine.game.player.transform.position : transform.position;
            BuildNear(pending, observer, 6);
            yield return null;
        }
    }
    private void RebuildSome(HashSet<Vector3Int> queue, int budget)
    {
        var done = new List<Vector3Int>();
        foreach (var key in queue) { if (budget-- <= 0) break; done.Add(key); terrain.RebuildChunk(key); }
        foreach (var key in done) queue.Remove(key);
        Physics.SyncTransforms();
    }
    /// <summary>Target density (positive = solid) after the auto-dig; never above the cell's original density.</summary>
    public float ExcavatedDensity(Vector3Int p)
    {
        var f = terrain.Field;
        if (excavationField != f) { excavationField = f; roomBox = default; columns = new Segment[(f.Size.x + 1) * (f.Size.z + 1)][]; excavation = new float[(f.Size.x + 1) * (f.Size.y + 1) * (f.Size.z + 1)]; for (int i = 0; i < excavation.Length; i++) excavation[i] = float.NaN; }
        int key = f.Key(p); if (!float.IsNaN(excavation[key])) return excavation[key];
        // The auto-dig clears only the dig tube; on both sides of its wall the value is the distance to it, so the
        // mesher puts the wall and path floor exactly on the boundary.
        float zone = f.ZoneDistance != null ? f.ZoneDistance((Vector3)p * f.Spacing) : -99f;
        if (zone > 0) return excavation[key] = zone < f.Spacing * 2 ? Mathf.Min(f.Original(p), zone) : f.Original(p);   // only the wall skin changes
        if (mine.route == null || mine.route.Length == 0) return excavation[key] = f.Original(p);   // no route: nothing to dig out
        Vector3 w = terrain.transform.position + (Vector3)p * f.Spacing;
        Vector3 room = mine.route[mine.route.Length - 1].position;
        float pitFloor = room.y - .1f, ceiling = terrain.surfaceY - .15f;
        // In front of the entrance the generator already trims a 3m air slab under the chamber floor; keep the roof below it.
        float roofBottom = ceiling - RoofThickness - (w.z <= mine.entrance.position.z - .25f ? 3f : 0f);
        // Under the entrance chamber's floor opening no soil roof stays (user 2026-11-25): the dug tube opens straight into the chamber.
        bool underChamber = f.OpenRoof.width > 0 && f.OpenRoof.Contains(new Vector2(p.x * f.Spacing, p.z * f.Spacing));
        float keep = underChamber ? pitFloor - w.y : Mathf.Max(pitFloor - w.y, w.y - roofBottom);
        // Secret room shell: a solid box around the original room air; the ramp tunnel below cuts its doorway.
        var rb = roomBox.size != Vector3.zero ? roomBox : (roomBox = RoomBox());
        if (rb.size == Vector3.zero) rb = new Bounds(room + Vector3.up * 1.2f, new Vector3(8.4f, 2.4f, 8.4f));
        keep = Mathf.Max(keep, Mathf.Min(Mathf.Min(rb.extents.x + RoomWall - Mathf.Abs(w.x - rb.center.x), rb.extents.z + RoomWall - Mathf.Abs(w.z - rb.center.z)), rb.max.y + RoomWall - w.y));
        float tunnel = float.MaxValue;
        foreach (var s in Column(p.x, p.z, w))
        {
            keep = Mathf.Max(keep, Mathf.Min(RampHalfWidth - s.d, s.floor - w.y));
            float dy = w.y - (s.floor + TunnelRadius);
            tunnel = Mathf.Min(tunnel, Mathf.Sqrt(s.d * s.d + dy * dy) - TunnelRadius);
        }
        return excavation[key] = Mathf.Min(f.Original(p), Mathf.Max(Mathf.Min(keep, tunnel), zone));
    }
    private struct Segment { public float d, floor; }
    private Segment[][] columns;
    // Route segments near one (x,z) column; farther ones only add air that is already air (cut-off 2m beyond the ramp).
    private Segment[] Column(int x, int z, Vector3 w)
    {
        int index = x + (terrain.Field.Size.x + 1) * z; if (columns[index] != null) return columns[index];
        var list = new List<Segment>(); var q = new Vector2(w.x, w.z);
        for (int i = 0; i + 1 < mine.route.Length; i++)
        {
            Vector3 a = mine.route[i].position, b = mine.route[i + 1].position;
            var a2 = new Vector2(a.x, a.z); var ab = new Vector2(b.x, b.z) - a2;
            float t = ab.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(q - a2, ab) / ab.sqrMagnitude) : 0;
            float d = (q - (a2 + ab * t)).magnitude;
            if (d < RampHalfWidth + 2f) list.Add(new Segment { d = d, floor = Mathf.Lerp(a.y, b.y, t) });
        }
        return columns[index] = list.ToArray();
    }
    public void ImportClearedLegacyRoute(int[] hits)
    {
        // The route has more segments than legacy cells (the Truth Room doorway was added later): the last cell covers the rest.
        int n=Mathf.Min(hits.Length,mine.cells.Length);
        for(int i=0;n>0&&i+1<mine.route.Length;i++)
        {
            int c=Mathf.Min(i,n-1);if(hits[c]<mine.cells[c].requiredHits)continue;
            // The doorway segment keeps its floor level with the room floor (no step at the room edge).
            float lift=i<n?1.4f:1.75f;
            var a=mine.route[i].position+Vector3.up*lift;var b=mine.route[i+1].position+Vector3.up*lift;int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.5f));
            for(int step=0;step<=steps;step++)terrain.Carve(Vector3.Lerp(a,b,step/(float)steps),1.65f);
            terrain.RetireOresInLegacyTunnel(a,b,1.65f);
        }
        HideLegacyGround();
    }
}
