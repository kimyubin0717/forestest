using System;
using System.Linq;
using UnityEngine;

public static class ForestVillageStory
{
    public static string Owner(string id)=>ForestScenario.QuestText(id)?.owner??"";
    public static bool AssignedTo(string id,ForestNpc npc)=>npc!=null&&Owner(id)!=""&&npc.displayName.Contains(Owner(id));
    public static string Prerequisite(string id)
    {
        switch(id){case "Q002":return "Q001";case "Q003":return "Q002";case "Q004":return "Q003";case "A101":return "Q002";case "A102":return "A101";case "A103":return "A102";case "A104":return "A103";case "A105":return "A104";case "B201":return "Q004";case "B202":return "B201";case "B203":return "B202";case "B204":return "B203";case "B205":return "B204";case "B206":return "B205";case "S301":case "S302":case "S303":return "Q002";default:return "";}
    }
    public static string[] RecordDiscussion(ForestNpc npc,ForestGameSession game)
    {
        if(npc==null)return new string[0];
        var name=ForestScenario.Text.residents.FirstOrDefault(r=>npc.displayName.Contains(r.name))?.name;
        if(name=="도리"&&game!=null&&(game.story==null||game.story.Step==0)&&!(game.quests!=null&&game.quests.Get("S301").completed))return new string[0];
        if(name=="루비")return ForestScenario.Text.afterB.TakeWhile(l=>!l.StartsWith("하늘:",StringComparison.Ordinal)).ToArray();
        return name==null?new string[0]:ForestScenario.Speaker(ForestScenario.Text.afterB,name);
    }
    public static string[] Dialogue(ForestQuestProgress progress,ForestNpc npc)
    {
        if(progress==null||npc==null)return npc!=null?npc.lines:new string[0];
        var game=progress.game;
        if(npc.displayName.Contains("로빈")&&progress.Has("woodsale")&&!progress.Get("Q002").completed)
            return ForestScenario.QuestText("Q002").groups.First(g=>g.label.Contains("첫 판매")).lines;
        var candidates=ForestScenario.Text.quests.Where(b=>progress.AvailableTo(b.id,npc)).ToArray();
        var beat=candidates.FirstOrDefault(b=>progress.Get(b.id).accepted&&progress.CanComplete(b.id))??candidates.FirstOrDefault(b=>progress.Get(b.id).accepted)??candidates.FirstOrDefault();
        if(beat!=null)
        {
            if (ForestQuestProgress.IsDaily(beat.id))
                return new[] { $"오늘의 부탁이에요. {progress.Hint(beat.id)} · 보상 {progress.Reward(beat.id)}" };
            if(progress.Get(beat.id).accepted&&progress.CanComplete(beat.id))return new[]{"준비가 끝났군요. 생활 과제에서 완료 확인을 눌러 주세요."};
            if(beat.id=="Q003"&&progress.Has("plant")&&progress.Has("water")&&!progress.CanComplete("Q003"))
                return beat.groups.Where(g=>g.label=="성장 중").SelectMany(g=>g.lines).ToArray();
            if(beat.id=="Q002"&&progress.CanComplete("Q002")&&!progress.Get("Q002").accepted)
                return beat.groups.First(g=>g.label.Contains("이미 판매")).lines;
            if(progress.Get(beat.id).accepted)return (beat.Waiting.Length>0?beat.Waiting:new[]{progress.Hint(beat.id)}).Concat(new[]{"생활 과제에서 진행과 완료를 확인할 수 있어요."}).ToArray();
            return beat.Offer;
        }
        var resident=ForestScenario.Text.residents.FirstOrDefault(r=>npc.displayName.Contains(r.name));
        if(resident==null)return npc.lines;
        var greeting=game!=null&&game.expedition!=null&&game.expedition.EndingASeen?ForestScenario.Speaker(ForestScenario.Text.afterA,resident.name):new string[0];
        if(greeting.Length>0)return greeting;
        string[] moment=null;
        if(game!=null&&game.wallet!=null&&game.wallet.TotalRepaid>0)moment=resident.repaid;
        var expedition=game!=null?game.expedition:null;
        float depth=Mathf.Max(progress.MaxDepth,expedition!=null&&expedition.mine!=null?expedition.mine.MaxDepth:0);
        bool deep=depth>=12;
        // These lines compare specific evidence, not just how far the player walked.
        if(resident.name=="루비")deep=deep&&expedition!=null&&expedition.Found[0]&&expedition.Found[1]&&expedition.Read[0]&&expedition.Read[1];
        if(resident.name=="단")deep=deep&&expedition!=null&&expedition.Found[0];
        if(deep&&resident.deep!=null)moment=resident.deep;
        bool upgrade=game!=null&&(game.HasTool(5)||game.HasTool(6)||game.HasTool(7));
        if(resident.name=="하늘"||resident.name=="단")upgrade=game!=null&&game.HasTool(6);
        if(moment==null&&upgrade)moment=resident.upgrade;
        if(moment==null&&progress.Has("woodsale"))moment=resident.firstWork;
        return moment!=null&&moment.Length>0?moment:resident.lines;
    }
    public static string Marker(ForestGameSession game,ForestNpc npc)
    {
        if(game==null||npc==null)return "";bool available=false;
        if(game.story!=null&&game.story.Current!=null&&game.story.Current.resident==npc){if(game.story.Ready)return "?";available=!game.story.Accepted;}
        if(game.quests!=null)foreach(var id in ForestQuestProgress.Ids)
        {
            if(!game.quests.AvailableTo(id,npc))continue;var q=game.quests.Get(id);
            if(q.accepted&&game.quests.CanComplete(id))return "?";if(!q.accepted)available=true;
        }
        return available?"!":"";
    }
}
