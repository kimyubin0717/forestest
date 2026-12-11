using UnityEngine;

/// <summary>도구 입력, 타격, 손 표현 컴포넌트의 연결점입니다. 기존 Inspector 조정값을 보존합니다.</summary>
[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(ForestToolInteraction), typeof(ForestToolStroke), typeof(ForestToolPresentation))]
public sealed class ForestFirstPersonTool : MonoBehaviour
{
    [Header("드래그해서 연결 · 플레이어와 게임")]
    [Tooltip("플레이어 자식 Main Camera의 Camera 컴포넌트를 넣으세요.")]
    public Camera viewCamera;
    [Tooltip("같은 플레이어의 ForestFirstPersonView를 넣으세요.")]
    public ForestFirstPersonView view;
    [Tooltip("같은 플레이어의 ForestPlayerController를 넣으세요.")]
    public ForestPlayerController player;
    [Header("드래그해서 연결 · 손과 도구 오브젝트")]
    [Tooltip("플레이어 카메라 아래 Tool Pivot을 넣으세요.")]
    public Transform toolPivot;
    [Tooltip("이전 프리팹 설정 보존용입니다. 현재 수동 도구 동작에는 불필요합니다.")]
    public Transform armModel;
    [Tooltip("장갑과 도구가 함께 따라갈 손잡이 Transform을 넣으세요.")]
    public Transform rightHand;
    [Tooltip("이전 프리팹 설정 보존용입니다. 현재 수동 도구 동작에는 불필요합니다.")]
    public Animator armAnimator;
    [Tooltip("시작 시 도끼 모델입니다. 게임 중에는 인벤토리가 선택한 모델로 바뀝니다.")]
    public GameObject heldTool;
    [Tooltip("Game Systems의 ForestGameSession을 넣으세요.")]
    public ForestGameSession game;
    [Header("드래그해서 연결 · 도구 담당 컴포넌트")]
    [Tooltip("같은 플레이어의 ForestToolInteraction. E키와 바닥 도구 획득을 담당합니다.")]
    public ForestToolInteraction interaction;
    [Tooltip("같은 플레이어의 ForestToolStroke. 휘두르기와 실제 접촉 타격을 담당합니다.")]
    public ForestToolStroke stroke;
    [Tooltip("같은 플레이어의 ForestToolPresentation. 장갑, 도구 자세, 반동을 담당합니다.")]
    public ForestToolPresentation presentation;
    [Header("도구 움직임과 타격 조정 · 기존 씬 값 보존")]
    public float workDistance = 2.7f;
    public float minimumStrokePixels = 28f;
    public Vector3 pickaxeGripEuler = Vector3.zero;
    public float pickaxeSensitivity = 0.9f;
    public float recoilStrength = 16f;
    public float recoilDistance = 0.09f;
    public float recoilDuration = 0.2f;
    public float pickaxeReach = 3.0f;
    public Vector3 axeContactPoint = new Vector3(0f, .62f, .16f);
    public Vector3 pickaxeContactPoint = new Vector3(0f, .55f, .24f);
    [Tooltip("기존 타격 효과 오브젝트의 ForestImpactFeedback을 넣으세요.")]
    public ForestImpactFeedback feedback;
    [Tooltip("같은 플레이어의 ForestToolContactLimiter를 넣으세요.")]
    public ForestToolContactLimiter contactLimiter;
    public Vector3 ActiveContactPoint => IsPickaxe ? pickaxeContactPoint : axeContactPoint;
    public float RecoilAmount => presentation != null ? presentation.RecoilAmount : 0f;
    internal bool IsPickaxe => game != null && game.SelectedSlot == 1;
    internal bool IsOverheadTool => game != null && game.SelectedSlot >= 1 && game.SelectedSlot <= 4;
    public float pickupDistance = 2.6f;
    public float toolSensitivity = 0.65f;
    public Vector2 rotationLimits = new Vector2(75f, 75f);
    public Vector3 holdPosition = new Vector3(0f, -.29f, .68f);
    public Vector3 groundToolHoldPosition = new Vector3(0.02f, -0.67f, 1.3f);
    public Vector2 handTravel = new Vector2(0.28f, 0.22f);
    // Keep short-handled tools below and beside the centre of the view at every pitch.
    public Vector3 HoldPosition
    {
        get
        {
            int slot = game != null ? game.SelectedSlot : 0;
            return slot < ForestPlayerInventory.WateringCan && !ForestPlayerInventory.IsPoweredTool(slot)
                ? holdPosition + new Vector3(.10f, -.025f, .055f)
                : holdPosition;
        }
    }
    public bool OwnsAxe => interaction != null && interaction.OwnsAxe;
    public bool Equipped { get; private set; }
    public Vector2 ToolAngles => presentation != null ? presentation.ToolAngles : Vector2.zero;
    public ForestToolPickup FocusedPickup => interaction != null ? interaction.FocusedPickup : null;
    public bool IsManipulating => Equipped && view != null && view.CursorCaptured;

    private void Awake()
    {
        ConnectLocalComponents();
    }

    private void Start()
    {
        SetEquipped(false);
    }

    private void Update()
    {
        if (interaction != null) interaction.Tick();
    }

    // 같은 플레이어의 참조만 보완합니다. 다른 오브젝트는 Inspector에서 연결합니다.
    private void ConnectLocalComponents()
    {
        if (interaction == null) interaction = GetComponent<ForestToolInteraction>();
        if (stroke == null) stroke = GetComponent<ForestToolStroke>();
        if (presentation == null) presentation = GetComponent<ForestToolPresentation>();
        if (interaction != null && interaction.tool == null) interaction.tool = this;
        if (stroke != null && stroke.tool == null) stroke.tool = this;
        if (presentation != null && presentation.tool == null) presentation.tool = this;
    }

    public void AcquireAxe()
    {
        ConnectLocalComponents();
        if (interaction != null) interaction.AcquireAxe();
    }

    public void SetEquipped(bool equipped)
    {
        ConnectLocalComponents();
        Equipped = equipped && (game != null ? game.HasTool(game.SelectedSlot) : OwnsAxe);
        if (contactLimiter != null) contactLimiter.ResetContact();
        ResetGesture();
        if (toolPivot != null) toolPivot.gameObject.SetActive(Equipped);
        if (heldTool != null) heldTool.SetActive(Equipped);
        if (Equipped) UpdatePresentation();
    }

    public void ApplyGesture(Vector2 mouseDelta)
    {
        if (!Equipped) return;
        ConnectLocalComponents();
        UpdatePresentation();
        if (stroke != null) stroke.ProcessGesture(mouseDelta);
    }

    public void ResetGesture()
    {
        ConnectLocalComponents();
        if (stroke != null) stroke.ResetGesture();
    }

    public void ResetInventory()
    {
        ConnectLocalComponents();
        if (interaction != null) interaction.ResetInventory();
        SetEquipped(false);
    }

    private void LateUpdate()
    {
        if (Equipped) UpdatePresentation();
    }

    public void UpdatePresentation()
    {
        if (presentation != null) presentation.UpdatePose();
    }
    public void MountHeldTool()
    {
        if (presentation != null) presentation.MountHeldTool();
    }
}
