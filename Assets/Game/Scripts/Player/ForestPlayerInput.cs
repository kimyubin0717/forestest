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
        if (game.opening != null && game.opening.IsFilm) { if(keyboard.escapeKey.wasPressedThisFrame)game.opening.ToggleFilmPause(); return; }
        if (ForestMineCinematic.Active) { if (keyboard.spaceKey.wasPressedThisFrame) ForestMineCinematic.RequestSkip(); return; }
        if (ForestGameUI.Loading || ForestContinuousMine.AnyBusy) return;
        if (keyboard.escapeKey.wasPressedThisFrame && !ForestMineCinematic.Active)   // the auto-dig film plays to its end (15 s)
        {
            if (!game.IsPlaying) ForestSounds.Play(ForestSoundId.UICancel, null, .8f, 0f);   // closing a screen
            if (game.narrative!=null&&game.narrative.Active)game.narrative.Finish();
            else if (game.IsPlaying) { game.Pause(); ForestSounds.Play(ForestSoundId.UISelect, null, .8f, 0f); }
            else if (game.State == ForestGameSession.ScreenState.Pause || game.State == ForestGameSession.ScreenState.Shop || game.State == ForestGameSession.ScreenState.Inventory || game.State == ForestGameSession.ScreenState.Dialogue || game.State == ForestGameSession.ScreenState.Record || game.State == ForestGameSession.ScreenState.Journal || game.State == ForestGameSession.ScreenState.Settlement || game.State == ForestGameSession.ScreenState.Production)
                game.Resume();
            else if (game.State == ForestGameSession.ScreenState.Help) game.CloseHelp();
        }
        if (keyboard.jKey.wasPressedThisFrame)
        {
            var before = game.State;
            game.ToggleJournal();
            if (game.State != before)
                ForestSounds.Play(game.IsPlaying ? ForestSoundId.UICancel : ForestSoundId.BookOpen, pitchJitter: 0f);
        }
        bool inLockedRoom = game.IsPlaying && game.player != null && game.expedition != null && !game.expedition.EndingBSeen &&
            game.expedition.mine?.continuousTerrain?.InsideTruthRoom(game.player.transform.position) == true;
        if (inLockedRoom && (keyboard.homeKey.wasPressedThisFrame || keyboard.xKey.wasPressedThisFrame))
        {
            game.NotifyImportant("나가는 길이 없다. 바닥의 일지를 읽어보자.");
            return;
        }
        if (keyboard.homeKey.wasPressedThisFrame && game.IsPlaying && game.player != null)
        {
            if (System.Array.Exists(ForestVoxelWorld.For(game), w => w.Contains(game.player.transform.position))) ForestVoxelWorld.TryReturn(game);
            else if (game.expedition != null) game.expedition.mine.ReturnToEntrance();
        }
        if (keyboard.iKey.wasPressedThisFrame)
        {
            var before = game.State;
            game.ToggleInventory();
            if (game.State != before)
                ForestSounds.Play(game.IsPlaying ? ForestSoundId.UICancel : ForestSoundId.UISelect, pitchJitter: 0f);
        }
        if (!game.IsPlaying) return;
        if (keyboard.xKey.wasPressedThisFrame && game.expedition != null) { game.expedition.ToggleVehicle(); return; }
        if (game.inventory == null || ForestVehicle.Mounted(game) != null) return;
        if (keyboard.digit1Key.wasPressedThisFrame) game.SelectSlot(game.inventory.EquipmentTool(0));
        if (keyboard.digit2Key.wasPressedThisFrame) game.SelectSlot(game.inventory.EquipmentTool(1));
        if (keyboard.digit3Key.wasPressedThisFrame) game.SelectSlot(game.inventory.EquipmentTool(2));
    }
}
