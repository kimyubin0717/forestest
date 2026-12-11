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

    private struct ArmSkin
    {
        public Transform upper, forearm;
        public float upperLength, forearmLength;

        public void Reset()
        {
            if (upper != null) upper.localScale = Vector3.one;
            if (forearm != null) forearm.localScale = Vector3.one;
        }
    }

    private ArmSkin leftSkin, rightSkin;

    private void Awake()
    {
        if (firstPersonAnimator == null) return;
        foreach (var renderer in firstPersonAnimator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer.name.EndsWith("Left_Arm", System.StringComparison.Ordinal))
                leftSkin = BindArmSkin(renderer, leftUpperArm, leftForearm, leftHand);
            else if (renderer.name.EndsWith("Right_Arm", System.StringComparison.Ordinal))
                rightSkin = BindArmSkin(renderer, rightUpperArm, rightForearm, rightHand);
        }
    }

    private static ArmSkin BindArmSkin(SkinnedMeshRenderer renderer, Transform upper, Transform forearm, Transform hand)
    {
        if (upper == null || forearm == null || hand == null) return default;
        var bones = renderer.bones;
        int upperIndex = System.Array.IndexOf(bones, upper);
        int forearmIndex = System.Array.IndexOf(bones, forearm);
        float upperLength = forearm.localPosition.magnitude;
        if (upperIndex < 0 || forearmIndex < 0 || upperLength < .001f) return default;

        var skin = new ArmSkin
        {
            upper = CreateSkinBone(upper),
            forearm = CreateSkinBone(forearm),
            upperLength = upperLength,
            // The approved forearm's end extends past the hand pivot in the bind pose.
            forearmLength = hand.localPosition.magnitude + .082f
        };
        bones[upperIndex] = skin.upper;
        bones[forearmIndex] = skin.forearm;
        renderer.bones = bones;
        return skin;
    }

    private static Transform CreateSkinBone(Transform bone)
    {
        // Scale only the rendered arm. The hand stays on the original unscaled bone chain.
        var skin = new GameObject("Arm skin length").transform;
        skin.SetParent(bone, false);
        return skin;
    }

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
            leftSkin.Reset();
            rightSkin.Reset();
        }
    }

    private void LateUpdate() { UpdateGrip(); }

    public void UpdateGrip()
    {
        if (tool == null || !tool.Equipped || tool.rightHand == null || tool.viewCamera == null) return;
        if (tool.presentation != null && tool.presentation.TryGetGrip(out var left, out var right))
        {
            PoseHand(true, left.position, left.rotation);
            PoseHand(false, right.position, right.rotation);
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
            left ? leftHand : rightHand, left ? leftSkin : rightSkin, left ? -1f : 1f, target, rotation, bend);
    }

    private void FitArm(Transform upper, Transform lower, Transform hand, ArmSkin skin, float side, Vector3 target, Quaternion rotation, float bend)
    {
        if (upper == null || lower == null || hand == null) return;
        var camera = tool.viewCamera.transform;
        Vector3 shoulder = camera.TransformPoint(new Vector3(side * .32f, -.43f, .02f));
        Vector3 elbow = Vector3.Lerp(shoulder, target, .48f) + (camera.right * (side * .035f) - camera.up * .04f) * bend;
        Vector3 upperSegment = elbow - shoulder;
        Vector3 forearmSegment = target - elbow;
        upper.SetPositionAndRotation(shoulder, Quaternion.FromToRotation(upper.up, upperSegment) * upper.rotation);
        lower.SetPositionAndRotation(elbow, Quaternion.FromToRotation(lower.up, forearmSegment) * lower.rotation);
        hand.SetPositionAndRotation(target, rotation);
        if (skin.upper != null)
        {
            skin.upper.localScale = new Vector3(1f, upperSegment.magnitude / skin.upperLength, 1f);
            skin.forearm.localScale = new Vector3(1f, forearmSegment.magnitude / skin.forearmLength, 1f);
        }
    }
}
