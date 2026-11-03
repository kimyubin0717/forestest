using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>메뉴와 슬롯 단축키. 이동 입력은 ForestPlayerController가 담당합니다.</summary>
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public sealed class ForestPlayerInput : MonoBehaviour
{
    [Header("드래그 연결 — Game Systems")]
    [Tooltip("Game Systems의 ForestGameSession을 넣으세요.")]
    public ForestGameSession game;

    private void Update()
    {
        if (game == null) return;
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (game.IsPlaying) game.Pause();
            else if (game.State == ForestGameSession.ScreenState.Pause || game.State == ForestGameSession.ScreenState.Shop || game.State == ForestGameSession.ScreenState.Inventory || game.State == ForestGameSession.ScreenState.Dialogue)
                game.Resume();
            else if (game.State == ForestGameSession.ScreenState.Help) game.ReturnToTitle();
        }
        if (keyboard.iKey.wasPressedThisFrame) game.ToggleInventory();
        if (!game.IsPlaying) return;
        if (keyboard.digit1Key.wasPressedThisFrame) game.SelectSlot(0);
        if (keyboard.digit2Key.wasPressedThisFrame) game.SelectSlot(1);
        if (keyboard.digit3Key.wasPressedThisFrame) game.SelectSlot(2);
        if (keyboard.digit4Key.wasPressedThisFrame) game.SelectSlot(3);
        if (keyboard.digit5Key.wasPressedThisFrame) game.SelectSlot(4);
        if (keyboard.digit6Key.wasPressedThisFrame) game.SelectSlot(5);
        if (keyboard.digit7Key.wasPressedThisFrame) game.SelectSlot(6);
        if (keyboard.digit8Key.wasPressedThisFrame) game.SelectSlot(7);
    }
}
