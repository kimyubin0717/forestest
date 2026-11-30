using UnityEngine;

/// <summary>양팔과 장갑을 카메라 기준 좌표에 고정합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestTwoHandGrip : MonoBehaviour
{
    public ForestFirstPersonTool tool;
    public Transform leftHand, rightHand, leftForearm, rightForearm;
    [Tooltip("카메라 기준 손의 앞뒤 위치 보정(m)")]
    public float upperGrip = -.12f;
    public float lowerGrip = -.12f;
    public Vector3 leftArmOrigin = new Vector3(-.32f, -.43f, .06f);
    public Vector3 rightArmOrigin = new Vector3(.32f, -.43f, .06f);

    public void UpdateGrip()
    {
        if (tool == null || tool.heldTool == null || tool.viewCamera == null) return;
        // Hands stay in camera space even when world collision stops the tool.
        PlaceHand(leftHand, upperGrip, -1f);
        PlaceHand(rightHand, lowerGrip, 1f);
        ConnectArm(leftForearm, leftHand, leftArmOrigin, -1f);
        ConnectArm(rightForearm, rightHand, rightArmOrigin, 1f);
    }

    private void PlaceHand(Transform hand, float depthOffset, float side)
    {
        if (hand == null) return;
        var camera = tool.viewCamera.transform;
        hand.SetPositionAndRotation(camera.TransformPoint(tool.holdPosition + new Vector3(side * .024f, 0f, depthOffset)),
            camera.rotation * Quaternion.Euler(90f, 0f, 0f));
        hand.localScale = new Vector3(side * .85f, .85f, .85f);
    }

    private void ConnectArm(Transform arm, Transform hand, Vector3 origin, float side)
    {
        if (arm == null || hand == null) return;
        var camera = tool.viewCamera.transform;
        float depthOffset = hand == leftHand ? upperGrip : lowerGrip;
        Vector3 wrist = tool.holdPosition + new Vector3(side * .024f, 0f, depthOffset)
            + Quaternion.Euler(90f, 0f, 0f) * new Vector3(side * .065f, -.012f, -.015f);
        Vector3 delta = wrist - origin;
        arm.position = camera.TransformPoint((origin + wrist) * .5f);
        arm.rotation = camera.rotation * Quaternion.FromToRotation(Vector3.up, delta);
        // Capsule primitive is two metres tall at unit scale.
        arm.localScale = new Vector3(.085f, Mathf.Max(.05f, delta.magnitude * .5f + .015f), .085f);
    }
}
