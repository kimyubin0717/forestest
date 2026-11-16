using UnityEngine;

/// <summary>손잡이·양손·도구가 동일한 수동 휘두르기와 충돌 보정을 따릅니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestToolPresentation : MonoBehaviour
{
    public ForestFirstPersonTool tool;
    public ForestTwoHandGrip twoHandGrip;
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
        if (slot >= 6)
        {
            // Keep the free hold pose while following collision corrections from the pivot.
            tool.heldTool.transform.SetPositionAndRotation(
                tool.toolPivot.TransformPoint(new Vector3(.23f, -.3f, .52f) - tool.holdPosition), tool.toolPivot.rotation);
            return;
        }
        tool.heldTool.transform.SetPositionAndRotation(tool.rightHand.position, grip * Quaternion.Euler(90f, 0f, 0f) * blade);
        if (twoHandGrip != null) twoHandGrip.UpdateGrip();
    }
}
