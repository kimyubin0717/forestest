using System;
using System.Linq;
using UnityEngine;

// Independent ID-based tasks coexist with the original three festival deliveries.
public sealed class ForestQuestProgress : MonoBehaviour
{
    public static readonly string[] Ids={"Q001","Q002","Q003","Q004","A101","A102","A103","A104","A105","B201","B202","B203","B204","B205","B206","S301","S302","S303"};
    public static readonly string[] Titles={"\ube48\uc9d1\uc5d0 \ucf1c\uc9c4 \ubd88","\ucc98\uc74c \ubc88 \ub3c8","물을 주고 기다리는 밭","\ubc14\ub78c\uc774 \uc62c\ub77c\uc624\ub294 \uc785\uad6c","\uc624\ub298 \ubc88 \ub3c8\uc758 \uc790\ub9ac","\uc232\uc774 \uc26c\ub294 \ub3d9\uc548","\uc808\ubc18\uc774 \ube44\uc5b4 \uc788\ub294 \uc7a5\ubd80","\uac1a\uc740 \ub4a4\uc5d0 \ub0a8\ub294 \uac83","\ub0b4 \uc774\ub984\uc73c\ub85c \ub0a8\ub294 \uc790\ub9ac","\ub3cc\uc544\uc624\ub294 \ucabd\uc744 \uac00\ub9ac\ud0a8 \ud45c\uc2dd","\ud759 \uc18d\uc758 \ubc18\ub4ef\ud55c \ubaa8\uc11c\ub9ac","\uac19\uc740 \ubd04\uc744 \uc801\uc740 \ub450 \uc7a5","\ub0b4\ub824\uac08 \uae38\uacfc \ub3cc\uc544\uc62c \ud3ed","\uc9c0\ub3c4\uc5d0\uc11c \ube44\uc5b4 \uc788\ub358 \ubc29","\ub9c8\uc9c0\ub9c9 \ud398\uc774\uc9c0\uc758 \uc8fc\uc5b4","\ub2a6\uac8c \uc628 \uc0ac\ub78c\uc758 \uc758\uc790","\uc870\uae08 \ub354 \ub053\uc778 \uc218\ud504","\ub3cc\uc544\uc624\ub294 \uae38\uc758 \uc791\uc740 \ube5b"};
    private static readonly string[] Events={"leader","ledger","equip","woodwork","woodcollected","woodsale","till","plant","water","grown","harvest","mineenter","depth10","return","settle","room","truth","controlsPrompt","controlsViewed"};
    [Serializable] public sealed class Entry { public string id; public bool accepted,completed; public int day; }
    [Serializable] public sealed class State
    {public string[] heardLines; public string trackedId;public int events;public float maxDepth;public bool inMine;public string plantedPlot;public Entry[] quests=Ids.Select(id=>new Entry{id=id}).ToArray();}
    public ForestGameSession game;
    private State state=new State();
    public State Capture()=>JsonUtility.FromJson<State>(JsonUtility.ToJson(state));
    public static bool Valid(State s)=>s==null||((s.heardLines==null||s.heardLines.Length<=2048&&s.heardLines.All(l=>l!=null&&l.Length<=4096))&&(string.IsNullOrEmpty(s.trackedId)||s.trackedId=="festival"||Ids.Contains(s.trackedId))&&(s.plantedPlot==null||s.plantedPlot.Length<=1024)&&s.events>=0&&s.events<(1<<Events.Length)&&ForestVoxelField.Finite(s.maxDepth)&&s.maxDepth>=0&&s.maxDepth<=1000&&s.quests!=null&&s.quests.Length==Ids.Length&&s.quests.All(q=>q!=null&&Ids.Contains(q.id)&&q.day>=0&&(q.day==0||IsDaily(q.id))&&(!q.completed||q.accepted))&&s.quests.Select(q=>q.id).Distinct().Count()==Ids.Length);
    public void Restore(State s)
    {
        if(!Valid(s))throw new ArgumentException("Invalid task state");state=s==null?new State():JsonUtility.FromJson<State>(JsonUtility.ToJson(s));
        foreach (var task in state.quests)
            if (IsDaily(task.id) && task.day == 0 && task.accepted) task.day = Day;
        DailyReceiptAt = float.NegativeInfinity;
        if(s==null&&game!=null&&game.expedition!=null)state.maxDepth=game.expedition.mine.MaxDepth;
    }
#if UNITY_EDITOR
    public bool SkipForQa(string id){var q=Get(id);if(q==null||q.completed)return false;q.accepted=q.completed=true;return true;}
#endif
    public void ResetProgress()
    {
        state = new State();
        DailyReceiptAt = float.NegativeInfinity;
    }
    public void MarkDialogue(string line)
    {
        if (string.IsNullOrEmpty(line) || state.heardLines != null && state.heardLines.Contains(line)) return;
        state.heardLines = (state.heardLines ?? new string[0]).Concat(new[] { line }).Take(2048).ToArray();
    }
    public string[] Unheard(string[] lines) => (lines ?? new string[0]).Where(l => state.heardLines == null || !state.heardLines.Contains(l)).ToArray();
    public void EnsureWateringReward()
    {
        if (game != null && Get("Q002").completed && !game.HasTool(ForestPlayerInventory.WateringCan)) game.GrantTool(ForestPlayerInventory.WateringCan);
    }
    public void Record(string name){int i=Array.IndexOf(Events,name);if(i>=0)state.events|=1<<i;}
    public bool Has(string name){int i=Array.IndexOf(Events,name);return i>=0&&(state.events&(1<<i))!=0;}
    public float MaxDepth => state.maxDepth;
    public bool NeedsControlsHelp => Has("controlsPrompt")&&!Has("controlsViewed");
    public static bool IsDaily(string id) => id == "S301" || id == "S302" || id == "S303";
    private int Day => game?.clock?.Day ?? 1;
    public float DailyReceiptAt { get; private set; } = float.NegativeInfinity;
    public const string DailyReceiptPrefix = "일일 과제 완료";

