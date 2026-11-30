using UnityEngine;

public sealed class ForestNpcLabel : MonoBehaviour
{
    private Font labelFont;
    private void Start()
    {
        var label = GetComponent<TextMesh>();
        if (label == null) return;
        labelFont = Resources.Load<Font>("Fonts/NanumGothic-Regular");
        label.font = labelFont;
        // 벽 너머로 이름표가 비치지 않도록 깊이 검사 재질을 쓴다(ForestDepthTestedText).
        var depth = GetComponent<ForestDepthTestedText>() ?? gameObject.AddComponent<ForestDepthTestedText>();
        depth.Apply();
    }
    private void LateUpdate()
    {
        var camera = Camera.main;
        if (camera != null) transform.rotation = camera.transform.rotation;
    }
}
