using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 3D TextMesh의 글꼴 기본 재질(GUI/Text Shader)은 깊이 검사를 하지 않아 벽·문을 뚫고 작은 점처럼 보인다.
/// 글꼴별로 Forest/WorldSignText(ZTest LEqual) 재질을 한 번 만들어 쓰고, TextMesh가 기본 재질로 되돌리면 다시 적용한다.
/// 씬이 로드될 때 전용 처리가 없는 TextMesh(농장 표지판 등)에 자동으로 붙는다. 표지판(ForestDirectionSign)은 자체 재질을 쓴다.
/// </summary>
[DisallowMultipleComponent]
public sealed class ForestDepthTestedText : MonoBehaviour
{
    private static readonly Dictionary<Font, Material> materials = new Dictionary<Font, Material>();
    private TextMesh text;
    private MeshRenderer meshRenderer;

    public static Material For(Font font)
    {
        if (font == null || font.material == null) return null;
        if (!materials.TryGetValue(font, out var material) || material == null)
        {
            // 표지판과 같은 깊이 검사 글씨 셰이더(ZTest LEqual). GUI/Text Shader의 ZTest는 전역 값이라 재질로 바꿀 수 없다.
            var shader = Shader.Find("Forest/WorldSignText");
            if (shader == null) return null;
            material = new Material(shader) { name = font.name + " (depth tested)", hideFlags = HideFlags.HideAndDontSave };
            materials[font] = material;
        }
        if (material.mainTexture != font.material.mainTexture) material.mainTexture = font.material.mainTexture;
        return material;
    }

    private void Awake() { text = GetComponent<TextMesh>(); meshRenderer = GetComponent<MeshRenderer>(); }
    private void LateUpdate() { Apply(); }
    public void Apply()
    {
        if (text == null || meshRenderer == null) return;
        var material = For(text.font);
        if (material != null && meshRenderer.sharedMaterial != material) meshRenderer.sharedMaterial = material;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        AttachAll();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { AttachAll(); }
    public static int AttachAll()
    {
        int added = 0;
        foreach (var label in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (label.GetComponentInParent<ForestDirectionSign>() != null || label.GetComponent<ForestDepthTestedText>() != null) continue;
            label.gameObject.AddComponent<ForestDepthTestedText>().Apply();
            added++;
        }
        return added;
    }
}
