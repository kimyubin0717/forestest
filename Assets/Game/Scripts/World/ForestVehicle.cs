using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class ForestVehicle : MonoBehaviour
{
    public enum VehicleKind { Bicycle, Excavator }
    [Serializable] public sealed class State
    {
        public string id;
        public Vector3 position;
        public Quaternion rotation;
        public bool owned, mounted;
    }
    public string vehicleId;
    public VehicleKind kind;
    public ForestGameSession game;
    public Transform seat, bucket, boom, stick, bucketPivot, slew;
    public int price;
    public bool startsOwned;
    public Vector3 initialPosition;
    public Quaternion initialRotation = Quaternion.identity;
    public Vector3 collisionCenter, collisionExtents;
    public bool Owned { get; private set; }
    public static ForestVehicle Mounted(ForestGameSession g) => g == null || g.player == null ? null : g.player.vehicle;
    public float Speed => game == null || game.player == null ? 0 : kind == VehicleKind.Excavator ? game.player.moveSpeed * .7f : game.player.sprintSpeed * 1.7f;
    public string DisplayName => kind == VehicleKind.Excavator ? "미니 굴착기" : "자전거";
    private CharacterController controller;
    private float fallSpeed, nextDig;
    private bool restoreEquipped;
    private Renderer[] riderHands;
    private bool[] handsVisible;

    private void Awake() { controller = GetComponent<CharacterController>(); Owned = startsOwned; }
    public void ResetVehicle()
    {
        ReleaseRider(false);
        if (controller == null) controller = GetComponent<CharacterController>();
        controller.enabled = false;
        transform.SetPositionAndRotation(initialPosition, initialRotation);
        controller.enabled = true;
        Owned = startsOwned; fallSpeed = 0;
    }
    public static ForestVehicle Focused(ForestGameSession g)
    {
        if (g == null || g.tool == null || g.tool.viewCamera == null) return null;
        var camera = g.tool.viewCamera.transform;
        if (!Physics.Raycast(camera.position, camera.forward, out var hit, 3.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
        var vehicle = hit.collider.GetComponentInParent<ForestVehicle>();
        return vehicle != null && vehicle.game == g ? vehicle : null;
    }
    public bool Buy()
    {
        if (Owned || game == null || game.State != ForestGameSession.ScreenState.Shop || game.ActiveMerchant == null ||
            !game.ActiveMerchant.CanTrade(game) || price < 0 || !game.wallet.TrySpend(price)) return false;
        Owned = true; return true;
    }
    public bool TryMount()
    {
        if (!Owned || game == null || !game.CanControl || Mounted(game) != null || seat == null ||
            Vector3.Distance(game.player.transform.position, transform.position) > 4.5f) return false;
        restoreEquipped = game.tool.Equipped;
        game.tool.SetEquipped(false);
        game.player.GetComponent<CharacterController>().enabled = false;
        game.player.vehicle = this;
        var rig = game.player.GetComponent<ForestWhitePlayerAnimation>();
        riderHands = rig != null && rig.firstPersonAnimator != null ? rig.firstPersonAnimator.GetComponentsInChildren<Renderer>() : new Renderer[0];
        handsVisible = riderHands.Select(r => r.enabled).ToArray();
        foreach (var hand in riderHands) hand.enabled = false;
        FollowRider(); return true;
    }
    public bool TryDismount()
    {
        if (Mounted(game) != this) return false;
        foreach (var offset in new[] { Vector3.left * 1.6f, Vector3.right * 1.6f, Vector3.back * 2.4f, Vector3.forward * 3.2f })
        {
            Vector3 candidate = transform.TransformPoint(offset);
            if (!Physics.Raycast(candidate + Vector3.up * 3, Vector3.down, out var ground, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                ground.transform.IsChildOf(transform) || ground.normal.y < .7f || Mathf.Abs(ground.point.y - transform.position.y) > 1.2f) continue;
            candidate = ground.point + Vector3.up * .06f;
            if (Physics.OverlapCapsule(candidate + Vector3.up * .29f, candidate + Vector3.up * 1.51f, .28f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Any(c => !c.transform.IsChildOf(game.player.transform))) continue;
            ReleaseRider(true);
            game.player.ResetPosition(candidate, game.player.transform.rotation);
            return true;
        }
        game.Notify("하차 공간이 막혀 있습니다. 조금 이동한 뒤 E를 누르세요."); return false;
    }
    public void ReleaseRider(bool restoreTool)
    {
        if (Mounted(game) != this) return;
        game.player.vehicle = null;
        if (riderHands != null) for (int i = 0; i < riderHands.Length; i++) if (riderHands[i] != null) riderHands[i].enabled = handsVisible[i];
        game.player.GetComponent<CharacterController>().enabled = true;
        if (restoreTool) game.tool.SetEquipped(restoreEquipped);
    }
    private bool ClearAt(Vector3 position, Quaternion rotation)
    {
        bool clear = !Physics.OverlapBox(position + rotation * collisionCenter, collisionExtents, rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Any(c => !c.transform.IsChildOf(transform) && !c.transform.IsChildOf(game.player.transform));
        if (!clear || bucket == null) return clear;
        Vector3 point = position + rotation * transform.InverseTransformPoint(bucket.position) + Vector3.up * .35f;
        return !Physics.OverlapBox(point, new Vector3(.45f, .3f, .45f), rotation,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Any(c => !c.transform.IsChildOf(transform) && !c.transform.IsChildOf(game.player.transform));
    }
    public void Drive(Vector2 input, float seconds)
    {
        if (Mounted(game) != this || !game.CanControl) return;
        AdvanceDrive(input, seconds);
    }
    private void AdvanceDrive(Vector2 input, float seconds)
    {
        // shortcut: accept up to 1s per call; revisit if maximumDeltaTime is raised above 1s.
        if (!float.IsFinite(seconds) || seconds <= 0 || seconds > 1f ||
            !float.IsFinite(input.x) || !float.IsFinite(input.y)) return;
        input = new Vector2(Mathf.Clamp(input.x, -1, 1), Mathf.Clamp(input.y, -1, 1));
        int steps = Mathf.CeilToInt(seconds / .05f);
        float step = seconds / steps;
        for (int i = 0; i < steps; i++) DriveStep(input, step);
    }
    private void DriveStep(Vector2 input, float seconds)
    {
        var rotation = transform.rotation * Quaternion.Euler(0, input.x * 65f * seconds, 0);
        if (ClearAt(transform.position, rotation)) transform.rotation = rotation;
        Vector3 delta = transform.forward * Mathf.Clamp(input.y, -1, 1) * Speed * seconds;
        // Sweep the body and bucket; the controller supplies gravity and slope/step handling.
        if (delta.sqrMagnitude > 0 && Physics.BoxCastAll(transform.position + transform.rotation * collisionCenter,
            collisionExtents, delta.normalized, transform.rotation, delta.magnitude + .02f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Any(h => !h.transform.IsChildOf(transform) && !h.transform.IsChildOf(game.player.transform))) delta = Vector3.zero;
        if (bucket != null && delta.sqrMagnitude > 0 && Physics.BoxCastAll(bucket.position + Vector3.up * .35f,
            new Vector3(.45f, .3f, .45f), delta.normalized, transform.rotation, delta.magnitude + .02f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Any(h => !h.transform.IsChildOf(transform) && !h.transform.IsChildOf(game.player.transform))) delta = Vector3.zero;
        if (controller.isGrounded && fallSpeed < 0) fallSpeed = -2;
        fallSpeed += game.player.gravity * seconds;
        controller.Move(delta + Vector3.up * fallSpeed * seconds);
        FollowRider();
    }
    private void FollowRider()
    {
        if (Mounted(game) == this && seat != null) game.player.transform.position = seat.position;
    }
    private void Update()
    {
        if (Mounted(game) != this || !game.CanControl) return;
        var k = Keyboard.current;
        if (k == null) return;
        Drive(new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
            (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)), Time.deltaTime);
        if (kind != VehicleKind.Excavator) return;
        float axis = (k.rKey.isPressed ? 1 : 0) - (k.fKey.isPressed ? 1 : 0);
        if (boom != null) RotateJoint(boom, axis * 25 * Time.deltaTime, -25, 20);
        if (stick != null) RotateJoint(stick, ((k.tKey.isPressed ? 1 : 0) - (k.gKey.isPressed ? 1 : 0)) * 25 * Time.deltaTime, -25, 25);
        if (slew != null) slew.localRotation = Quaternion.Euler(0, Mathf.Clamp(Mathf.DeltaAngle(0, slew.localEulerAngles.y) +
            ((k.qKey.isPressed ? -1 : 0) + (k.zKey.isPressed ? 1 : 0)) * 30 * Time.deltaTime, -50, 50), 0);
        if (Mouse.current != null && Mouse.current.leftButton.isPressed) Dig();
    }
    private static void RotateJoint(Transform joint, float delta, float min, float max)
    { joint.localRotation = Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0, joint.localEulerAngles.x) + delta, min, max), 0, 0); }
    public bool Dig()
    {
        if (kind != VehicleKind.Excavator || Mounted(game) != this || !game.CanControl || bucket == null || Time.time < nextDig) return false;
        nextDig = Time.time + .45f;
        var hits = Physics.OverlapSphere(bucket.position, .75f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        bool hit = false;
        foreach (var cell in hits.Select(c => c.GetComponentInParent<ForestDigCell>()).Where(c => c != null).Distinct())
            hit |= cell.TryWork(5, 3);
        hit |= ForestVoxelMining.WorkBucket(game, hits, bucket.position);
        if (bucketPivot != null) bucketPivot.localRotation = Quaternion.Euler(hit ? 18 : 0, 0, 0);
        return hit;
    }
    private void LateUpdate() { FollowRider(); }
    public State Capture() => new State { id = vehicleId, position = transform.position, rotation = transform.rotation, owned = Owned, mounted = Mounted(game) == this };
    public void Restore(State s)
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        controller.enabled = false; transform.SetPositionAndRotation(s.position, s.rotation); controller.enabled = true;
        Owned = s.owned; fallSpeed = 0;
    }
    private void OnDisable() { ReleaseRider(false); }
}
