using UnityEngine;
using UnityEngine.Rendering;

/// <summary>게임을 플레이하는 동안만 흐르는 날짜와 낮/밤 조명입니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestWorldClock : MonoBehaviour
{
    public ForestGameSession game;
    public Light sun;
    public Light moon;
    public ForestSeasons seasons;
    [Min(30f)] public float secondsPerDay = 720f;
    [Range(0f, 24f)] public float startingHour = 8f;
    public int Day { get; private set; } = 1;
    public float Hour { get; private set; } = 8f;
    public bool IsNight => Hour < 6f || Hour >= 18f;
    public string DisplayTime => (seasons != null ? seasons.DisplayName + " · " : "") + Day + "일째  ·  " + Mathf.FloorToInt(Hour).ToString("00") + ":" +
        Mathf.FloorToInt((Hour % 1f) * 60f).ToString("00") + (IsNight ? "  밤" : "  낮");
    private bool captured;
    private Color originalAmbient, originalFog, originalSunColor;
    private AmbientMode originalMode;
    private Quaternion originalRotation;
    private float originalSunIntensity;

    private void Start() { CaptureLighting(); ApplyLighting(); }
    private void Update() { if (game != null && game.IsPlaying) Advance(Time.deltaTime); }

    public void ResetClock() { Restore(1, startingHour); }
    public void Restore(int day, float hour)
    {
        Day = Mathf.Max(1, day); Hour = Mathf.Clamp(hour, 0f, 23.9999f);
        ApplyLighting();
    }
    public void Advance(float seconds)
    {
        if (seconds <= 0f) return;
        float total = Hour + seconds * 24f / Mathf.Max(30f, secondsPerDay);
        int days = Mathf.FloorToInt(total / 24f);
        Hour = total % 24f;
        for (int i = 0; i < days; i++)
        {
            Day++;
            if (game != null && game.market != null) game.market.AdvanceDay();
        }
        ApplyLighting();
    }
    private void CaptureLighting()
    {
        if (captured) return;
        captured = true;
        originalAmbient = RenderSettings.ambientLight; originalMode = RenderSettings.ambientMode;
        originalFog = RenderSettings.fogColor;
        if (sun != null)
        {
            originalRotation = sun.transform.rotation; originalSunColor = sun.color;
            originalSunIntensity = sun.intensity;
        }
    }
    public void ApplyLighting()
    {
        CaptureLighting();
        float daylight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin((Hour - 6f) / 24f * Mathf.PI * 2f) * 3f));
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler((Hour - 6f) * 15f, -30f, 0f);
            sun.intensity = originalSunIntensity * daylight;
            sun.color = Color.Lerp(new Color(1f, .55f, .32f), originalSunColor, daylight);
        }
        if (moon != null) moon.intensity = .3f * (1f - daylight);
        // 부드러운 조명: 하늘·지평선·땅 3색 주변광으로 그림자 쪽을 따뜻하게 채워 손그림 텍스처가 평평하게 보이지 않게 한다.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.10f, .14f, .26f), new Color(.80f, .86f, .90f), daylight);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.08f, .10f, .18f), new Color(.70f, .68f, .60f), daylight);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(.05f, .06f, .10f), new Color(.50f, .44f, .36f), daylight);
        RenderSettings.ambientLight = RenderSettings.ambientEquatorColor;
        RenderSettings.fogColor = Color.Lerp(new Color(.025f, .045f, .10f), originalFog, daylight);
        if (seasons != null) seasons.Apply();
    }
    private void OnDestroy()
    {
        if (!captured) return;
        RenderSettings.ambientMode = originalMode; RenderSettings.ambientLight = originalAmbient;
        RenderSettings.fogColor = originalFog;
        if (sun != null) { sun.transform.rotation = originalRotation; sun.intensity = originalSunIntensity; sun.color = originalSunColor; }
    }
}
