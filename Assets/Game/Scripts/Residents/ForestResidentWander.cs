using System;
using UnityEngine;

[RequireComponent(typeof(ForestNpc), typeof(CharacterController))]
[DisallowMultipleComponent]
public sealed class ForestResidentWander : MonoBehaviour
{
    public ForestGameSession game;
    public Vector3 home;
    [Min(.5f)] public float roamRadius = 2f;
    [Min(.1f)] public float speed = .55f;
    public int seed;
    public Transform visual, leftLeg, rightLeg, leftArm, rightArm;
    public float DistanceWalked { get; private set; }
    public bool IsWalking { get; private set; }
    private ForestNpc npc;
    private CharacterController controller;
    private System.Random random;
    private Vector3 goal, visualOrigin;
    private Quaternion leftLegRest, rightLegRest, leftArmRest, rightArmRest;
    private float wait, blocked, phase, downward;
    private bool hasGoal;

    private void Awake()
    {
        npc=GetComponent<ForestNpc>();controller=GetComponent<CharacterController>();
        random=new System.Random(seed);wait=(float)random.NextDouble()*.6f;
        visualOrigin=visual.localPosition;
        leftLegRest=leftLeg.localRotation;rightLegRest=rightLeg.localRotation;
        leftArmRest=leftArm.localRotation;rightArmRest=rightArm.localRotation;
    }
    private void Update()
    {
        float dt=Time.deltaTime;
        if(game==null||!game.IsPlaying)
        {
            IsWalking=false;
            if(game!=null&&game.ActiveNpc==npc)Face(game.player.transform.position,dt);
            Animate(0,dt);return;
        }
        downward=controller.isGrounded?-1.5f:Mathf.Max(-12,downward+Physics.gravity.y*dt);
        if(game.player!=null&&(game.player.transform.position-transform.position).sqrMagnitude<3.2f*3.2f)
        {
            controller.Move(Vector3.up*downward*dt);IsWalking=false;Face(game.player.transform.position,dt);Animate(0,dt);return;
        }
        if(wait>0)
        {
            wait-=dt;controller.Move(Vector3.up*downward*dt);IsWalking=false;Animate(0,dt);return;
        }
        if(!hasGoal&&!ChooseGoal())
        {wait=.5f;controller.Move(Vector3.up*downward*dt);IsWalking=false;Animate(0,dt);return;}
        var delta=goal-transform.position;delta.y=0;
        if(delta.magnitude<.12f)
        {hasGoal=false;wait=1f+(float)random.NextDouble()*2f;IsWalking=false;Animate(0,dt);return;}
        var before=transform.position;
        controller.Move(Vector3.ClampMagnitude(delta,speed*dt)+Vector3.up*downward*dt);
        float moved=Vector2.Distance(new Vector2(before.x,before.z),new Vector2(transform.position.x,transform.position.z));
        DistanceWalked+=moved;IsWalking=moved>.0001f;
        blocked=IsWalking?0:blocked+dt;
        if(blocked>1f){hasGoal=false;wait=.3f;blocked=0;}
        Face(goal,dt);Animate(moved,dt);
    }
    private bool ChooseGoal()
    {
        // shortcut: goals are local direct walks; use NavMesh for routes across town.
        for(int attempt=0;attempt<16;attempt++)
        {
            float angle=(float)random.NextDouble()*Mathf.PI*2,radius=roamRadius*Mathf.Sqrt((float)random.NextDouble());
            var point=home+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
            if((point-transform.position).sqrMagnitude<.7f*.7f)continue;
            if(!Physics.Raycast(point+Vector3.up*3,Vector3.down,out RaycastHit floor,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            if(floor.collider.GetComponentInParent<ForestNpc>()!=null||Mathf.Abs(floor.point.y-home.y)>.3f||floor.normal.y<.8f)continue;
            point.y=floor.point.y+.025f;
            bool occupied=false;
            foreach(var collider in Physics.OverlapCapsule(point+Vector3.up*.48f,point+Vector3.up*1.7f,.46f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(collider!=controller&&!collider.transform.IsChildOf(transform)){occupied=true;break;}
            if(occupied)continue;
            goal=point;hasGoal=true;return true;
        }
        return false;
    }
    private void Face(Vector3 point,float dt)
    {
        Vector3 direction=point-transform.position;direction.y=0;
        if(direction.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),150f*dt);
    }
    private void Animate(float moved,float dt)
    {
        phase+=moved*18f;float amount=IsWalking?Mathf.Sin(phase):0,blend=1-Mathf.Exp(-12f*dt);
        leftLeg.localRotation=Quaternion.Slerp(leftLeg.localRotation,leftLegRest*Quaternion.Euler(amount*28,0,0),blend);
        rightLeg.localRotation=Quaternion.Slerp(rightLeg.localRotation,rightLegRest*Quaternion.Euler(-amount*28,0,0),blend);
        leftArm.localRotation=Quaternion.Slerp(leftArm.localRotation,leftArmRest*Quaternion.Euler(-amount*9,0,0),blend);
        rightArm.localRotation=Quaternion.Slerp(rightArm.localRotation,rightArmRest*Quaternion.Euler(amount*9,0,0),blend);
        visual.localPosition=Vector3.Lerp(visual.localPosition,visualOrigin+Vector3.up*(IsWalking?Mathf.Abs(amount)*.018f:0),blend);
    }
}
