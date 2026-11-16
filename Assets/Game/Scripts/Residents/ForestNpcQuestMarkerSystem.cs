using UnityEngine;

// Owns NPC marker discovery; the map can be disabled or removed independently.
public sealed class ForestNpcQuestMarkerSystem : MonoBehaviour
{
    public ForestGameUI ui;
    private float nextRefresh;
    private void Update()
    {
        if(Time.unscaledTime<nextRefresh)return;
        nextRefresh=Time.unscaledTime+1;EnsureMarkers();
    }
    public void EnsureMarkers()
    {
        if(ui==null||ui.game==null||(!ui.game.IsPlaying&&ui.game.State!=ForestGameSession.ScreenState.Dialogue))return;
        if(Resources.Load<GameObject>("QuestMarkers/Available")==null||Resources.Load<GameObject>("QuestMarkers/Ready")==null)return;
        foreach(var npc in FindObjectsByType<ForestNpc>(FindObjectsSortMode.None))
        {
            if(npc.gameObject.scene!=ui.game.gameObject.scene||npc.GetComponentInChildren<ForestNpcQuestMarker>(true)!=null)continue;
            var root=new GameObject("Floating quest model");root.transform.SetParent(npc.transform,false);
            root.AddComponent<ForestNpcQuestMarker>().Initialize(npc,ui);
        }
    }
}
