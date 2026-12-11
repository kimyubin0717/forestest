using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Left/right clicks extend the matching existing arm, then return it to guard.</summary>
[DefaultExecutionOrder(-75)]
[DisallowMultipleComponent]
public sealed class ForestPlayerPunch : MonoBehaviour
{
    public ForestWhitePlayerAnimation rig;
    private const float Duration = .34f, ExtensionTime = .10f, FistRadius = .095f;
    private const float MinReach = .22f, MinGuard = .18f, MinTravel = .16f;
    private float leftStarted = float.NegativeInfinity, rightStarted = float.NegativeInfinity;
    private bool leftContact, rightContact, hadControl;

    private void Awake() { if (rig == null) rig = GetComponent<ForestWhitePlayerAnimation>(); }
    private bool CanPunch => isActiveAndEnabled && rig != null && rig.player != null && rig.player.game != null &&
        rig.player.game.CanControl && rig.player.vehicle == null && rig.tool != null && rig.tool.viewCamera != null &&
        (!rig.tool.Equipped || rig.player.game.SelectedSlot < 6);
    public bool IsPunching => Time.time - leftStarted < Duration || Time.time - rightStarted < Duration;

    private void Update()
    {
        bool acceptClick = CanPunch && hadControl;
        hadControl = CanPunch;
        if (!acceptClick || Mouse.current == null) return;
        if (Mouse.current.leftButton.wasPressedThisFrame && ForestGiantTree.AimedWithAxe(rig.tool, out _) == null) TryPunch(true);
        if (Mouse.current.rightButton.wasPressedThisFrame) TryPunch(false);
    }

    public bool TryPunch(bool left)
    {
        if (!CanPunch || Time.time - (left ? leftStarted : rightStarted) < Duration) return false;
        rig.tool.SetEquipped(false);
        if (left) { leftStarted = Time.time; leftContact = false; }
        else { rightStarted = Time.time; rightContact = false; }
        return true;
    }

    private void LateUpdate()
    {
        if (!CanPunch || rig.tool.Equipped)
        { leftStarted = rightStarted = float.NegativeInfinity; return; }
        Pose(true, leftStarted, ref leftContact);
        Pose(false, rightStarted, ref rightContact);
    }

    private void Pose(bool left, float started, ref bool contacted)
    {
        float elapsed = Time.time - started;
        float extension = elapsed < ExtensionTime ? Mathf.SmoothStep(0, 1, elapsed / ExtensionTime) :
            1 - Mathf.SmoothStep(0, 1, (elapsed - ExtensionTime) / (Duration - ExtensionTime));
        float side = left ? -1 : 1;
        var camera = rig.tool.viewCamera.transform;
        Vector3 guard = new Vector3(side * .30f, -.24f, .42f);
        Vector3 extended = new Vector3(side * .10f, -.12f, .98f);
        // Close to a wall, compress the punch toward the camera instead of pulling the fist back,
        // so it still visibly travels forward. Uniform scaling keeps the same screen position.
        if (Reach(camera, extended, out float reach, out RaycastHit wall))
        {
            float extendedDepth = Mathf.Max(reach, MinReach);
            float guardDepth = Mathf.Clamp(extendedDepth - MinTravel, MinGuard, guard.z);
            guard *= guardDepth / guard.z;
            extended *= Mathf.Max(extendedDepth, guardDepth) / extended.z;
            rig.PoseHand(left, camera.TransformPoint(Vector3.Lerp(guard, extended, extension)), camera.rotation, 1 - extension);
            if (!contacted && extension > .85f && elapsed >= 0 && elapsed <= ExtensionTime + .06f)
            {
                contacted = true;
                Vector3 point = wall.distance > 0 ? wall.point : camera.TransformPoint(extended);
                if (rig.tool.feedback != null) rig.tool.feedback.EmitPunch(point);
            }
            return;
        }
        Vector3 target = camera.TransformPoint(Vector3.Lerp(guard, extended, extension));
        // Sweep from beside the camera so even a nearby wall can stop the fist.
        Vector3 origin = camera.TransformPoint(new Vector3(0, -.22f, .02f));
        Vector3 delta = target - origin;
        var hits = Physics.SphereCastAll(origin, FistRadius, delta.normalized, delta.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float nearest = delta.magnitude;
        RaycastHit contact = default;
        bool blocked = false;
        foreach (var hit in hits)
        {
            if (hit.transform.IsChildOf(rig.player.transform) || hit.distance >= nearest) continue;
            nearest = hit.distance; contact = hit; blocked = true;
        }
        if (blocked)
        {
            target = origin + delta.normalized * Mathf.Max(0, nearest - .015f);
            if (!contacted && elapsed >= 0 && elapsed <= ExtensionTime + .06f)
            {
                contacted = true;
                if (rig.tool.feedback != null) rig.tool.feedback.EmitPunch(contact.point);
            }
        }
        rig.PoseHand(left, target, camera.rotation, 1 - extension);
    }

    /// <summary>Forward depth (camera space) the fist centre can reach along the punch line before an obstacle.</summary>
    private bool Reach(Transform camera, Vector3 extended, out float reach, out RaycastHit wall)
    {
        Vector3 direction = camera.TransformDirection(extended.normalized);
        var hits = Physics.SphereCastAll(camera.position, FistRadius, direction, extended.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity; wall = default;
        foreach (var hit in hits)
        {
            if (hit.transform.IsChildOf(rig.player.transform) || hit.distance >= nearest) continue;
            nearest = hit.distance; wall = hit;
        }
        reach = float.IsPositiveInfinity(nearest) ? extended.z : nearest * extended.normalized.z - .015f;
        return reach < extended.z;
    }

    private void OnDisable()
    {
        leftStarted = rightStarted = float.NegativeInfinity;
        hadControl = false;
    }
}