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
    private Color originalAmbient, originalFog, originalSunColor, originalSky, originalEquator, originalGround;
    private Material originalSkybox, runtimeSkybox;
    private float skyExposure;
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
        originalSky = RenderSettings.ambientSkyColor; originalEquator = RenderSettings.ambientEquatorColor; originalGround = RenderSettings.ambientGroundColor;
        originalSkybox = RenderSettings.skybox;
        if (Application.isPlaying && originalSkybox != null && originalSkybox.HasProperty("_Exposure"))
        { runtimeSkybox = new Material(originalSkybox); skyExposure = originalSkybox.GetFloat("_Exposure"); RenderSettings.skybox = runtimeSkybox; }
        if (sun != null)
        {
            originalRotation = sun.transform.rotation; originalSunColor = sun.color;
            originalSunIntensity = sun.intensity;
        }
    }
    public void ApplyLighting()
    {
        CaptureLighting();
        float elevation = Mathf.Max(0f, Mathf.Sin((Hour - 6f) / 24f * Mathf.PI * 2f));
        float golden = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .8f, elevation));
        float daylight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin((Hour - 6f) / 24f * Mathf.PI * 2f) * 3f));
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler((Hour - 6f) * 15f, -30f, 0f);
            sun.intensity = originalSunIntensity * daylight;
            sun.color = Color.Lerp(new Color(1f, .96f, .88f), new Color(1f, .83f, .63f), golden);
        }
        if (runtimeSkybox != null) runtimeSkybox.SetFloat("_Exposure", skyExposure * Mathf.Lerp(.08f, 1f, daylight));
        if (moon != null) moon.intensity = .3f * (1f - daylight);
        // Cooler sky fill and restrained ground bounce preserve a clear warm-sun / cool-shadow separation.
        Shader.SetGlobalFloat("_ForestSunShaftStrength", daylight * Mathf.Lerp(.3f, 1f, golden));
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.10f, .14f, .26f), new Color(.78f, .85f, .94f), daylight);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.08f, .10f, .18f), new Color(.63f, .64f, .61f), daylight);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(.05f, .06f, .10f), new Color(.42f, .38f, .30f), daylight);
        // 낮 안개색 = 하늘 지평선색(화면 측정 189,228,242). 멀리 안개에 묻힌 원경 잔디가 하늘과 이어져 외곽 끝(회색 띠)이 보이지 않게 한다.
        RenderSettings.fogColor = Color.Lerp(new Color(.025f, .045f, .10f), Color.Lerp(new Color(.74f, .89f, .95f), new Color(.77f, .76f, .69f), golden), daylight);
        if (seasons != null) seasons.Apply();
    }
    private void OnDestroy()
    {
        Shader.SetGlobalFloat("_ForestSunShaftStrength", 0f);
        if (!captured) return;
        RenderSettings.ambientMode = originalMode; RenderSettings.ambientLight = originalAmbient;
        RenderSettings.fogColor = originalFog;
        RenderSettings.ambientSkyColor = originalSky; RenderSettings.ambientEquatorColor = originalEquator; RenderSettings.ambientGroundColor = originalGround;
        if (runtimeSkybox != null) { RenderSettings.skybox = originalSkybox; Destroy(runtimeSkybox); }
        if (sun != null) { sun.transform.rotation = originalRotation; sun.intensity = originalSunIntensity; sun.color = originalSunColor; }
    }
}
