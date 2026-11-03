using UnityEngine;

public sealed class ForestNpcLabel : MonoBehaviour
{
    private Font labelFont;
    private void Start()
    {
        var label = GetComponent<TextMesh>();
        if (label == null) return;
        labelFont = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 48);
        label.font = labelFont; GetComponent<MeshRenderer>().sharedMaterial = labelFont.material;
    }
    private void LateUpdate()
    {
        var camera = Camera.main;
        if (camera != null) transform.rotation = camera.transform.rotation;
    }
    private void OnDestroy() { if (labelFont != null) Destroy(labelFont); }
}
