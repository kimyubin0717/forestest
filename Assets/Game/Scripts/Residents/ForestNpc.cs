using UnityEngine;

/// <summary>가까이서 바라보고 E로 대화. 주민은 대화와 퀘스트를 담당합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestNpc : MonoBehaviour
{
    public string displayName = "숲지기 나루";
    [TextArea(2, 5)] public string[] lines = {
        "어서 와요! 저는 이 숲을 돌보는 나루예요. 나무와 광석에서 얻은 수확물은 집 옆 상인에게 팔 수 있어요.",
        "시세는 매일 자정에 바뀌어요. 날짜와 시간을 보면서 수확물을 팔 날을 정해 보세요.",
        "광장 분수대나 집 침대에서 진행을 저장할 수 있어요. Esc 메뉴와 시작 화면에서 마지막 저장 시점으로 돌아올 수 있어요."
    };
    [HideInInspector] public bool checkpoint;
    public Transform respawnPoint;
    public float interactionDistance = 3.5f;
    public string[] DialogueLines(ForestGameSession game)=>game!=null&&game.DiscussingRecord&&game.ActiveNpc==this?ForestVillageStory.RecordDiscussion(this,game):game!=null&&game.quests!=null?ForestVillageStory.Dialogue(game.quests,this):lines;
    public bool CanInteract(ForestGameSession game) => isActiveAndEnabled && game != null && game.player != null &&
        Vector3.Distance(game.player.transform.position, transform.position) <= interactionDistance + .6f;
    public static ForestNpc Focused(ForestGameSession game)
    {
        if (game == null || game.tool == null || game.tool.viewCamera == null) return null;
        var camera = game.tool.viewCamera.transform;
        if (!Physics.Raycast(camera.position, camera.forward, out RaycastHit hit, 3.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
        var npc = hit.collider.GetComponentInParent<ForestNpc>();
        return npc != null && npc.CanInteract(game) ? npc : null;
    }
}