    public Entry Get(string id)
    {
        var task = state.quests.FirstOrDefault(q => q.id == id);
        if (task != null && IsDaily(id) && task.day != Day)
        {
            task.day = Day;
            task.accepted = task.completed = false;
        }
        return task;
    }

    public int DailyReward(string id)
    {
        int index = Array.IndexOf(Ids, id);
        var random = new System.Random(unchecked((game?.market?.DailySeed ?? 0) + Day * 397 + index * 101));
        if (id == "S301") return random.Next(500, 751);
        if (id == "S302") return random.Next(900, 1401);
        return random.Next(220, 361);
    }

    public string Reward(string id) => IsDaily(id) ? "$" + DailyReward(id).ToString("N0") :
        id == "Q002" ? "물뿌리개" : "이야기 진행";

    public string Description(string id)
    {
        if (IsDaily(id)) return ForestVillageStory.Owner(id) + "의 부탁 · 매일 자정에 갱신";
        var quest = ForestScenario.QuestText(id);
        string line = quest == null ? "" : ForestScenario.FirstSpeech(quest.Offer) ?? "";
        line = line.Substring(line.IndexOf(':') + 1).Trim().Trim('“', '”');
        int sentence = line.IndexOf(". ", StringComparison.Ordinal);
        return sentence < 0 ? line : line.Substring(0, sentence + 1);
    }

    private ForestResource? DeliveryItem(string id)
    {
        if (id == "S301") return ForestResource.Wood;
        if (id == "S303") return ForestResource.Stone;
        foreach (var stack in game.resources.slots)
            if (stack != null && stack.count > 0 && ForestFarmProgress.IsCrop(stack.item)) return stack.item;
        return null;
    }

    private bool ActDaily(Entry task)
    {
        if (!task.accepted)
        {
            task.accepted = true;
            state.trackedId = task.id;
            ForestSounds.Play(ForestSoundId.QuestAccept);
            return true;
        }

        var item = DeliveryItem(task.id);
        int reward = DailyReward(task.id);
        if (!item.HasValue || reward > int.MaxValue - game.Money || !game.resources.Remove(item.Value, 1))
            return false;

        game.wallet.CreditSale(reward);
        task.completed = true;
        DailyReceiptAt = Time.unscaledTime;
        game.Resume();
        game.NotifyImportant(DailyReceiptPrefix + " · $" + reward.ToString("N0"));
        ForestSounds.Play(ForestSoundId.QuestComplete);
        return true;
    }
    public bool AvailableTo(string id, ForestNpc npc) =>
        ForestVillageStory.AssignedTo(id, npc) && !Hidden(id) && !Get(id).completed;

