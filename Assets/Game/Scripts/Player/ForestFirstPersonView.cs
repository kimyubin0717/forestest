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

    [Header("대화 시점")]
    [Tooltip("대화 중 NPC 얼굴이 놓일 화면 높이(0 아래 ~ 1 위). 대화창은 아래 35% 안에 있다.")]
    [Range(.55f, .85f)] public float dialogueFaceViewportY = .70f;
    public float dialogueTurnSpeed = 6f;

    private void Update()
    {
        if (game != null && game.State == ForestGameSession.ScreenState.Dialogue && game.ActiveNpc != null) { FrameDialogue(game.ActiveNpc); return; }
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
        // The held tool and arms follow the camera as one fixed pose.
        Vector2 delta = mouse != null ? mouse.delta.ReadValue() * ForestAccessibility.Sensitivity(mouseSensitivity) : Vector2.zero;
        if (Gamepad.current != null)
            delta += Gamepad.current.rightStick.ReadValue() * gamepadLookSpeed * Time.deltaTime;
        ApplyLookDelta(delta);
    }

    public void ApplyLookDelta(Vector2 degrees)
    {
        if (player == null || cameraPivot == null) return;
        // 동력 드릴(슬롯 6·7)은 닿는 지면을 계속 파야 하므로 시점을 접촉면에서 멈추지 않는다.
        bool poweredDrill = game != null && ForestPlayerInventory.IsPoweredTool(game.SelectedSlot);
        if (degrees.sqrMagnitude > 0f && tool != null && tool.Equipped && tool.contactLimiter != null && !poweredDrill && (game == null || game.SelectedSlot != ForestPlayerInventory.WateringCan))
        {
            tool.contactLimiter.ResolveLook(this, degrees);
            return;
        }
        player.Rotate(Vector3.up, degrees.x, Space.World);
        pitch = Mathf.Clamp(pitch - degrees.y, -pitchLimit, pitchLimit);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    [Header("계단 시점 보정")]
    [Tooltip("울퉁불퉁한 굴착 바닥에서 몸이 한 번에 오르내릴 때 눈높이를 이 시간 동안 부드럽게 따라가게 한다.")]
    public float stepSmoothTime = .09f;
    private float smoothedFeetY, stepVelocity; private bool stepReady; private Vector3 pivotRest;
    private void LateUpdate()
    {
        if (player == null || cameraPivot == null) return;
        if (!stepReady) { pivotRest = cameraPivot.localPosition; smoothedFeetY = player.position.y; stepReady = true; return; }
        float feet = player.position.y, gap = feet - smoothedFeetY;
        // big jumps (teleport, respawn, ladder) snap; small steps glide
        if (Mathf.Abs(gap) > .8f || stepSmoothTime <= 0) { smoothedFeetY = feet; stepVelocity = 0; }
        else smoothedFeetY = Mathf.SmoothDamp(smoothedFeetY, feet, ref stepVelocity, stepSmoothTime, Mathf.Infinity, Time.deltaTime);
        float offset = Mathf.Clamp(smoothedFeetY - feet, -.5f, .5f);
        // offset is along world up; the pivot's parent is the yaw-only player body
        cameraPivot.localPosition = pivotRest + cameraPivot.parent.InverseTransformVector(Vector3.up * offset);
    }

    /// <summary>대화 상대의 얼굴이 대화창 위쪽 화면에 오도록 시점을 부드럽게 돌린다.</summary>
    private void FrameDialogue(ForestNpc npc)
    {
        if (player == null || cameraPivot == null) return;
        var cam = tool != null && tool.viewCamera != null ? tool.viewCamera : Camera.main;
        if (cam == null) return;
        Vector3 face = FacePoint(npc);
        Vector3 eye = cam.transform.position;
        Vector3 flat = face - eye; flat.y = 0;
        if (flat.sqrMagnitude < .01f) return;
        float t = 1 - Mathf.Exp(-dialogueTurnSpeed * Time.unscaledDeltaTime);
        Quaternion yawTarget = Quaternion.LookRotation(flat.normalized, Vector3.up);
        player.rotation = Quaternion.Slerp(player.rotation, Quaternion.Euler(0, yawTarget.eulerAngles.y, 0), t);
        // 얼굴이 화면 중앙보다 위(viewport y)에 오도록 그만큼 아래를 본다.
        float toFace = -Mathf.Atan2(face.y - eye.y, flat.magnitude) * Mathf.Rad2Deg;
        float above = Mathf.Atan(Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * (dialogueFaceViewportY - .5f) * 2) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(Mathf.LerpAngle(pitch, toFace + above, t), -pitchLimit, pitchLimit);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    /// <summary>NPC 렌더러 전체 높이의 위쪽 18% 지점(얼굴 높이)을 얼굴 위치로 본다.</summary>
    public static Vector3 FacePoint(ForestNpc npc)
    {
        var renderers = npc.GetComponentsInChildren<Renderer>();
        bool any = false; Bounds b = new Bounds(npc.transform.position, Vector3.zero);
        foreach (var r in renderers)
        {
            // 머리 위 이름표(TextMesh)와 !/? 표식은 몸 높이에서 뺀다.
            if (!r.enabled || r is ParticleSystemRenderer || r.GetComponent<TextMesh>() != null || r.GetComponentInParent<ForestNpcQuestMarker>() != null) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) return npc.transform.position + Vector3.up * 1.4f;
        return new Vector3(b.center.x, b.max.y - b.size.y * .18f, b.center.z);
    }

    public void CaptureCursor() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    public void ReleaseCursor() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    private void OnApplicationFocus(bool focused) { if (!focused) ReleaseCursor(); }
    private void OnDisable() { ReleaseCursor(); }
}
