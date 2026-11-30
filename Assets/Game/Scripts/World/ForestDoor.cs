using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestDoor : MonoBehaviour
{
    public Rigidbody hinge;
    public BoxCollider doorway;
    public Collider leaf;
    public bool IsOpen { get; private set; }
    private Quaternion closed;
    private void Awake() { closed = hinge.transform.localRotation; }
    public string Prompt => IsOpen ? "E · 집 문 닫기" : "E · 집 문 열기";
    public static ForestDoor Focused(ForestGameSession game) => ForestInteractionFocus.Find<ForestDoor>(game);
    public bool Interact(ForestGameSession game)
    {
        if (!isActiveAndEnabled || game == null || !game.IsPlaying || game.player == null ||
            Vector3.Distance(leaf.ClosestPoint(game.player.transform.position), game.player.transform.position) > 3.5f) return false;
        var player = game.player.GetComponent<CharacterController>();
        if (IsOpen && player != null && doorway.bounds.Intersects(player.bounds))
        { game.Notify("문에서 한 걸음 비켜서 닫아 주세요"); return false; }
        IsOpen = !IsOpen; ForestSounds.Play(ForestSoundId.Door, leaf.transform.position); return true;
    }
    private void FixedUpdate()
    {
        Quaternion target = Quaternion.AngleAxis(IsOpen ? -90f : 0f, Vector3.up) * hinge.transform.parent.rotation * closed;
        hinge.MoveRotation(Quaternion.RotateTowards(hinge.rotation, target, 200f * Time.fixedDeltaTime));
    }
}
