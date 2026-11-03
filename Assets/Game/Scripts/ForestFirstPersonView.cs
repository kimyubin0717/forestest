using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[DefaultExecutionOrder(-100)]
public sealed class ForestFirstPersonView : MonoBehaviour
{
    [Header("드래그 연결 — 플레이어와 카메라")]
    [Tooltip("ForestPlayer의 최상위 Transform을 넣으세요.")]
    public Transform player;
    [Tooltip("플레이어 아래 Eye Pivot처럼 상하 시점 회전에 사용할 Transform을 넣으세요. Main Camera의 부모입니다.")]
    public Transform cameraPivot;
    [Tooltip("플레이어 몸 모델의 Renderer들. 1인칭 시야에서는 숨기고 그림자만 표시합니다.")]
    public Renderer[] worldBody;
    [Tooltip("같은 플레이어의 ForestFirstPersonTool을 넣으세요.")]
    public ForestFirstPersonTool tool;
    [Tooltip("Game Systems의 ForestGameSession을 넣으세요.")]
    public ForestGameSession game;
    [Header("시점 조정")]
    public float mouseSensitivity = 0.12f;
    public float gamepadLookSpeed = 120f;
    public float pitch = 6f;
    public float pitchLimit = 80f;
    public bool CursorCaptured => Cursor.lockState == CursorLockMode.Locked;

    private void Start()
    {
        foreach (var renderer in worldBody)
            if (renderer != null) renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        ApplyLookDelta(Vector2.zero);
        CaptureCursor();
    }

    private void Update()
    {
        if (game != null && !game.IsPlaying) return;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            ReleaseCursor();
            return;
        }
        if (!CursorCaptured)
        {
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) CaptureCursor();
            return;
        }
        // Looking and moving the held tool consume the same mouse delta independently.
        Vector2 delta = mouse != null ? mouse.delta.ReadValue() * mouseSensitivity : Vector2.zero;
        if (Gamepad.current != null)
            delta += Gamepad.current.rightStick.ReadValue() * gamepadLookSpeed * Time.deltaTime;
        ApplyLookDelta(delta);
    }

    public void ApplyLookDelta(Vector2 degrees)
    {
        if (player == null || cameraPivot == null) return;
        Quaternion before = player.rotation;
        float beforePitch = pitch;
        player.Rotate(Vector3.up, degrees.x, Space.World);
        pitch = Mathf.Clamp(pitch - degrees.y, -pitchLimit, pitchLimit);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        if (degrees.sqrMagnitude > 0f && tool != null && tool.Equipped && tool.contactLimiter != null)
        {
            // Predict the tool's swept collision using this frame's intended view.
            // Consume only the accepted fraction; blocked mouse input is discarded.
            tool.UpdatePresentation();
            float fraction = tool.contactLimiter.AcceptedFraction;
            if (fraction < 1f)
            {
                player.rotation = Quaternion.Slerp(before, player.rotation, fraction);
                pitch = Mathf.Lerp(beforePitch, pitch, fraction);
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }
    }

    public void CaptureCursor() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    public void ReleaseCursor() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    private void OnApplicationFocus(bool focused) { if (!focused) ReleaseCursor(); }
    private void OnDisable() { ReleaseCursor(); }
}
