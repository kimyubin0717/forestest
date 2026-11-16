using UnityEngine;

/// <summary>손잡이를 기준으로 양손을 배치하고 카메라 아래에서 팔을 연결합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestTwoHandGrip : MonoBehaviour
{
    public ForestFirstPersonTool tool;
    public Transform leftHand, rightHand, leftForearm, rightForearm;
    public float upperGrip;
    public float lowerGrip;
    public Vector3 leftArmOrigin = new Vector3(-.32f, -.53f, .15f);
    public Vector3 rightArmOrigin = new Vector3(.32f, -.53f, .15f);

    // Blade roll is deliberately excluded from the common handle frame.
    public Quaternion GripRotation => tool.rightHand.rotation * Quaternion.Euler(-12f, 0f, 0f);

    public void UpdateGrip()
    {
        if (tool == null || tool.heldTool == null || tool.viewCamera == null || tool.rightHand == null) return;
        PlaceHand(leftHand, upperGrip);
        PlaceHand(rightHand, lowerGrip);
        ConnectArm(leftForearm, leftHand, leftArmOrigin, -1f);
        ConnectArm(rightForearm, rightHand, rightArmOrigin, 1f);
    }

    private void PlaceHand(Transform hand, float depth)
    {
        if (hand == null) return;
        hand.SetPositionAndRotation(tool.rightHand.position + GripRotation * new Vector3(0f, 0f, depth), GripRotation);
        hand.localScale = Vector3.one;
    }

    private void ConnectArm(Transform arm, Transform hand, Vector3 origin, float side)
    {
        if (arm == null || hand == null) return;
        var camera = tool.viewCamera.transform;
        Vector3 shoulder = camera.TransformPoint(origin);
        Vector3 wrist = hand.TransformPoint(new Vector3(side * .139f, -.017f, -.025f));
        Vector3 delta = wrist - shoulder;
        arm.SetPositionAndRotation((shoulder + wrist) * .5f, Quaternion.FromToRotation(Vector3.up, delta));
        arm.localScale = new Vector3(.092f, Mathf.Max(.05f, delta.magnitude * .5f + .012f), .092f);
    }
}
