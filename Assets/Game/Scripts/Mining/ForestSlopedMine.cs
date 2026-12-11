using UnityEngine;

public sealed class ForestSlopedMine : MonoBehaviour
{
    public ForestGameSession game;
    public ForestContinuousMine continuousTerrain;
    public Transform entrance;
    public Transform[] route = new Transform[0];
    // shortcut: fixed excavation slices, use streamed chunks when extending beyond this authored route.
    public ForestDigCell[] cells = new ForestDigCell[0];
    public float MaxDepth { get; private set; }
    public float Depth => game != null && game.player != null && Contains(game.player.transform.position) ? Mathf.Max(0, entrance.position.y - game.player.transform.position.y) : 0;
    private void OnEnable() { RefreshAppearance(); }
    public void RefreshAppearance()
    {
        if (entrance == null) return;
        var block = new MaterialPropertyBlock();
        foreach (Transform module in transform)
        {
            if (!module.name.StartsWith("SM14_Slope") && !module.name.StartsWith("MG14_Bend") && !module.name.StartsWith("MG14_Passing")) continue;
            foreach (var renderer in module.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string name = materials[i].name;
                    bool soil = name.Contains("Soil") || name.Contains("Earth");
                    if (!soil && !name.Contains("Rock") && !name.Contains("DarkStone")) continue;
                    float y = renderer.bounds.center.y;
                    if (name.Contains("Depth_") && int.TryParse(name.Substring(name.LastIndexOf('_') + 1), out int band))
                        y = module.TransformPoint(new Vector3(0, -(band % 12 + .5f) * .21255656f, band % 12 + .5f)).y;
                    float depth = Mathf.Clamp01((entrance.position.y - y) / 46f);   // mine doubled 2026-11-24
                    Color shallow = soil ? new Color(.54f,.37f,.22f) : new Color(.48f,.43f,.37f);
                    Color deep = soil ? new Color(.16f,.14f,.12f) : new Color(.14f,.15f,.17f);
                    block.Clear(); block.SetColor("_BaseColor", Color.Lerp(shallow, deep, depth));
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }
    }
    public bool Contains(Vector3 point)
    {
        if (route == null || route.Length < 2) return false;
        for (int i = 1; i < route.Length; i++)
        {
            var a = route[i - 1].position; var b = route[i].position;
            var direction = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(point - a, direction) / direction.sqrMagnitude);
            var floor = Vector3.Lerp(a, b, t);
            if (new Vector2(point.x - floor.x, point.z - floor.z).sqrMagnitude < 25 && point.y > floor.y - 2 && point.y < floor.y + 5) return true;
        }
        return false;
    }
    private void Update() { MaxDepth = Mathf.Max(MaxDepth, Depth); }
    public void ResetMine() { foreach (var cell in cells) cell.Restore(0); MaxDepth = 0;continuousTerrain?.HideLegacyGround(); }
    public int[] Capture() { var hits = new int[cells.Length]; for (int i = 0; i < hits.Length; i++) hits[i] = cells[i].Hits; return hits; }
    public bool Valid(int[] hits, float depth)
    {
        if (hits == null || hits.Length != cells.Length || float.IsNaN(depth) || float.IsInfinity(depth) || depth < 0 || depth > 1000) return false;
        for (int i = 0; i < hits.Length; i++) if (hits[i] < 0 || hits[i] > cells[i].requiredHits) return false;
        return true;
    }
    public void Restore(int[] hits, float depth) { for (int i = 0; i < hits.Length; i++) cells[i].Restore(hits[i]); MaxDepth = depth; }
    public void ReturnToEntrance()
    {
        if (game == null || !game.IsPlaying || entrance == null) return;
        if (continuousTerrain != null && continuousTerrain.terrain != null) { continuousTerrain.terrain.ReturnToSafety(); return; }
        var vehicle = ForestVehicle.Mounted(game);
        if (vehicle != null) vehicle.ReleaseRider(false);
        game.player.ResetPosition(entrance.position + entrance.forward * -3 + Vector3.up * .15f, entrance.rotation);
        game.tool.contactLimiter?.ResetContact(); game.Notify("광산 입구로 돌아왔습니다");
        ForestSounds.Play(ForestSoundId.PortalTravel, pitchJitter: 0f);
    }
}
