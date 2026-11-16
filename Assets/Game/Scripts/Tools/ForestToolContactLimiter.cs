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

    public void Resolve(Vector3 desiredPosition,Quaternion desiredRotation)
    {
        if(tool.heldTool==null)return;
        if(model!=tool.heldTool){Bind();ready=false;}
        AcceptedFraction=1f;
        // View prediction, gesture handling and LateUpdate all resolve in one frame.
        // Keep the first contact available to the stroke even after the camera is clamped.
        if (contactFrame != Time.frameCount) { Blocked=false;ContactCollider=null;contactFrame=Time.frameCount; }
        if(!ready||Vector3.Distance(acceptedPosition,desiredPosition)>3f)
        {
            acceptedPosition=desiredPosition;acceptedRotation=desiredRotation;ready=true;
            Pose(acceptedPosition,acceptedRotation);
            for(int i=0;i<8;i++)
            {
                Vector3 push;float depth;Collider obstacle;
                if(!Penetration(out push,out depth,out obstacle))break;
                Record(obstacle,push);acceptedPosition+=push*(depth+separation);Pose(acceptedPosition,acceptedRotation);
            }
            return;
        }
        Vector3 start=acceptedPosition;Quaternion rotation=acceptedRotation;
        int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Vector3.Distance(start,desiredPosition)/movementStep,
            Quaternion.Angle(rotation,desiredRotation)/angleStep)),1,96);
        float safeFraction=0;
        for(int i=1;i<=steps;i++)
        {
            float fraction=(float)i/steps;
            Pose(Vector3.Lerp(start,desiredPosition,fraction),Quaternion.Slerp(rotation,desiredRotation,fraction));
            Vector3 push;float depth;Collider obstacle;
            if(Penetration(out push,out depth,out obstacle))
            {
                Record(obstacle,push);
                // Refine the first blocked pose, then retain the last non-penetrating pose.
                float low=safeFraction,high=fraction;
                for(int n=0;n<6;n++)
                {
                    float middle=(low+high)*.5f;
                    Pose(Vector3.Lerp(start,desiredPosition,middle),Quaternion.Slerp(rotation,desiredRotation,middle));
                    if(Penetration(out push,out depth,out obstacle))high=middle;else low=middle;
                }
                safeFraction=low;break;
            }
            safeFraction=fraction;
        }
        AcceptedFraction=safeFraction;
        acceptedPosition=Vector3.Lerp(start,desiredPosition,safeFraction);
        acceptedRotation=Quaternion.Slerp(rotation,desiredRotation,safeFraction);
        Pose(acceptedPosition,acceptedRotation);
        // Mesh bark can have several contact faces. Resolve every face after the
        // swept rotation, rather than separating only along the first normal.
        for(int i=0;i<16;i++)
        {
            Vector3 push;float depth;Collider obstacle;
            if(!Penetration(out push,out depth,out obstacle))break;
            Record(obstacle,push);acceptedPosition+=push*(depth+separation);
            Pose(acceptedPosition,acceptedRotation);
        }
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
