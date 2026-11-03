using UnityEngine;

/// <summary>장갑은 도구의 공통 손잡이에 고정하고 팔은 실제 손목까지 연결합니다.</summary>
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
        if (tool == null || tool.heldTool == null || tool.viewCamera == null || tool.rightHand == null) return;
        // The collision limiter moves this anchor together with the held model.
        PlaceHand(leftHand, upperGrip, -1f);
        PlaceHand(rightHand, lowerGrip, 1f);
        ConnectArm(leftForearm, leftHand, leftArmOrigin, -1f);
        ConnectArm(rightForearm, rightHand, rightArmOrigin, 1f);
    }

    private void PlaceHand(Transform hand, float depthOffset, float side)
    {
        if (hand == null) return;
        var anchor = tool.rightHand;
        hand.SetPositionAndRotation(anchor.TransformPoint(new Vector3(side * .024f, 0f, depthOffset)),
            anchor.rotation * Quaternion.Euler(90f, 0f, 0f));
        hand.localScale = new Vector3(side * .85f, .85f, .85f);
    }

    private void ConnectArm(Transform arm, Transform hand, Vector3 origin, float side)
    {
        if (arm == null || hand == null) return;
        var camera = tool.viewCamera.transform;
        Vector3 shoulder = camera.TransformPoint(origin);
        Vector3 wrist = hand.position + hand.rotation * new Vector3(side * .065f, -.012f, -.015f);
        Vector3 delta = camera.InverseTransformDirection(wrist - shoulder);
        arm.position = (shoulder + wrist) * .5f;
        arm.rotation = camera.rotation * Quaternion.FromToRotation(Vector3.up, delta);
        // Capsule primitive is two metres tall at unit scale.
        arm.localScale = new Vector3(.085f, Mathf.Max(.05f, delta.magnitude * .5f + .015f), .085f);
    }
}
