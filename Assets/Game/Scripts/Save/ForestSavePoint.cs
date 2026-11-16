using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestSavePoint : MonoBehaviour
{
    public enum SaveKind { Fountain, Bed }
    public SaveKind kind;
    public string displayName;
    public Collider interactionCollider;
    public Transform respawnPoint;
    public Transform bedView;
    private ForestGameSession sleepingGame;
    public string Prompt => kind == SaveKind.Bed ? "E · 침대에서 자기 · 다음 날 아침 / 자동 저장" : "E · 분수대에서 저장";
    public static ForestSavePoint Focused(ForestGameSession game) => ForestInteractionFocus.Find<ForestSavePoint>(game);
    public bool InRange(ForestGameSession game) => isActiveAndEnabled && game != null && game.player != null &&
        game.gameObject.scene == gameObject.scene && interactionCollider != null && respawnPoint != null &&
        Vector3.Distance(interactionCollider.ClosestPoint(game.player.transform.position), game.player.transform.position) <= 3.5f;
    public bool IsSleepingFor(ForestGameSession game) => sleepingGame == game && game != null && game.State == ForestGameSession.ScreenState.Sleeping;
    public void Interact(ForestGameSession game)
    {
        if (game == null || !game.IsPlaying || !InRange(game) || game.checkpoint == null) return;
        if (kind == SaveKind.Fountain) game.checkpoint.SaveAt(this);
        else if (kind == SaveKind.Bed && sleepingGame == null && bedView != null) StartCoroutine(Sleep(game));
    }
    private IEnumerator Sleep(ForestGameSession game)
    {
        sleepingGame = game;
        var pivot = game.view.cameraPivot;
        Vector3 position = pivot.localPosition;
        Quaternion rotation = pivot.localRotation;
        bool saved = false;
        game.BeginSleep();
        try
        {
            pivot.SetPositionAndRotation(bedView.position, bedView.rotation);
            saved = game.checkpoint.SaveAt(this);
            if (saved) yield return new WaitForSecondsRealtime(1.1f);
        }
        finally
        {
            pivot.localPosition = position; pivot.localRotation = rotation;
            if (saved)
            {
                game.player.ResetPosition(respawnPoint.position, respawnPoint.rotation);
                game.view.pitch = 6f; game.view.ApplyLookDelta(Vector2.zero);
                game.Notify("푹 쉬었습니다 · 다음 날 오전 8시 · 자동 저장 완료");
            }
            sleepingGame = null;
            if (game.State == ForestGameSession.ScreenState.Sleeping) game.Resume();
        }
    }
}