    public bool Hidden(string id)
    {
        var task=Get(id);if(task==null)return true;if(task.accepted||task.completed)return false;
        if(id=="A104"&&game!=null&&game.Debt>0)return true;
        if(id=="Q004"&&Has("plant")&&Has("water"))return false;
        if(id=="S301"&&(game==null||game.story==null||game.story.Step<1)||id=="S302"&&(game==null||game.story==null||game.story.Step<3)||id=="S303"&&!Has("return"))return true;
        string previous=ForestVillageStory.Prerequisite(id);if(previous!=""&&!Get(previous).completed)return true;
        return id.StartsWith("B",StringComparison.Ordinal)&&state.maxDepth<2.5f&&!Has("room");
    }
    public void TrackFestival(){state.trackedId="festival";}
    private string TrackedTask
    {
        get
        {
            if(state.trackedId=="festival"&&game!=null&&game.story!=null&&game.story.Accepted&&!game.story.Complete)return "festival";
            var chosen=Get(state.trackedId);if(chosen!=null&&chosen.accepted&&!chosen.completed)return chosen.id;
            if(game!=null&&game.story!=null&&game.story.Accepted&&!game.story.Complete)return "festival";
            foreach (var id in Ids)
            {
                var task = Get(id);
                if (task.accepted && !task.completed) return id;
            }
            foreach(var id in Ids)if(!id.StartsWith("S")&&!Hidden(id)&&!Get(id).completed)return id;
            return "";
        }
    }
    public string TrackingTitle
    {
        get{var id=TrackedTask;if(id=="festival")return game.story.Current.title;return id==""?"마을 이야기":Titles[Array.IndexOf(Ids,id)];}
    }
    public string Objective
    {
        get
        {
            var id=TrackedTask;if(id=="festival")return game.story.Objective;
            if(id=="")return "이웃과 이야기하고 숲 생활을 이어가세요";
            if(id=="B206")return Hint(id);
            if(!Get(id).accepted)return ForestVillageStory.Owner(id)+"와 대화 · 과제 수락";
            if(CanComplete(id))return ForestVillageStory.Owner(id)+"에게 돌아가 완료 보고";
            return Hint(id)+"\n"+ForestVillageStory.Owner(id)+"의 부탁";
        }
    }
    public void StartCropCycle(string plot)
    {
        if(!Has("plant")){state.plantedPlot=plot;state.events&=~((1<<Array.IndexOf(Events,"grown"))|(1<<Array.IndexOf(Events,"harvest"))|(1<<Array.IndexOf(Events,"water")));}
        Record("plant");
    }
    public void CropEvent(string name,string plot){if(string.IsNullOrEmpty(state.plantedPlot)||state.plantedPlot==plot)Record(name);}
    public void ArriveRoom()
    {
        Record("room");var room=Get("B205");room.accepted=room.completed=true;
        var last=Get("B206");last.accepted=true;if(!last.completed)state.trackedId="B206";
    }
    public void CompleteEnding(string id){var q=Get(id);q.accepted=q.completed=true;Record(id=="A105"?"settle":"truth");}
    private void Update()
    {
        if(game==null||!game.IsPlaying||game.player==null)return;
        EnsureWateringReward();
        if(game.tool!=null&&game.tool.Equipped)Record("equip");
        bool inside=false;float depth=0;
        if(game.expedition!=null){inside=game.expedition.mine.Contains(game.player.transform.position);depth=game.expedition.mine.Depth;}
        foreach(var world in ForestVoxelWorld.For(game))if(world.Contains(game.player.transform.position))
        {inside=true;var p=world.transform.InverseTransformPoint(game.player.transform.position);depth=Mathf.Max(depth,world.DepthAt(game.player.transform.position));}
        if(inside){Record("mineenter");state.maxDepth=Mathf.Max(state.maxDepth,depth);if(state.maxDepth>=10)Record("depth10");}
        else if(state.inMine&&state.maxDepth>=3)Record("return");
        state.inMine=inside;
        if(game.expedition!=null&&!Has("room")&&game.expedition.records.Any(r=>r!=null&&r.index==3&&r.InRange(game)))
        {ArriveRoom();game.Notify(ForestScenario.QuestText("B205").groups.Last().lines[0]);}
    }
    public bool CanComplete(string id)
    {
        if(game==null)return false;
        switch(id)
        {
            case "Q001":return Has("leader")&&Has("ledger")&&Has("equip");
            case "Q002":return Has("woodwork")&&Has("woodcollected")&&Has("woodsale");
            case "Q003":return Has("water")&&Has("grown")&&Has("harvest");
            case "Q004":return Has("mineenter")&&state.maxDepth>=3&&Has("return");
            case "A101":return Has("ledger")&&game.wallet.IncomeTotal>0;
            case "A102":return game.wallet.IncomeKinds>=2;
            case "A103":return game.Debt==0||game.wallet.LedgerBaseline>0&&(long)game.wallet.TotalRepaid*2>=game.wallet.LedgerBaseline;
            case "A104":return game.Debt==0;
            case "A105":return game.expedition!=null&&game.expedition.EndingASeen;
            case "B201":return state.maxDepth>=6&&game.HasTool(1)&&Has("return")&&!state.inMine;
            case "B202":return state.maxDepth>=12&&game.HasTool(6)&&game.expedition!=null&&game.expedition.Found.Take(3).Any(f=>f);
            case "B203":return game.expedition!=null&&game.expedition.Read.Take(3).Any(f=>f)&&game.HasTool(7)&&state.maxDepth>=13;
            case "B204":return state.maxDepth>=19&&game.expedition!=null&&game.expedition.vehicles.Any(v=>v.kind==ForestVehicle.VehicleKind.Excavator&&v.Owned);
            case "B205":return Has("room")||game.expedition!=null&&game.expedition.Found[3];
            case "B206":return game.expedition!=null&&game.expedition.EndingBSeen;
            case "S301":case "S302":case "S303":
                var item = DeliveryItem(id);
                return item.HasValue && game.resources.Count(item.Value) > 0 && DailyReward(id) <= int.MaxValue - game.Money;
            default:return false;
        }
    }
    public bool Act(string id)
    {
        var q=Get(id);
        if(q==null||q.completed||Hidden(id)||game==null||!ForestVillageStory.AssignedTo(id,game.ActiveNpc)||game.State!=ForestGameSession.ScreenState.Dialogue||game.ActiveNpc==null||!game.ActiveNpc.CanInteract(game))return false;
        game.MarkCurrentDialogue();
        if (IsDaily(id)) return ActDaily(q);
        if(!q.accepted){q.accepted=true;state.trackedId=id;game.Notify("과제를 수락했습니다");ForestSounds.Play(ForestSoundId.QuestAccept);var t=ForestScenario.QuestText(id);var fresh=Unheard(t.Offer);if(fresh.Length>0)game.narrative?.Show(t.title,fresh,t.choices);else game.Resume();return true;}
        if(!CanComplete(id))return false;
        q.completed=true;EnsureWateringReward();game.Notify("과제 완료 · "+Titles[Array.IndexOf(Ids,id)]);ForestSounds.Play(ForestSoundId.QuestComplete);var text=ForestScenario.QuestText(id);game.narrative?.Show(text.title,Unheard(text.Thanks.Length>0?text.Thanks:new[]{Hint(id)}));return true;
    }
    public bool Cancel(string id){var q=Get(id);if(q==null||q.completed||game==null||!ForestVillageStory.AssignedTo(id,game.ActiveNpc)||game.ActiveNpc==null||!game.ActiveNpc.CanInteract(game)||game.State!=ForestGameSession.ScreenState.Dialogue)return false;q.accepted=false;return true;}
    public string Hint(string id)
    {
        switch(id)
        {
            case "Q001":return "나루 대화 · 빚 장부 확인 · 도구 장착";
            case "Q002":return "벌목 · 목재 획득 · 상인에게 목재 판매";
            case "Q003":return "괭이 수확 → 물뿌리개 좌클릭 → 30초 성장 → 괭이 수확";
            case "Q004":return "광산 진입 → 실제 깊이 3m → 지상 복귀";
            case "A101":return "장부를 확인하고 첫 판매 수익 얻기";
            case "A102":return "벌목·농사·채굴 중 두 종류의 자원 판매";
            case "A103":return "기록 기준 빚의 절반 이상 상환";
            case "A104":return "남은 빚을 모두 갚기 · 정착은 직접 선택";
            case "A105":return "광장 정착 서류에서 정착 선택";
            case "B201":return "6m 탐사 후 귀환 · 7m 아래는 드릴 준비";
            case "B202":return "드릴 구입 · 12m 탐사 · 발견 기록 확인";
            case "B203":return "발견 기록 읽기 · 폭발 드릴 준비 (13m 아래)";
            case "B204":return "19m 통로 확인 · 굴착기 준비 (20m 아래)";
            case "B205":return "최심부 방 발견 → 현장에서 마지막 기록으로";
            case "B206":return "방 안에서 마지막 기록을 끝까지 읽기";
            case "S301":return "목재 1개 전달";
            case "S302":return "아무 수확물 1개 전달";
            case "S303":return "돌 1개 전달";
            default:return "지층 탐사 · 장비 업그레이드 · 발견한 기록 읽기";
        }
    }
}
