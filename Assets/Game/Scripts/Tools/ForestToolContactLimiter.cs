using UnityEngine;

public sealed class ForestToolContactLimiter : MonoBehaviour
{
    [Header("드래그 연결 — 같은 플레이어의 도구 제어")]
    [Tooltip("ForestPlayer의 ForestFirstPersonTool을 넣으세요.")]
    public ForestFirstPersonTool tool;
    [Header("충돌 검사 간격")]
    public float movementStep = .025f;
    public float angleStep = 4f;
    public float separation = .006f;
    // 도구 끝을 지나 이만큼 더 먼 지면까지 작업 지점으로 인정 (m). 45° 아래를 보면 발밑(눈높이 1.6m)까지 닿는다.
    public const float AimReach = 1.5f;
    public Collider ContactCollider { get; private set; }
    public Vector3 ContactPoint { get; private set; }
    public Vector3 ContactNormal { get; private set; }
    public bool Blocked { get; private set; }
    public float AcceptedFraction { get; private set; } = 1f;
    private int contactFrame = -1;
    private readonly Collider[] nearby = new Collider[96];
    private MeshCollider[] shapes;
    private GameObject model;
    private Vector3 acceptedPosition;
    private Quaternion acceptedRotation;
    private bool ready;

    public void ResetContact() { ready=false;Blocked=false;ContactCollider=null;model=null;AcceptedFraction=1f;contactFrame=-1; }
    private void Bind()
    {
        model=tool.heldTool;
        foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
        {
            var shape=filter.GetComponent<MeshCollider>();
            if(shape==null)shape=filter.gameObject.AddComponent<MeshCollider>();
            shape.sharedMesh=filter.sharedMesh;shape.convex=true;shape.isTrigger=true;shape.enabled=true;
            filter.gameObject.layer=2;
        }
        shapes=model.GetComponentsInChildren<MeshCollider>();
    }
    private void Pose(Vector3 position,Quaternion rotation)
    {
        tool.toolPivot.SetPositionAndRotation(position,rotation);
        tool.MountHeldTool();
    }
    private bool Penetration(out Vector3 normal,out float depth,out Collider obstacle)
    {
        normal=Vector3.zero;depth=0;obstacle=null;
        int count=Physics.OverlapSphereNonAlloc(tool.heldTool.transform.position,1.25f,nearby,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
        {
            var other=nearby[i];if(other==null||other.transform.IsChildOf(transform))continue;
            foreach(var shape in shapes)
            {
                if (shape == null || !shape.enabled || !shape.gameObject.activeInHierarchy) continue;
                Vector3 push;float distance;
                if(Physics.ComputePenetration(shape,shape.transform.position,shape.transform.rotation,
                    other,other.transform.position,other.transform.rotation,out push,out distance)&&distance>depth)
                {depth=distance;normal=push;obstacle=other;}
            }
        }
        return obstacle!=null;
    }
    public void ResolveLook(ForestFirstPersonView view, Vector2 degrees)
    {
        if (tool.heldTool == null) return;
        if (model != tool.heldTool) { Bind(); ready = false; }
        if (contactFrame != Time.frameCount) { Blocked = false; ContactCollider = null; contactFrame = Time.frameCount; }
        Quaternion yaw = view.player.rotation;
        float pitch = view.pitch;
        float targetPitch = Mathf.Clamp(pitch - degrees.y, -view.pitchLimit, view.pitchLimit);
        int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Mathf.Abs(degrees.x), Mathf.Abs(targetPitch - pitch)) / angleStep), 1, 96);
        float accepted = 0f;
        PoseLook(view, yaw, pitch, targetPitch, degrees.x, 0f);
        if (Penetration(out _, out _, out _))
        {
            // Up close the grip is already retracted. Allow looking away from the obstacle.
            PoseLook(view, yaw, pitch, targetPitch, degrees.x, 1f);
            Resolve(tool.toolPivot.position, tool.toolPivot.rotation);
            return;
        }
        // Sweep the camera itself so the arms and tool never leave their screen pose.
        for (int i = 1; i <= steps; i++)
        {
            float fraction = (float)i / steps;
            PoseLook(view, yaw, pitch, targetPitch, degrees.x, fraction);
            Vector3 push; float depth; Collider obstacle;
            if (Penetration(out push, out depth, out obstacle))
            {
                Record(obstacle, push);
                float low = accepted, high = fraction;
                for (int n = 0; n < 12; n++)
                {
                    float middle = (low + high) * .5f;
                    PoseLook(view, yaw, pitch, targetPitch, degrees.x, middle);
                    if (Penetration(out push, out depth, out obstacle)) high = middle;
                    else low = middle;
                }
                accepted = low;
                break;
            }
            accepted = fraction;
        }
        PoseLook(view, yaw, pitch, targetPitch, degrees.x, accepted);
        if (!Blocked) AimContact();   // the stroke reads contact right after the look, before LateUpdate's Resolve
        acceptedPosition = tool.toolPivot.position;
        acceptedRotation = tool.toolPivot.rotation;
        AcceptedFraction = accepted;
        ready = true;
    }

    private void PoseLook(ForestFirstPersonView view, Quaternion yaw, float pitch, float targetPitch, float yawDelta, float fraction)
    {
        view.player.rotation = Quaternion.AngleAxis(yawDelta * fraction, Vector3.up) * yaw;
        view.pitch = Mathf.Lerp(pitch, targetPitch, fraction);
        view.cameraPivot.localRotation = Quaternion.Euler(view.pitch, 0f, 0f);
        tool.toolPivot.localPosition = tool.HoldPosition;
        tool.toolPivot.localRotation = Quaternion.identity;
        tool.MountHeldTool();
    }

    public void Resolve(Vector3 desiredPosition, Quaternion desiredRotation)
    {
        if (tool.heldTool == null) return;
        if (model != tool.heldTool) { Bind(); ready = false; }
        AcceptedFraction = 1f;
        // Keep the first contact in this frame available to the gesture that triggered it.
        if (contactFrame != Time.frameCount) { Blocked = false; ContactCollider = null; contactFrame = Time.frameCount; }
        Pose(desiredPosition, desiredRotation);

        if (Penetration(out Vector3 push, out float depth, out Collider obstacle))
        {
            if (!Blocked) Record(obstacle, push);
            var camera = tool.viewCamera.transform;
            if (!Retract(desiredPosition, desiredRotation, -camera.forward) &&
                !Retract(desiredPosition, desiredRotation, push))
            {
                // A pose can start inside geometry when a door closes or a tool is first equipped.
                Vector3 clear = desiredPosition + push * (depth + separation);
                Pose(clear, desiredRotation);
                for (int i = 0; i < 4 && Penetration(out push, out depth, out _); i++)
                {
                    clear += push * (depth + separation);
                    Pose(clear, desiredRotation);
                }
            }
        }
        else if (ready)
        {
            // Walking across a thin obstacle can leave clear end poses on either side.
            Vector3 travel = desiredPosition - acceptedPosition;
            if (travel.sqrMagnitude > movementStep * movementStep && travel.sqrMagnitude < .16f &&
                Quaternion.Angle(acceptedRotation, desiredRotation) < angleStep * 2f)
            {
                int steps = Mathf.CeilToInt(travel.magnitude / movementStep);
                Vector3 lastClear = acceptedPosition;
                for (int i = 1; i <= steps; i++)
                {
                    Vector3 next = acceptedPosition + travel * (i / (float)steps);
                    Pose(next, desiredRotation);
                    if (Penetration(out push, out depth, out obstacle))
                    {
                        if (!Blocked) Record(obstacle, push);
                        Pose(lastClear, desiredRotation);
                        AcceptedFraction = (i - 1f) / steps;
                        break;
                    }
                    lastClear = next;
                }
            }
        }

        acceptedPosition = tool.toolPivot.position;
        acceptedRotation = desiredRotation;
        ready = true;
        if (!Blocked) AimContact();
    }

    // Pull the grip toward the player first. Fall back to the contact normal for side walls.
    private bool Retract(Vector3 start, Quaternion rotation, Vector3 direction)
    {
        const float sample = .08f;
        const float maximum = 1.28f;
        float blocked = 0f;
        for (float clear = sample; clear <= maximum + .001f; clear += sample)
        {
            Pose(start + direction * clear, rotation);
            if (Penetration(out _, out _, out _)) { blocked = clear; continue; }
            float nearest = clear;
            for (int i = 0; i < 7; i++)
            {
                float middle = (blocked + nearest) * .5f;
                Pose(start + direction * middle, rotation);
                if (Penetration(out _, out _, out _)) blocked = middle;
                else nearest = middle;
            }
            Pose(start + direction * Mathf.Min(clear, nearest + separation), rotation);
            AcceptedFraction = Mathf.Clamp01(1f - nearest / maximum);
            return true;
        }
        return false;
    }
    // Like ForestPoweredDrill: the work point lies on the ray from the eye through the tool tip, a little past the tip.
    private void AimContact()
    {
        var eye=tool.viewCamera.transform.position;
        var direction=tool.heldTool.transform.TransformPoint(tool.ActiveContactPoint)-eye;
        if(!Physics.Raycast(eye,direction.normalized,out var hit,Mathf.Min(2.7f,direction.magnitude+AimReach),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||
            hit.collider.transform.IsChildOf(transform))return;
        Blocked=true;ContactCollider=hit.collider;ContactNormal=hit.normal;ContactPoint=hit.point;
    }
    private void Record(Collider obstacle,Vector3 normal)
    {
        Blocked=true;ContactCollider=obstacle;ContactNormal=normal;
        var tip=tool.heldTool.transform.TransformPoint(tool.ActiveContactPoint);
        RaycastHit hit;
        var mesh=obstacle as MeshCollider;
        ContactPoint=mesh!=null&&!mesh.convex
            ? (obstacle.Raycast(new Ray(tip+normal*2f,-normal),out hit,4f)?hit.point:tip)
            : obstacle.ClosestPoint(tip);
    }
}
