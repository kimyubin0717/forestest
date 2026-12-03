using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(150)]
public sealed class ForestPoweredDrill : MonoBehaviour
{
    public ForestFirstPersonTool tool;
    private float nextWork;
    private void Update()
    {
        // The electric drill whirs while the trigger is held (the blast drill booms per dig in ForestVoxelMining).
        if (tool != null && tool.game != null && tool.game.CanControl && tool.Equipped && tool.game.SelectedSlot == 6 &&
            ForestVehicle.Mounted(tool.game) == null && Mouse.current != null && Mouse.current.leftButton.isPressed)
            ForestSounds.Loop(this, ForestSoundId.DrillLoop, null, .9f);
        if (tool == null || tool.game == null || !tool.game.CanControl || !tool.Equipped ||
            ForestVehicle.Mounted(tool.game) != null || !ForestPlayerInventory.IsPoweredTool(tool.game.SelectedSlot) || Mouse.current == null || !Mouse.current.leftButton.isPressed || Time.time < nextWork) return;
        nextWork = Time.time + (tool.game.SelectedSlot == 7 ? .45f : .18f);
        var camera = tool.viewCamera.transform;
        Transform tip = null;
        foreach (var anchor in tool.heldTool.GetComponentsInChildren<Transform>()) if (anchor.name.EndsWith("ContactTip")) tip = anchor;
        if (tip == null) return;
        // Downward work follows the physical bit, which sits below the reticle.
        // Holding the trigger keeps digging: the bit reaches up to 1.2 m past the tip as the face recedes.
        var direction = tip.position - camera.position;
        const float reach = 1.2f;
        if (!Physics.Raycast(camera.position, direction.normalized, out var hit, Mathf.Min(2.7f, direction.magnitude + reach), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
        var cell = hit.collider.GetComponentInParent<ForestDigCell>();
        if (cell == null && hit.collider.GetComponentInParent<ForestVoxelChunk>() == null && hit.collider.GetComponentInParent<ForestVoxelOre>() == null) return;
        if (ForestVoxelMining.TryHit(tool.game, hit.collider, hit.point)) return;
        int tier = ForestDigCell.HeldTier(tool.game);
        if (tier < cell.requiredTier) { tool.game.Notify("T" + cell.requiredTier + " 굴착 장비가 필요합니다"); return; }
        // The first solid surface bounds the drill; blasts cannot reach through intact layers.
        if (cell.TryWork(tier, tool.game.SelectedSlot == 7 ? 3 : 1))
            ForestWorkEffects.Play(ForestWorkEffects.Effect.Soil, hit.point, hit.normal, tool.game.SelectedSlot == 7 ? 1.4f : 1f);
    }
    private void LateUpdate()
    {
        if (tool == null || tool.game == null || !tool.Equipped || !ForestPlayerInventory.IsPoweredTool(tool.game.SelectedSlot)) return;
        var rig = tool.GetComponent<ForestWhitePlayerAnimation>();
        if (rig == null) return;
        foreach (var anchor in tool.heldTool.GetComponentsInChildren<Transform>())
        {
            if (anchor.name.EndsWith("Grip_Left")) rig.PoseHand(true, anchor.position, anchor.rotation);
            if (anchor.name.EndsWith("Grip_Right")) rig.PoseHand(false, anchor.position, anchor.rotation);
        }
    }
}
