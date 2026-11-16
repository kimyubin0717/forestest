using UnityEngine;

[RequireComponent(typeof(ForestPlayerController))]
[DisallowMultipleComponent]
public sealed class ForestBoundaryReturn : MonoBehaviour
{
    public Transform boundaryRoot;
    public Transform returnPoint;
    private ForestPlayerController player;
    private bool pendingReturn;
    private float nextReturn;

    private void Awake() { player = GetComponent<ForestPlayerController>(); }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (boundaryRoot == null || returnPoint == null || pendingReturn || Time.unscaledTime < nextReturn) return;
        if (hit.collider != null && hit.collider.transform.IsChildOf(boundaryRoot)) pendingReturn = true;
    }

    private void LateUpdate()
    {
        if (!pendingReturn) return;
        pendingReturn = false;
        if (player == null || returnPoint == null) return;
        // Teleport after CharacterController.Move finishes its collision callbacks.
        player.ResetPosition(returnPoint.position, returnPoint.rotation);
        nextReturn = Time.unscaledTime + .5f;
        if (player.game != null) player.game.Notify("마을 중앙으로 돌아왔습니다");
    }
}
