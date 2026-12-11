using UnityEngine;

public sealed class ForestRecord : MonoBehaviour
{
    public ForestExpedition expedition;
    public int index;
    public string Prompt => index == 3 ? "바닥의 일지 읽기 · E" :
        index < 0 ? "E · 빚 장부 열기" : "E · " + expedition.titles[index] + " 읽기";
    public bool InRange(ForestGameSession game) => game != null && game.tool != null && game.tool.viewCamera != null &&
        Vector3.Distance(game.tool.viewCamera.transform.position, transform.position) < 4;
    public static ForestRecord Focused(ForestGameSession game)
    {
        if (game == null || game.tool == null || game.tool.viewCamera == null) return null;
        var camera = game.tool.viewCamera.transform;
        if (!Physics.Raycast(camera.position, camera.forward, out var hit, 3.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
        var record = hit.collider.GetComponentInParent<ForestRecord>();
        return record != null && record.expedition.game == game ? record : null;
    }
    public void Interact()
    {
        if (index < 0) expedition.OpenLedger(this);
        else expedition.OpenRecord(index, true);
    }
}
