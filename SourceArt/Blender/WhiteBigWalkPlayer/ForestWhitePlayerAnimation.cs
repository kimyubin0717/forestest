using UnityEngine;

/// <summary>고정된 흰색 모델에 이동 애니메이션과 기존 도구의 손잡이 자세만 적용합니다.</summary>
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class ForestWhitePlayerAnimation : MonoBehaviour
{
    public ForestPlayerController player;
    public ForestFirstPersonTool tool;
    public Animator bodyAnimator, firstPersonAnimator;
    public Transform leftUpperArm, leftForearm, leftHand;
    public Transform rightUpperArm, rightForearm, rightHand;

    private void Update()
    {
        if (player == null || tool == null) return;
        bool playing = player.game == null || player.game.IsPlaying;
        SetMotion(playing ? player.HorizontalSpeed : 0f, playing && !player.IsGrounded);
    }

    public void SetMotion(float speed, bool airborne)
    {
        if (bodyAnimator != null)
        {
            bodyAnimator.SetFloat("Speed", speed);
            bodyAnimator.SetBool("Airborne", airborne);
        }
        if (firstPersonAnimator != null)
        {
            firstPersonAnimator.SetFloat("Speed", speed);
            firstPersonAnimator.SetBool("Equipped", tool != null && tool.Equipped);
        }
    }

    private void LateUpdate() { UpdateGrip(); }

    public void UpdateGrip()
    {
        if (tool == null || !tool.Equipped || tool.rightHand == null || tool.viewCamera == null) return;
        var grip = tool.GetComponent<ForestTwoHandGrip>();
        if (grip == null) return;
        // The sphere meshes stay rigid; only the arm bones follow the collision-resolved handle.
        FitArm(leftUpperArm, leftForearm, leftHand, -1f, grip.GripRotation);
        FitArm(rightUpperArm, rightForearm, rightHand, 1f, grip.GripRotation);
    }

    private void FitArm(Transform upper, Transform lower, Transform hand, float side, Quaternion rotation)
    {
        if (upper == null || lower == null || hand == null) return;
        var camera = tool.viewCamera.transform;
        Vector3 shoulder = camera.TransformPoint(new Vector3(side * .32f, -.43f, .02f));
        Vector3 target = tool.rightHand.position + rotation * new Vector3(side * .103f, 0f, 0f);
        Vector3 elbow = Vector3.Lerp(shoulder, target, .48f) + camera.right * (side * .035f) - camera.up * .04f;
        upper.position = shoulder;
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - shoulder) * upper.rotation;
        lower.position = elbow;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - elbow) * lower.rotation;
        hand.SetPositionAndRotation(target, rotation);
    }
}
