using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[DisallowMultipleComponent]
public sealed class ForestPlayerController : MonoBehaviour
{
    [Header("드래그 연결 — 입력 에셋과 같은 플레이어")]
    [Tooltip("Project/Assets의 InputSystem_Actions.inputactions 에셋을 넣으세요.")]
    public InputActionAsset inputActions;
    [Tooltip("플레이어 자식 Main Camera의 Transform을 넣으세요.")]
    public Transform movementCamera;
    [Tooltip("플레이어 몸 모델의 Transform. 1인칭에서는 시야 회전과 별도로 그림자를 만듭니다.")]
    public Transform visual;
    [Header("이동 조정")]
    public float moveSpeed = 3.5f;
    public float sprintSpeed = 5.5f;
    public float jumpHeight = 1.0f;
    public float gravity = -20f;
    public bool firstPerson;
    [Tooltip("Hierarchy/Game Systems의 ForestGameSession을 넣으세요.")]
    public ForestGameSession game;
    public float HorizontalSpeed => controller == null ? 0f : new Vector2(controller.velocity.x, controller.velocity.z).magnitude;
    public bool IsGrounded => controller != null && (controller.isGrounded ||
        Physics.CheckSphere(transform.position + Vector3.up * 0.12f, 0.2f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));

    public ForestVehicle vehicle;
    private CharacterController controller;
    private InputActionAsset runtimeActions;
    private InputAction move;
    private InputAction jump;
    private InputAction sprint;
    private float verticalSpeed;
    private float normalStepOffset, normalSlopeLimit;
    private Vector3 spawnPosition;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        normalStepOffset=controller.stepOffset;normalSlopeLimit=controller.slopeLimit;
        if (movementCamera == null && Camera.main != null) movementCamera = Camera.main.transform;
        spawnPosition = transform.position;
        if (inputActions == null) return;
        runtimeActions = Instantiate(inputActions);
        move = runtimeActions.FindAction("Player/Move", true);
        jump = runtimeActions.FindAction("Player/Jump", true);
        sprint = runtimeActions.FindAction("Player/Sprint", true);
    }

    private void OnEnable()
    {
        move?.Enable();
        jump?.Enable();
        sprint?.Enable();
    }

    private void OnDisable()
    {
        move?.Disable();
        jump?.Disable();
        sprint?.Disable();
    }

    private void OnDestroy()
    {
        if (runtimeActions != null) Destroy(runtimeActions);
    }

    private void Update()
    {
        if (vehicle != null || (game != null && !game.CanControl)) return;
        bool grounded = IsGrounded;
        if (grounded && verticalSpeed < 0f) verticalSpeed = -2f;
        Vector2 input = move != null ? move.ReadValue<Vector2>() : Vector2.zero;
        Vector3 forward = movementCamera != null ? movementCamera.forward : Vector3.forward;
        Vector3 right = movementCamera != null ? movementCamera.right : Vector3.right;
        forward.y = right.y = 0f;
        Vector3 direction = Vector3.ClampMagnitude(forward.normalized * input.y + right.normalized * input.x, 1f);
        if (!firstPerson && visual != null && direction.sqrMagnitude > 0.01f)
            visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(direction), 12f * Time.deltaTime);
        if (grounded && jump != null && jump.WasPressedThisFrame())
        { verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity); ForestSounds.Play(ForestSoundId.Jump, null, .8f); }
        verticalSpeed += gravity * Time.deltaTime;
        float speed = sprint != null && sprint.IsPressed() ? sprintSpeed : moveSpeed;
        UpdateGroundTraversal();
        controller.Move((direction * speed + Vector3.up * verticalSpeed) * Time.deltaTime);
        StepSounds(grounded, direction.magnitude * speed, speed > moveSpeed);
        if (transform.position.y < spawnPosition.y - 15f && !System.Array.Exists(ForestVoxelWorld.For(game), w => w.Contains(transform.position)) && (game == null || game.expedition == null || !game.expedition.mine.Contains(transform.position)))
        {
            controller.enabled = false;
            transform.position = spawnPosition;
            controller.enabled = true;
            verticalSpeed = 0f;
        }
    }
    private void UpdateGroundTraversal()
    {
        float step=normalStepOffset,slope=normalSlopeLimit;
        // Small excavated pockets need more clearance than the village's flat paths.
        if(verticalSpeed<=0&&Physics.Raycast(transform.position+Vector3.up*.35f,Vector3.down,out var ground,.8f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&ground.collider.GetComponent<ForestVoxelChunk>()!=null)
        {step=Mathf.Min(controller.height,Mathf.Max(step,.45f));slope=Mathf.Max(slope,55f);}
        if(!Mathf.Approximately(controller.stepOffset,step))controller.stepOffset=step;
        if(!Mathf.Approximately(controller.slopeLimit,slope))controller.slopeLimit=slope;
    }

    // Footsteps follow the floor under the feet; a landing after a real fall gets its own thud.
    private float stepDistance, airTime; private bool wasGrounded = true;
    private void StepSounds(bool grounded, float speed, bool running)
    {
        if (!grounded) { airTime += Time.deltaTime; wasGrounded = false; return; }
        if (!wasGrounded && airTime > .3f) { ForestSounds.Play(ForestSoundId.Land, null, .9f); stepDistance = 0; }
        airTime = 0; wasGrounded = true;
        if (speed < .5f) { stepDistance = 0; return; }
        stepDistance += speed * Time.deltaTime;
        if (stepDistance < (running ? 2.1f : 1.6f)) return;
        stepDistance = 0; ForestSounds.Play(Floor(), null, running ? .425f : .35f, .08f);   // halved (user 2026-11-26: too loud)
    }
    private ForestSoundId Floor()
    {
        if (!Physics.Raycast(transform.position + Vector3.up * .3f, Vector3.down, out var hit, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return ForestSoundId.FootstepGrass;
        var chunk = hit.collider.GetComponent<ForestVoxelChunk>();
        if (chunk != null)
        {
            var f = chunk.world != null ? chunk.world.Field : null;   // the mine's stone path sounds like stone
            return f != null && f.PathSurface != null && f.PathSurface(chunk.world.transform.InverseTransformPoint(hit.point) + Vector3.up * .1f) ? ForestSoundId.FootstepStone : ForestSoundId.FootstepDirt;
        }
        for (var t = hit.collider.transform; t != null; t = t.parent)
        {
            string n = t.name;
            if (n.Contains("Floor") && (n.Contains("House") || n.Contains("Home")) || n.Contains("Wood") || n.Contains("Plank") || n == "Player Home") return ForestSoundId.FootstepWood;
            if (n.Contains("Stone") || n.Contains("Rock") || n.Contains("Mine") || n.StartsWith("RM_") || n.Contains("Cobble") || n.Contains("Pave")) return ForestSoundId.FootstepStone;
        }
        return ForestSoundId.FootstepGrass;
    }
    public void ResetPosition(Vector3 position, Quaternion rotation)
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        controller.enabled = false; transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true; verticalSpeed = 0f;
    }
}
