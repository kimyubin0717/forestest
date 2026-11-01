using UnityEngine;

/// <summary>장갑과 도구의 자세, 보행 흔들림, 타격 반동을 표현합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestToolPresentation : MonoBehaviour
{
    [Header("드래그해서 연결 · 같은 플레이어")]
    [Tooltip("같은 GameObject의 ForestFirstPersonTool을 넣으세요. 손/모델/민감도는 그 컴포넌트에서 설정합니다.")]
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
        Vector2 delta = tool.IsPickaxe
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
        // Camera look already moves the world pose; do not add another visible swing or bob.
        tool.toolPivot.localPosition = tool.holdPosition;
        tool.toolPivot.localRotation = Quaternion.identity;

        if (tool.Equipped && tool.heldTool != null && tool.contactLimiter != null)
            tool.contactLimiter.Resolve(tool.toolPivot.position, tool.toolPivot.rotation);
        MountHeldTool();
    }

    public void MountHeldTool()
    {
        if (tool == null || tool.heldTool == null || tool.rightHand == null) return;
        // 장갑과 도구는 같은 손잡이를 공유합니다. 충돌 제한기도 이 함수를 호출합니다.
        tool.heldTool.transform.position = tool.rightHand.position;
        int slot = tool.game != null ? tool.game.SelectedSlot : 0;
        // Roll the axe around its handle so its blade faces right instead of down.
        Quaternion headRotation = slot == 0 || slot == 5 ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        tool.heldTool.transform.rotation = tool.rightHand.rotation * Quaternion.Euler(90f, 0f, 0f) * headRotation;
        if (twoHandGrip == null) twoHandGrip = GetComponent<ForestTwoHandGrip>();
        if (twoHandGrip != null) twoHandGrip.UpdateGrip();
    }
}
