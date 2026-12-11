using UnityEngine;

/// <summary>
/// Secret-room earthquake state and caption (drawn by ForestGameUI).
/// Also owns the temporary film camera so the player's own camera and pose stay untouched.
/// </summary>
public static class ForestMineCinematic
{
    public const float FarClip = 44f;
    public static bool Active { get; private set; }
    public static bool SkipRequested { get; private set; }
    public static void RequestSkip(){if(Active)SkipRequested=true;}
    public static float Letterbox, Black, White, CaptionAlpha;
    public static string Caption = "";
    private static Camera film, player;
    private static readonly System.Collections.Generic.List<Renderer> concealed = new System.Collections.Generic.List<Renderer>();
    private static Vector3 quakePosition; private static Quaternion quakeRotation;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Active = false; Letterbox = Black = White = CaptionAlpha = 0; Caption = ""; film = player = null; concealed.Clear(); }

    public static Camera Begin(Camera playerCamera)
    {
        End();
        Active = true; SkipRequested=false; Letterbox=1; player = playerCamera;
        var go = new GameObject("Auto-dig film camera");
        film = go.AddComponent<Camera>();
        if (player != null) { film.CopyFrom(player); go.transform.SetPositionAndRotation(player.transform.position, player.transform.rotation); }
        film.depth = (player != null ? player.depth : 0) + 10;
        quakePosition = go.transform.position; quakeRotation = go.transform.rotation;
        // The quake uses a copy of the driver camera, with the same lens and clipping range.
        film.enabled = false;
        return film;
    }
    public static void Shake(float elapsed)
    {
        if (film == null) return;
        float strength = SkipRequested || ForestAccessibility.ReducedMotion ? 0 : Mathf.Clamp01(elapsed / .35f) * (.15f + .85f * Mathf.Exp(-elapsed * .25f));
        film.transform.SetPositionAndRotation(quakePosition + quakeRotation * new Vector3(Mathf.Sin(elapsed * 31f) * .035f, Mathf.Sin(elapsed * 43f) * .025f, 0) * strength,
            quakeRotation * Quaternion.Euler(Mathf.Sin(elapsed * 25f) * .65f * strength, 0, Mathf.Sin(elapsed * 33f) * .55f * strength));
    }
    public static void ShowFilm()
    {
        if (film == null) return;
        if (player != null) player.enabled = false;
        film.enabled = true;
    }
    public static void HideVehicleDuringReveal(ForestVehicle vehicle)
    {
        if (vehicle == null) return;
        foreach (var renderer in vehicle.GetComponentsInChildren<Renderer>(false))
        {
            if (!renderer.enabled || renderer.forceRenderingOff) continue;
            renderer.forceRenderingOff = true;
            concealed.Add(renderer);
        }
    }

    private static void RestoreVehicleRenderers()
    {
        foreach (var renderer in concealed) if (renderer != null) renderer.forceRenderingOff = false;
        concealed.Clear();
    }

    /// <summary>Back to the player's camera while the bars and the fade are still on screen.</summary>
    public static void ReturnToPlayer()
    {
        RestoreVehicleRenderers();
        if (player != null) player.enabled = true;
        if (film != null) Object.Destroy(film.gameObject);
        film = null;
        Shader.SetGlobalFloat("_ForestRevealOn", 0f);
    }
    public static void End()
    {
        RestoreVehicleRenderers();
        if (player != null) player.enabled = true;
        if (film != null) Object.Destroy(film.gameObject);
        film = null; player = null; Active = false; SkipRequested=false; Letterbox = Black = White = CaptionAlpha = 0; Caption = "";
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
