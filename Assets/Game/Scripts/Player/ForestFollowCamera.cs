using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class ForestFollowCamera : MonoBehaviour
{
    [Header("드래그 연결 — 초기 3인칭 카메라용")]
    [Tooltip("따라갈 플레이어 Transform. 현재 1인칭 씬에서는 이 컴포넌트를 사용하지 않습니다.")]
    public Transform target;
    public float distance = 5f;
    public float targetHeight = 1.1f;
    public float yaw = 0f;
    public float pitch = 15f;
    public float mouseSensitivity = 0.15f;
    public LayerMask obstacleLayers = Physics.DefaultRaycastLayers;

    private void LateUpdate()
    {
        if (target == null) return;
        var mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, 8f, 65f);
        }
        Vector3 focus = target.position + Vector3.up * targetHeight;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 direction = -(rotation * Vector3.forward);
        float actualDistance = distance;
        if (Physics.SphereCast(focus, 0.18f, direction, out RaycastHit hit,
            distance, obstacleLayers, QueryTriggerInteraction.Ignore))
            actualDistance = Mathf.Max(0.6f, hit.distance - 0.1f);
        transform.SetPositionAndRotation(focus + direction * actualDistance, rotation);
    }
}
