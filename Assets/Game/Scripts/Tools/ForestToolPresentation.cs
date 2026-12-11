using System;
using UnityEngine;

/// <summary>손잡이·양손·도구가 동일한 수동 휘두르기와 충돌 보정을 따릅니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestToolPresentation : MonoBehaviour
{
    public ForestFirstPersonTool tool;
    public ForestTwoHandGrip twoHandGrip;
    private float pouringUntil;
    private GameObject gripModel;
    private Transform leftGrip, rightGrip;

    public bool TryGetGrip(out Transform left, out Transform right)
    {
        if (gripModel != tool.heldTool)
        {
            gripModel = tool.heldTool;
            leftGrip = rightGrip = null;
            if (gripModel != null)
                foreach (Transform anchor in gripModel.GetComponentsInChildren<Transform>(true))
                {
                    if (anchor.name.EndsWith("Grip_Left", StringComparison.Ordinal)) leftGrip = anchor;
                    if (anchor.name.EndsWith("Grip_Right", StringComparison.Ordinal)) rightGrip = anchor;
                }
        }
        left = leftGrip;
        right = rightGrip;
        return left != null && right != null;
    }
    public void PourWater() { pouringUntil = Time.time + .65f; }
    public Vector2 ToolAngles => Vector2.zero;
    public float RecoilAmount => 0f;

    private void Awake()
    {
        if (tool == null) tool = GetComponent<ForestFirstPersonTool>();
    }

    public void UpdatePose()
    {
        if (tool == null || tool.toolPivot == null || tool.rightHand == null) return;
        // Arms and tool keep one camera-relative pose, including at impact.
        tool.toolPivot.localPosition = tool.HoldPosition;
        tool.toolPivot.localRotation = Quaternion.identity;
        if (tool.Equipped && tool.heldTool != null && tool.contactLimiter != null)
            tool.contactLimiter.Resolve(tool.toolPivot.position, tool.toolPivot.rotation);
        MountHeldTool();
    }

    public void MountHeldTool()
    {
        if (tool == null || tool.heldTool == null || tool.rightHand == null) return;
        if (twoHandGrip == null) twoHandGrip = GetComponent<ForestTwoHandGrip>();
        Quaternion grip = twoHandGrip != null ? twoHandGrip.GripRotation : tool.rightHand.rotation * Quaternion.Euler(-12f, 0f, 0f);
        int slot = tool.game != null ? tool.game.SelectedSlot : 0;
        // Model +Y is the shaft; pickaxe crossbar and axe edge span the screen horizontally.
        Quaternion blade = slot == 0 || slot == 1 || slot == 5 ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        if (slot == ForestPlayerInventory.Chainsaw)
        {
            float jitter = tool.game.production != null && tool.game.production.SawPowered ? .004f*Mathf.Sin(Time.time*110f) : 0;
            tool.heldTool.transform.SetPositionAndRotation(tool.toolPivot.TransformPoint(new Vector3(.21f, -.32f + jitter, .76f)-tool.holdPosition),tool.toolPivot.rotation);
            return;
        }
        if (ForestPlayerInventory.IsPoweredTool(slot))
        {
            // A small inward turn keeps the bit facing forward and reveals the pistol grip.
            bool blastDrill = slot == 7;
            Vector3 hold = blastDrill ? new Vector3(.25f, -.16f, .88f) : new Vector3(.25f, -.145f, .65f);
            Quaternion turn = blastDrill ? Quaternion.Euler(0f, -14f, 20f) : Quaternion.Euler(0f, -10f, 12f);
            tool.heldTool.transform.SetPositionAndRotation(tool.toolPivot.TransformPoint(hold - tool.holdPosition),
                tool.toolPivot.rotation * turn);
            return;
        }
        if (slot == ForestPlayerInventory.WateringCan)
        {
            float tilt = Mathf.Sin(Mathf.Clamp01((pouringUntil - Time.time) / .65f) * Mathf.PI) * 18f;
            tool.heldTool.transform.SetPositionAndRotation(
                tool.toolPivot.TransformPoint(new Vector3(.24f, -.34f, .62f) - tool.holdPosition),
                tool.toolPivot.rotation * Quaternion.Euler(tilt, 0f, 0f));
            return;
        }
        tool.heldTool.transform.SetPositionAndRotation(tool.rightHand.position, grip * Quaternion.Euler(90f, 0f, 0f) * blade);
        if (twoHandGrip != null) twoHandGrip.UpdateGrip();
    }
}
