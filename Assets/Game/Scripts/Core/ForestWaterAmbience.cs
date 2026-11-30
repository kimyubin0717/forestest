using UnityEngine;

/// <summary>물 표면 가까이에서만 재생하는 환경음. 배경 음악·환경음 설정을 따릅니다.</summary>
public sealed class ForestWaterAmbience : MonoBehaviour
{
    private ForestGameSession game;
    private float nextFind;
    private void Update()
    {
        if (game == null && Time.unscaledTime >= nextFind)
        { game = FindFirstObjectByType<ForestGameSession>(); nextFind = Time.unscaledTime + 2f; }
        if (game == null || game.player == null || game.State == ForestGameSession.ScreenState.Title ||
            game.State == ForestGameSession.ScreenState.Worlds || game.State == ForestGameSession.ScreenState.Help) return;
        var gap = game.player.transform.position - transform.position;
        if (gap.sqrMagnitude > 400f || Mathf.Abs(gap.y) > 8f) return;
        ForestSounds.Loop(this, ForestSoundId.AmbienceWater, transform.position, .6f);
    }
}
