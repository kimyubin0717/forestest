using UnityEngine;

public static class ForestDisplaySettings
{
    private const string ModeKey = "forest.display.fullscreen";
    private const string WidthKey = "forest.display.windowWidth", HeightKey = "forest.display.windowHeight";
    public static bool Fullscreen => Screen.fullScreen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (!Application.isEditor && PlayerPrefs.HasKey(ModeKey)) SetFullscreen(PlayerPrefs.GetInt(ModeKey) == 1);
    }
    public static void SetFullscreen(bool fullscreen)
    {
        if (Application.isEditor) return;
        if (!Fullscreen && fullscreen)
        { PlayerPrefs.SetInt(WidthKey, Screen.width); PlayerPrefs.SetInt(HeightKey, Screen.height); }
        var desktop = Screen.currentResolution;
        int width = fullscreen ? desktop.width : Mathf.Clamp(PlayerPrefs.GetInt(WidthKey, 1280), 640, Mathf.Max(640, desktop.width));
        int height = fullscreen ? desktop.height : Mathf.Clamp(PlayerPrefs.GetInt(HeightKey, 720), 360, Mathf.Max(360, desktop.height));
        Screen.SetResolution(width, height, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        PlayerPrefs.SetInt(ModeKey, fullscreen ? 1 : 0); PlayerPrefs.Save();
    }
}
