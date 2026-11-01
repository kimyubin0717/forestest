using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>A world sign and a close-range reading aid. Reading never consumes a tool key.</summary>
[ExecuteAlways]
public sealed class ForestDirectionSign : MonoBehaviour
{
    [Serializable]
    public sealed class Route
    {
        public string destination;
        public string purpose;
        public Vector3 nextWaypoint;
        public Vector3 destinationPosition;
        public float routeDistance;
        public Color color = Color.white;
        public string Label { get { return destination + "  " + Mathf.RoundToInt(routeDistance) + "m"; } }
    }

    [Header("표지판 표시 내용")]
    public string readingTitle = "갈림길 안내";
    public Route[] routes = new Route[0];
    [Header("드래그 연결 — 표지판 글자와 게임")]
    [Tooltip("이 표지판의 각 글자 자식에 있는 TextMesh를 넣으세요.")]
    public TextMesh[] labels = new TextMesh[0];
    [Tooltip("Project/Assets/Game/Materials/DirectionSignText 재질을 넣으세요.")]
    public Material textMaterialTemplate;
    public float readingHeight = 1.7f;
    public float readingDistance = 5f;
    [Tooltip("Hierarchy/Game Systems의 ForestGameSession을 넣으세요.")]
    public ForestGameSession game;

    private static readonly List<ForestDirectionSign> enabledSigns = new List<ForestDirectionSign>();
    private static Font koreanFont;
    private static bool creatingFont;
    private static Material worldTextMaterial;
    private static Material worldTextTemplate;
    private GUIStyle headingStyle, lineStyle, detailStyle;

    public string ReadingTitle { get { return readingTitle; } }
    public string[] ReadingLines
    {
        get
        {
            var lines = new string[routes.Length];
            for (int i = 0; i < routes.Length; i++) lines[i] = routes[i].Label + "  ·  " + routes[i].purpose;
            return lines;
        }
    }
    public Vector3 ReadingPoint { get { return transform.position + Vector3.up * readingHeight; } }

