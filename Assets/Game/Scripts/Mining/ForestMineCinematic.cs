using UnityEngine;

/// <summary>
/// Screen state of the excavator auto-dig cinematic (drawn by ForestGameUI): letterbox bars, fade to black, a caption.
/// Also owns the temporary film camera so the player's own camera and pose stay untouched.
/// </summary>
public static class ForestMineCinematic
{
    public const float FarClip = 44f;
    public static bool Active { get; private set; }
    public static bool SkipRequested { get; private set; }
    public static void RequestSkip(){if(Active)SkipRequested=true;}
    public static float Letterbox, Black, CaptionAlpha;
    public static string Caption = "";
    private static Camera film, player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Active = false; Letterbox = Black = CaptionAlpha = 0; Caption = ""; film = player = null; }

    public static Camera Begin(Camera playerCamera)
    {
        End();
        Active = true; SkipRequested=ForestAccessibility.ReducedMotion; player = playerCamera;
        var go = new GameObject("Auto-dig film camera");
        film = go.AddComponent<Camera>();
        if (player != null) { film.CopyFrom(player); go.transform.SetPositionAndRotation(player.transform.position, player.transform.rotation); }
        film.depth = (player != null ? player.depth : 0) + 10;
        film.clearFlags = CameraClearFlags.SolidColor; film.backgroundColor = new Color(.02f, .015f, .012f);   // unbuilt far chunks read as cave darkness
        // The camera only sees as far as the dig waits for finished chunks (ForestContinuousMine: 50 m); beyond is cave darkness.
        film.fieldOfView = 55f; film.farClipPlane = FarClip;
        // A warm fill light rides with the camera so the soil walls read in the dark (only during the film).
        var fill = new GameObject("Film fill light").AddComponent<Light>(); fill.transform.SetParent(go.transform, false); fill.transform.localPosition = new Vector3(0, .5f, 0);
        fill.type = LightType.Point; fill.range = 30f; fill.intensity = 9f; fill.color = new Color(1f, .82f, .62f); fill.shadows = LightShadows.None;
        // Keep the real view visible while the excavation geometry is prepared.
        film.enabled = false;
        return film;
    }
    public static void ShowFilm()
    {
        if (film == null) return;
        if (player != null) player.enabled = false;
        film.enabled = true;
    }
    /// <summary>Back to the player's camera while the bars and the fade are still on screen.</summary>
    public static void ReturnToPlayer()
    {
        if (player != null) player.enabled = true;
        if (film != null) Object.Destroy(film.gameObject);
        film = null;
        Shader.SetGlobalFloat("_ForestRevealOn", 0f);
    }
    public static void End()
    {
        if (player != null) player.enabled = true;
        if (film != null) Object.Destroy(film.gameObject);
        film = null; player = null; Active = false; SkipRequested=false; Letterbox = Black = CaptionAlpha = 0; Caption = "";
        Shader.SetGlobalFloat("_ForestRevealOn", 0f);
    }
#if UNITY_EDITOR
    /// <summary>Editor checks: when set, the auto-dig saves film frames at fixed story beats into this folder.</summary>
    public static string DebugCaptureFolder;
    public static void DebugCapture(string name)
    {
        var camera = film != null && film.enabled ? film : player;
        if (string.IsNullOrEmpty(DebugCaptureFolder) || camera == null) return;
        var rt = new RenderTexture(640, 292, 24); var old = camera.targetTexture; camera.targetTexture = rt; camera.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(640, 292, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 640, 292), 0, 0); tex.Apply();
        // the film bars and caption are drawn by the UI, so add the bars here for an honest frame
        int bar = Mathf.RoundToInt(292 * .12f * Letterbox); var black = new Color[640 * bar]; for (int i = 0; i < black.Length; i++) black[i] = Color.black;
        if (bar > 0) { tex.SetPixels(0, 0, 640, bar, black); tex.SetPixels(0, 292 - bar, 640, bar, black); tex.Apply(); }
        System.IO.Directory.CreateDirectory(DebugCaptureFolder);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(DebugCaptureFolder, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = prev; camera.targetTexture = old; Object.Destroy(tex); Object.Destroy(rt);
    }
#endif
    /// <summary>Soil above this height is gone; the finished cavern below it is still hidden under the soil plane.</summary>
    public static void Reveal(bool on, float y)
    {
        Shader.SetGlobalFloat("_ForestRevealOn", on ? 1f : 0f);
        Shader.SetGlobalFloat("_ForestRevealY", y);
    }
}
