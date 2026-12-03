using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestStoryQuests : MonoBehaviour
{
    [Serializable] public sealed class Chapter
    {
        public string title,id;
        public ForestNpc resident;
        public ForestWorkZone destination;
        public ForestResource item;
        [Min(1)] public int amount = 3;
        [TextArea(2,5)] public string request, thanks;
    }
    public ForestGameSession game;
    public Chapter[] chapters = new Chapter[0];
    public int Step { get; private set; }
    public bool Accepted { get; private set; }
    public bool Complete => Step == chapters.Length;
    public Chapter Current => Step >= 0 && Step < chapters.Length ? chapters[Step] : null;
    public string[] CaptureIds()=>System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(chapters,(c,i)=>string.IsNullOrEmpty(c.id)?"SPRING_"+(i+1).ToString("000"):c.id));
    public bool MatchesIds(string[] ids)=>ids==null||System.Linq.Enumerable.SequenceEqual(ids,CaptureIds());
    public void ResetStory()
    {
        Step = 0; Accepted = false;
        game.GrantTool(0); game.GrantTool(1); game.GrantTool(2); game.inventory.SelectSlot(0);
    }
    public bool ValidState(int step, bool accepted) => step >= 0 && step <= chapters.Length && (!accepted || step < chapters.Length);
    public void Restore(int step, bool accepted)
    {
        if (!ValidState(step, accepted)) throw new ArgumentException("Invalid quest state");
        Step = step; Accepted = accepted;
    }
    public bool CanAct(ForestNpc npc) => game != null && Current != null && Current.resident == npc &&
        npc != null && npc.CanInteract(game) && game.State == ForestGameSession.ScreenState.Dialogue && game.ActiveNpc == npc;
    public bool Ready => Accepted && Current != null && game.resources != null && game.resources.Count(Current.item) >= Current.amount;
    public bool Act(ForestNpc npc)
    {
        if (!CanAct(npc)) return false;
        game.MarkCurrentDialogue();
        if (!Accepted) { Accepted = true; game.quests?.TrackFestival(); game.Notify(Current.title + " · 퀘스트 수락"); var fresh=game.quests!=null?game.quests.Unheard(ForestScenario.Text.festival[Step].Offer):ForestScenario.Text.festival[Step].Offer;if(fresh.Length>0)game.narrative?.Show(Current.title,fresh);else game.Resume(); return true; }
        if (!Ready || !game.resources.Remove(Current.item, Current.amount)) return false;
        string thanks = Current.thanks;int delivered=Step;
        Step++; Accepted = false;
        game.Notify(thanks);
        var text=ForestScenario.Text.festival[delivered];
        var lines=text.Thanks;
        if(Complete)lines=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(lines,ForestScenario.Text.feast));
        game.narrative?.Show(Complete?"함께 만드는 식탁":text.title,lines);

        return true;
    }
    public string Dialogue(ForestNpc npc)
    {
        if (Complete) return "당신이 가져온 목재와 돌, 싱싱한 채소로 봄 축제 준비가 끝났어요. 이제 이 마을은 당신의 집이기도 해요!";
        if (Current.resident == npc)
            return Accepted ? (Ready ? "모두 모아 왔군요! 아래 ‘아이템 전달’을 눌러 주세요." : ((ForestScenario.Text.festival[Step].Waiting.Length>0)?(ForestScenario.FirstSpeech(ForestScenario.Text.festival[Step].Waiting)??Current.request):Current.request) + "\n가방: " + game.resources.Count(Current.item) + " / " + Current.amount + "개") : Current.request;
        for (int i=0;i<Step;i++) if (chapters[i].resident == npc) return chapters[i].thanks;
        return "봄 축제를 함께 준비해 주실래요? 먼저 " + Current.resident.displayName + "에게 가 보세요.";
    }
    public string Objective
    {
        get
        {
            if (Complete) return "봄 축제 준비 완료 · 마을의 새로운 이웃";
            if (Current == null) return "주민과 이야기해 보세요";
            if (!Accepted) return Current.resident.displayName + "와 대화 · 퀘스트 수락";
            int have=game.resources.Count(Current.item);
            return Ready ? Current.resident.displayName + "에게 돌아가 아이템 전달" :
                Current.destination.displayName + " · " + ForestResourceInventory.Name(Current.item) + " " + have + "/" + Current.amount;
        }
    }
}