    private static Font KoreanFont
    {
        get
        {
            if (koreanFont == null || koreanFont.material == null)
            {
                if (creatingFont) return null;
                creatingFont = true;
                try
                {
                    koreanFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 72);
                    if (koreanFont != null)
                    {
                        koreanFont.hideFlags = HideFlags.HideAndDontSave;
                        koreanFont.RequestCharactersInTexture("가", 72, FontStyle.Bold);
                    }
                }
                finally { creatingFont = false; }
            }
            return koreanFont;
        }
    }

    private void OnEnable()
    {
        if (!enabledSigns.Contains(this)) enabledSigns.Add(this);
        BindFonts();
        Font.textureRebuilt += FontRebuilt;
        RenderPipelineManager.beginCameraRendering += BeforeCameraRender;
    }

    private void OnDisable()
    {
        enabledSigns.Remove(this);
        Font.textureRebuilt -= FontRebuilt;
        RenderPipelineManager.beginCameraRendering -= BeforeCameraRender;
    }
    // TextMesh can restore Font.material after a glyph/mesh rebuild. Reapply the
    // depth-tested world material immediately before rendering each camera.
    private void BeforeCameraRender(ScriptableRenderContext context, Camera camera) { MaintainWorldMaterials(); }
    private void LateUpdate() { MaintainWorldMaterials(); }
    private void MaintainWorldMaterials()
    {
#if UNITY_EDITOR
        if (UnityEditor.BuildPipeline.isBuildingPlayer || UnityEditor.EditorApplication.isCompiling) return;
#endif
        if (labels == null) return;
        var font = KoreanFont;
        if (font != null)
            foreach (var label in labels)
                if (label != null && label.font != font) { BindFonts(); break; }
        var material = WorldTextMaterial(font);
        foreach(var label in labels)
        {
            if(label == null) continue;
            var renderer = label.GetComponent<Renderer>();
            if (renderer == null) continue;
            renderer.enabled = material != null;
            if (material == null) continue;
            if(renderer.sharedMaterial != material) renderer.sharedMaterial = material;
        }
    }

    private void FontRebuilt(Font rebuilt)
    {
        if (rebuilt != koreanFont || labels == null) return;
        var material = WorldTextMaterial(rebuilt);
        if (material == null) return;
        foreach (var label in labels)
            if (label != null) label.GetComponent<Renderer>().sharedMaterial = material;
    }

    private Material WorldTextMaterial(Font font)
    {
        if (textMaterialTemplate == null || font == null) return null;
        var fontMaterial = font.material;
        if (fontMaterial == null || fontMaterial.mainTexture == null) return null;
        if (worldTextMaterial == null || worldTextTemplate != textMaterialTemplate)
        {
            worldTextTemplate = textMaterialTemplate;
            worldTextMaterial = new Material(textMaterialTemplate);
            worldTextMaterial.name = "Runtime Korean Sign Text";
            worldTextMaterial.hideFlags = HideFlags.HideAndDontSave;
        }
        worldTextMaterial.SetTexture("_MainTex", fontMaterial.mainTexture);
        return worldTextMaterial;
    }

    /// <summary>Runtime binding recreates the OS font after scene loads, including player builds.</summary>
    public void BindFonts()
    {
        if (labels == null) return;
        var font = KoreanFont;
        if (font == null || font.material == null) return;
        foreach (var label in labels)
        {
            if (label == null) continue;
            font.RequestCharactersInTexture(label.text, 72, FontStyle.Bold);
            label.font = font;
            label.fontSize = 72;
            label.fontStyle = FontStyle.Bold;
            var material = WorldTextMaterial(font);
            var renderer = label.GetComponent<Renderer>();
            if (renderer == null) continue;
            renderer.enabled = material != null;
            if (material != null) renderer.sharedMaterial = material;
        }
    }

    public static ForestDirectionSign FindReadable(Camera camera, float maxDistance = 5f)
    {
        if (camera == null) return null;
        ForestDirectionSign best = null;
        float bestScore = float.MinValue;
        foreach (var sign in enabledSigns)
        {
            if (sign == null || !sign.isActiveAndEnabled) continue;
            Vector3 toSign = sign.ReadingPoint - camera.transform.position;
            float distance = toSign.magnitude;
            if (distance < .1f || distance > Mathf.Min(maxDistance, sign.readingDistance)) continue;
            float facing = Vector3.Dot(camera.transform.forward, toSign / distance);
            if (facing < .68f) continue;
            RaycastHit obstruction;
            if (Physics.Raycast(camera.transform.position, toSign / distance, out obstruction,
                Mathf.Max(0, distance - .15f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !obstruction.collider.transform.IsChildOf(sign.transform)) continue;
            float score = facing * 5f - distance * .15f;
            if (score > bestScore) { bestScore = score; best = sign; }
        }
        return best;
    }

    private void OnGUI()
    {
        if (!Application.isPlaying || game == null || !game.IsPlaying || game.tool == null) return;
        if (FindReadable(game.tool.viewCamera, readingDistance) != this) return;
        if (headingStyle == null)
        {
            headingStyle = new GUIStyle { font = KoreanFont, fontSize = 19, alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(.96f, .84f, .56f) } };
            lineStyle = new GUIStyle { font = KoreanFont, fontSize = 15, alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(.95f, .96f, .91f) } };
            detailStyle = new GUIStyle { font = KoreanFont, fontSize = 12, alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(.75f, .82f, .74f) } };
        }
        var oldMatrix = GUI.matrix;
        var oldColor = GUI.color;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
            new Vector3(Screen.width / 960f, Screen.height / 540f, 1));
        float height = 59f + routes.Length * 45f;
        GUI.color = new Color(.035f, .075f, .05f, .94f);
        GUI.DrawTexture(new Rect(18, 102, 307, height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(34, 109, 275, 30), readingTitle, headingStyle);
        for (int i = 0; i < routes.Length; i++)
        {
            float y = 144 + i * 45;
            GUI.color = routes[i].color;
            GUI.DrawTexture(new Rect(34, y + 4, 4, 28), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(46, y - 2, 266, 23), routes[i].Label, lineStyle);
            GUI.Label(new Rect(46, y + 18, 266, 18), routes[i].purpose, detailStyle);
        }
        GUI.Label(new Rect(34, 102 + height - 23, 276, 18), "화살표와 흙길을 따라 이동하세요", detailStyle);
        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
    }
}
