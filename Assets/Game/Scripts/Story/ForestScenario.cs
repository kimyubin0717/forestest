using System;
using System.Linq;
using UnityEngine;

// Text-only scenario data keeps authored residents, save IDs and world assets intact.
public static class ForestScenario
{
    [Serializable] public sealed class Group { public string label; public string[] lines; }
    [Serializable] public sealed class Choice { public string label; public string[] lines; }
    [Serializable] public sealed class Quest
    {
        public string id,title,owner; public Group[] groups; public Choice[] choices;
        public string[] Offer => groups.Length==0?new string[0]:groups[0].lines;
        public string[] Thanks => groups.Where(g=>g.label.Contains("보고")||g.label.Contains("전달 후")||g.label.Contains("다음 연결")).SelectMany(g=>g.lines).ToArray();
        public string[] Waiting => groups.Where(g=>g.label.Contains("진행 중")||g.label.Contains("성장 중")||g.label.Contains("아직 읽지")||g.label=="waiting").SelectMany(g=>g.lines).ToArray();
    }
    [Serializable] public sealed class Resident { public string name;public string[] lines,firstWork,upgrade,deep,repaid; }
    [Serializable] public sealed class Record { public string title,body; }
    [Serializable] public sealed class Script
    {
        public Quest[] quests,festival;public Resident[] residents;public Record[] records;
        public string[] prologue,feast,endingB,afterA,afterB;
    }
    private static Script script;
    public static Script Text
    {
        get
        {
            if(script!=null)return script;
            var asset=Resources.Load<TextAsset>("Story/ForestScenario");
            if(asset==null)throw new InvalidOperationException("Forest scenario text missing");
            script=JsonUtility.FromJson<Script>(asset.text);
            if(script.quests.Length!=18||script.festival.Length!=3||script.residents.Length!=14||script.records.Length!=4||script.quests.Select(q=>q.id).Distinct().Count()!=18)
                throw new InvalidOperationException("Invalid forest scenario");
            return script;
        }
    }
    public static string FirstSpeech(string[] lines)=>lines.FirstOrDefault(l=>!l.StartsWith("플레이어:")&&!l.StartsWith("["));
    public static Quest QuestText(string id)=>Text.quests.FirstOrDefault(q=>q.id==id);
    public static string[] Speaker(string[] lines,string name)=>lines.Where(l=>l.StartsWith(name+":" ,StringComparison.Ordinal)).ToArray();
    public static void Apply(ForestGameSession game)
    {
        if(game.story!=null)for(int i=0;i<Mathf.Min(3,game.story.chapters.Length);i++)
        {
            var c=game.story.chapters[i];var t=Text.festival[i];c.title=t.title;
            c.request=FirstSpeech(t.Offer)??t.title;
            c.thanks=FirstSpeech(t.Thanks)??t.title;
        }
        if(game.expedition!=null){game.expedition.titles=Text.records.Select(r=>r.title).ToArray();game.expedition.bodies=Text.records.Select(r=>r.body).ToArray();game.expedition.bodies[3]=string.Join("\n\n",QuestText("B206").Offer)+"\n\n"+game.expedition.bodies[3];}
    }
}