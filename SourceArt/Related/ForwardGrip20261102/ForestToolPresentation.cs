using UnityEngine;

/// <summary>손잡이·양손·도구가 동일한 수동 휘두르기와 충돌 보정을 따릅니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestToolPresentation : MonoBehaviour
{
    public ForestFirstPersonTool tool;
    public ForestTwoHandGrip twoHandGrip;
    public Vector2 ToolAngles { get; private set; }
    public float RecoilAmount { get; private set; }
    private float recoilStarted = -100f;
    private Vector2 recoilDirection;

    private void Awake()
    {
        if (tool == null) tool = GetComponent<ForestFirstPersonTool>();
    }

    public void ResetPose()
    {
        ToolAngles = Vector2.zero;
        RecoilAmount = 0f;
        recoilStarted = -100f;
    }

    public void ApplyGesture(Vector2 mouseDelta)
    {
        if (tool == null) return;
        Vector2 delta = tool.IsOverheadTool
            ? new Vector2(0f, mouseDelta.y * tool.pickaxeSensitivity)
            : mouseDelta * tool.toolSensitivity;
        Vector2 next = ToolAngles + delta;
        ToolAngles = new Vector2(
            Mathf.Clamp(next.x, -tool.rotationLimits.x, tool.rotationLimits.x),
            Mathf.Clamp(next.y, -tool.rotationLimits.y, tool.rotationLimits.y));
    }

    public void RegisterImpact(Vector2 direction, float force)
    {
        recoilStarted = Time.unscaledTime;
        recoilDirection = direction * force;
        RecoilAmount = force;
    }

    public void UpdatePose()
    {
        if (tool == null || tool.toolPivot == null || tool.rightHand == null) return;
        float elapsed = Mathf.Clamp01((Time.unscaledTime - recoilStarted) / Mathf.Max(.01f, tool.recoilDuration));
        RecoilAmount = (1f - elapsed) * (1f - elapsed) * recoilDirection.magnitude;
        tool.toolPivot.localPosition = tool.holdPosition + Vector3.back * (RecoilAmount * tool.recoilDistance * .4f);
        tool.toolPivot.localRotation = Quaternion.Euler(
            -ToolAngles.y * .65f + recoilDirection.y * RecoilAmount * tool.recoilStrength,
            ToolAngles.x * .65f - recoilDirection.x * RecoilAmount * tool.recoilStrength, 0f);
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
        tool.heldTool.transform.SetPositionAndRotation(tool.rightHand.position, grip * Quaternion.Euler(90f, 0f, 0f) * blade);
        if (twoHandGrip != null) twoHandGrip.UpdateGrip();
    }
}
