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
            // Freeze only the first-person pose; the world body still walks and runs.
            firstPersonAnimator.SetFloat("Speed", 0f);
            firstPersonAnimator.SetBool("Equipped", tool != null && tool.Equipped);
            firstPersonAnimator.Play(tool != null && tool.Equipped ? "Hold" : "Locomotion", 0, 0f);
            firstPersonAnimator.speed = 0f;
            firstPersonAnimator.Update(0f);
        }
    }

    private void LateUpdate() { UpdateGrip(); }

    public void UpdateGrip()
    {
        if (tool == null || !tool.Equipped || tool.rightHand == null || tool.viewCamera == null) return;
        if (tool.game != null && tool.game.SelectedSlot == ForestPlayerInventory.WateringCan)
        {
            foreach(var anchor in tool.heldTool.GetComponentsInChildren<Transform>())
            {if(anchor.name.EndsWith("Grip_Left"))PoseHand(true,anchor.position,anchor.rotation);if(anchor.name.EndsWith("Grip_Right"))PoseHand(false,anchor.position,anchor.rotation);}
            return;
        }
        var grip = tool.GetComponent<ForestTwoHandGrip>();
        if (grip == null) return;
        // The sphere meshes stay rigid; only the arm bones follow the collision-resolved handle.
        PoseHand(true, tool.rightHand.position + grip.GripRotation * new Vector3(-.103f, 0, 0), grip.GripRotation);
        PoseHand(false, tool.rightHand.position + grip.GripRotation * new Vector3(.103f, 0, 0), grip.GripRotation);
    }

    public void PoseHand(bool left, Vector3 target, Quaternion rotation, float bend = 1f)
    {
        FitArm(left ? leftUpperArm : rightUpperArm, left ? leftForearm : rightForearm,
            left ? leftHand : rightHand, left ? -1f : 1f, target, rotation, bend);
    }

    private void FitArm(Transform upper, Transform lower, Transform hand, float side, Vector3 target, Quaternion rotation, float bend)
    {
        if (upper == null || lower == null || hand == null) return;
        var camera = tool.viewCamera.transform;
        Vector3 shoulder = camera.TransformPoint(new Vector3(side * .32f, -.43f, .02f));
        Vector3 elbow = Vector3.Lerp(shoulder, target, .48f) + (camera.right * (side * .035f) - camera.up * .04f) * bend;
        upper.position = shoulder;
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - shoulder) * upper.rotation;
        lower.position = elbow;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - elbow) * lower.rotation;
        hand.SetPositionAndRotation(target, rotation);
    }
}
