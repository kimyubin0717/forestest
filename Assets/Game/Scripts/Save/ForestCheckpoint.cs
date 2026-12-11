using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>마지막 체크포인트를 기기에 저장합니다. 읽기/검증을 끝낸 뒤에만 현재 게임을 교체합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestCheckpoint : MonoBehaviour
{
    [Serializable] public sealed class WorkState
    {
        public string id;
        public int progress,regrowDay;
        public bool prepared, completed;
        public float renewRemaining;
    }
    [Serializable] public sealed class DropState
    {
        public ForestResource item;
        public int amount;
        public Vector3 position;
    }
    [Serializable] public sealed class Data
    {
        public int version = 1;
        public int optionalData;
        public string scene, checkpointName, savedAt;
        public string worldId;
        public Vector3 position;
        public Quaternion rotation;
        public float pitch;
        public int money, debt, jobs, selectedSlot, day;
        public float hour;
        public bool[] owned;
        public int[] equipmentTools;
        public bool equipped, axeCollected;
        public ForestResourceInventory.Stack[] bag;
        public WorkState[] work;
        public DropState[] drops;
        public ForestMarket.Snapshot market;
        public int storyStep;
        public string[] storyChapterIds;
        public bool storyAccepted;
        public ForestExpedition.State expedition;
        public ForestVoxelWorld.State[] voxelWorlds;
        public ForestWallet.History economy;
        public ForestFarmProgress.State farming;
        public ForestProduction.State production;
        public ForestQuestProgress.State quests;
    }

    public int WorldSlot { get; private set; }
    public string WorldId=>"forest-world-"+WorldSlot;
    public bool SelectWorld(int slot)
    {
        if(slot<0||slot>=3||game==null||(game.State!=ForestGameSession.ScreenState.Title&&game.State!=ForestGameSession.ScreenState.Worlds))return false;
        WorldSlot=slot;Refresh();return true;
    }
    private string PathForWorld(int slot,bool legacy=false)
    {
        if(slot<0||slot>=3)throw new ArgumentOutOfRangeException(nameof(slot));
        string folder=slot==0?Application.persistentDataPath:Path.Combine(Application.persistentDataPath,"forest-world-"+slot);
        string version=!legacy&&game!=null&&game.expedition!=null?"v2":"v1";
        return Path.Combine(folder,game!=null&&game.story!=null?"forest-spring-story-"+version+".json":"forest-checkpoint-"+version+".json");
    }
    public string SlotSummary(int slot,out bool occupied)
    {
        string path=PathForWorld(slot);
        if(!File.Exists(path)&&!File.Exists(path+".bak"))path=PathForWorld(slot,true);
        occupied=TryRead(path,out var saved,out _);
        if(!occupied)return "월드 "+(slot+1)+" · 새로 시작";
        float depth=saved.quests!=null?saved.quests.maxDepth:saved.expedition!=null?saved.expedition.maxDepth:0;
        // savedAt is a round-trip ISO string; show it as "2026-11-24 10:56" (raw ticks read as a bug).
        string when=DateTime.TryParse(saved.savedAt,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.RoundtripKind,out var at)?at.ToString("yyyy-MM-dd HH:mm"):(saved.savedAt??"");
        return "월드 "+(slot+1)+" · "+saved.day+"일째 · 최대 깊이 "+depth.ToString("F1")+"m · "+when;
    }

    public ForestGameSession game;
    public Data Saved { get; private set; }
    public bool HasSave => Saved != null;
    public string Summary => Saved == null ? "저장된 체크포인트가 없습니다" : Saved.checkpointName + " · " + Saved.day + "일째 " +
        Mathf.FloorToInt(Saved.hour).ToString("00") + ":" + Mathf.FloorToInt(Saved.hour % 1f * 60).ToString("00");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Scoped checks redirect IO here so they never overwrite the player's checkpoint.
    [NonSerialized] private string verificationPath;
#endif
    public string SavePath {
        get {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!string.IsNullOrEmpty(verificationPath)) return verificationPath;
#endif
            return DefaultSavePath;
        }
    }
    private string LegacySavePath => PathForWorld(WorldSlot,true);
    private string DefaultSavePath => PathForWorld(WorldSlot);

    public void Refresh() { Saved = TryReadCurrent(out Data data, out _) ? data : null; }

    // Historical editor callers still compile; residents never save progress.
    public bool Save(ForestNpc npc) => false;

    public bool SaveAt(ForestSavePoint source)
    {
        if (game == null || source == null || !source.InRange(game)) return false;
        bool sleep = source.kind == ForestSavePoint.SaveKind.Bed;
        if (sleep ? !source.IsSleepingFor(game) : source.kind != ForestSavePoint.SaveKind.Fountain || !game.IsPlaying) return false;
        int day = game.clock.Day;
        float hour = game.clock.Hour;
        var market = game.market.Capture();
        bool committed = false;
        try
        {
            if (sleep) { game.market.AdvanceDay(); game.clock.Restore(day + 1, 8f); }
            Data data = Capture(source.displayName, source.respawnPoint);
            if (sleep) data.pitch = 6f;
            if (!TryWrite(SavePath, data, out string error))
            { game.Notify("저장하지 못했습니다: " + error); return false; }
            Saved = data; committed = true;
            game.Notify("저장 완료 · " + Summary); ForestSounds.Play(ForestSoundId.SaveSleepComplete); return true;
        }
        finally
        {
            if (sleep && !committed) { game.market.Restore(market); game.clock.Restore(day, hour); }
        }
    }

    private bool TryReadCurrent(out Data data, out string error)
    {
        string path = SavePath;
        if (path == DefaultSavePath && !File.Exists(path) && !File.Exists(path + ".bak") && game != null && game.expedition != null) path = LegacySavePath;
        return TryRead(path, out data, out error);
    }

    public bool SaveProgress(string name)
    {
        if (game == null || game.expedition == null) return false;
        var data = Capture(name);
        if (!TryWrite(SavePath, data, out string error)) { game.Notify("저장하지 못했습니다: " + error); return false; }
        Saved = data; return true;
    }

    public Data Capture(string name, Transform anchor = null)
    {
        return new Data {
            storyChapterIds=game.story!=null?game.story.CaptureIds():null,worldId=WorldId,
            production=game.production != null ? game.production.Capture() : null,
            economy=game.wallet.CaptureHistory(),farming=game.farm!=null?game.farm.Capture():null,quests=game.quests!=null?game.quests.Capture():null,
            voxelWorlds = ForestVoxelWorld.For(game).Select(w => w.Capture()).ToArray(),
            version = game.expedition != null ? 2 : 1, expedition = game.expedition != null ? game.expedition.Capture() : null,
            scene = game.gameObject.scene.name, checkpointName = name, savedAt = DateTime.UtcNow.ToString("O"),
            position = anchor != null ? anchor.position : game.player.transform.position,
            rotation = anchor != null ? anchor.rotation : game.player.transform.rotation,
            storyStep = game.story != null ? game.story.Step : 0, storyAccepted = game.story != null && game.story.Accepted,
            pitch = game.view.pitch, money = game.Money, debt = game.Debt, jobs = game.CompletedJobs,
            owned = game.inventory.CaptureOwned(), equipmentTools = game.inventory.CaptureEquipment(), selectedSlot = game.SelectedSlot, equipped = game.tool.Equipped,
            axeCollected = game.pickup != null && game.pickup.Collected,
            bag = game.resources.slots.Select(s => s == null ? null : new ForestResourceInventory.Stack { item = s.item, count = s.count }).ToArray(),
            day = game.clock.Day, hour = game.clock.Hour, market = game.market.Capture(),
            work = (game.trees ?? new ForestWorkTree[0]).Where(t => t != null).Select(t => t.CaptureState(StableId(t.transform))).ToArray(),
            drops = FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None).Where(d => d.game == game && d.amount > 0)
                .Select(d => new DropState { item = d.item, amount = d.amount, position = d.FloorPosition }).ToArray()
        };
    }

    public bool Load()
    {
        if (game == null || (game.State != ForestGameSession.ScreenState.Title && game.State != ForestGameSession.ScreenState.Pause)) return false;
        if (!TryReadCurrent(out Data data, out string error)) { Saved = null; game.Notify("불러올 수 없습니다: " + error); return false; }
        if (!Apply(data, out error)) { game.Notify("불러올 수 없습니다: " + error); return false; }
        Saved = data; game.Notify("저장 시점으로 돌아왔습니다 · " + Summary); return true;
    }

    public bool Apply(Data data, out string error)
    {
        if (!Validate(data)) { error = "저장 데이터가 올바르지 않습니다"; return false; }
        if(string.IsNullOrEmpty(data.worldId)?WorldSlot!=0:data.worldId!=WorldId){error="다른 월드의 저장 파일입니다";return false;}
        if (data.scene != game.gameObject.scene.name) { error = "다른 씬의 저장 파일입니다"; return false; }
        if(data.storyChapterIds!=null&&(game.story==null||!game.story.MatchesIds(data.storyChapterIds))){error="기존 축제 퀘스트 ID가 다릅니다";return false;}
        if (game.story != null && !game.story.ValidState(data.storyStep, data.storyAccepted)) { error = "퀘스트 저장 상태가 올바르지 않습니다"; return false; }
        var targets = (game.trees ?? new ForestWorkTree[0]).Where(t => t != null).ToDictionary(t => StableId(t.transform));
        var savedIds = new HashSet<string>(data.work.Select(w => w.id));
        if (data.work.Any(w => !targets.ContainsKey(w.id)) || targets.Any(t => !t.Value.optionalInOlderSaves && !savedIds.Contains(t.Key)))
        { error = "월드 구성이 저장 시점과 달라 불러올 수 없습니다"; return false; }
        // Retired hammer ownership stays readable; all active tools still require their models.
        for (int i = 0; i < data.owned.Length; i++)
            if (data.owned[i] && i != 3 && !game.inventory.HasModel(i)) { error = "저장된 도구 모델이 없습니다"; return false; }
        if (data.version == 2 && (game.expedition == null || !game.expedition.Valid(data.expedition))) { error = "광산/차량 저장 구성이 다릅니다"; return false; }
        if (!ForestVoxelWorld.Matches(game, data.voxelWorlds)) { error = "자유 채굴 월드 구성이 다릅니다"; return false; }
        if(data.farming!=null&&(game.farm==null||!game.farm.Matches(data.farming))){error="농장 저장 구성이 다릅니다";return false;}
        if (data.production != null && game.production == null) { error = "생산 시설 구성이 다릅니다"; return false; }
        // Everything above is checked before touching the current run.
        game.StartGame();
        bool mineReset = false;
        if (data.voxelWorlds != null) foreach (var state in data.voxelWorlds)
        {
            var world = ForestVoxelWorld.For(game).First(w => w.worldId == state.worldId);
            if (world.CanRestore(state)) world.Restore(state); else mineReset = true;   // resized main mine starts fresh
        }
        game.wallet.Restore(data.money, data.debt, data.jobs);game.wallet.RestoreHistory(data.economy);
        game.resources.slots = data.bag.Select(s => s == null || s.count == 0 ? null : new ForestResourceInventory.Stack { item = s.item, count = s.count }).ToArray();
        if (data.version == 2) game.expedition.Restore(data.expedition);
        if(data.version==2&&(data.voxelWorlds==null||data.voxelWorlds.Length==0))game.expedition.mine.continuousTerrain?.ImportClearedLegacyRoute(data.expedition.cells);
        foreach (var world in ForestVoxelWorld.For(game)) if (world.Contains(data.position)) world.PrepareLanding(data.position);
        Physics.SyncTransforms();
        game.player.ResetPosition(data.position, data.rotation);
        game.view.pitch = data.pitch; game.view.ApplyLookDelta(Vector2.zero);
        game.inventory.Restore(data.owned, data.selectedSlot, data.equipped, data.equipmentTools);
        if (game.pickup != null) game.pickup.RestoreCollected(data.axeCollected);
        game.clock.Restore(data.day,data.hour);
        foreach (var state in data.work) targets[state.id].RestoreState(state);
        foreach (var drop in data.drops) ForestResourcePickup.Spawn(game, drop.item, drop.amount, drop.position);
        game.market.Restore(data.market); game.clock.Restore(data.day, data.hour);
        if (game.story != null) game.story.Restore(data.storyStep, data.storyAccepted);
        game.farm.Restore(data.farming);game.quests.Restore(data.quests);
        game.production?.Restore(data.production);
        if(game.expedition!=null){if(game.expedition.EndingASeen)game.quests.CompleteEnding("A105");if(game.expedition.EndingBSeen)game.quests.CompleteEnding("B206");}
        game.tool.contactLimiter?.ResetContact(); game.tool.ResetGesture();
        Physics.SyncTransforms();
        if (game.expedition != null && (data.version != 2 || !data.expedition.vehicles.Any(v => v.mounted)) &&
            Physics.OverlapCapsule(game.player.transform.position + Vector3.up * .29f,
                game.player.transform.position + Vector3.up * 1.51f, .28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Any(c => !c.transform.IsChildOf(game.player.transform)))
        {
            var entrance = game.expedition.mine.entrance;
            game.player.ResetPosition(entrance.position - entrance.forward * 3 + Vector3.up * .15f, entrance.rotation);
        }
        game.Resume();
        if (data.version == 2) game.expedition.RestoreRider(data.expedition);
        if (mineReset) game.Notify("광산이 넓어져 본 광산의 흙이 처음 상태로 돌아왔습니다 · 다른 진행은 그대로입니다");
        error = null; return true;
    }

    public static string StableId(Transform value)
    {
        // Sibling index distinguishes identically named trees; appending other roots preserves IDs.
        string own = value.name + "[" + value.GetSiblingIndex() + "]";
        return value.parent == null ? own : StableId(value.parent) + "/" + own;
    }
    private static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
    // Match the vehicle save envelope; authored surface and underground routes fit within 10km.
    private static bool ValidPosition(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z) && v.sqrMagnitude < 100000000f;
    public static bool Validate(Data d)
    {
        return d != null && d.optionalData>=0 && d.optionalData<=31 && (d.storyChapterIds==null||(d.storyChapterIds.Length<=1000&&d.storyChapterIds.All(id=>!string.IsNullOrEmpty(id))&&d.storyChapterIds.Distinct().Count()==d.storyChapterIds.Length)) && (string.IsNullOrEmpty(d.worldId)||d.worldId=="forest-world-0"||d.worldId=="forest-world-1"||d.worldId=="forest-world-2") && ForestWallet.ValidHistory(d.economy) && ForestFarmProgress.Valid(d.farming) && ForestProduction.Valid(d.production) && ForestQuestProgress.Valid(d.quests) && (d.voxelWorlds == null || (d.voxelWorlds.Length <= 32 && d.voxelWorlds.All(ForestVoxelWorld.ValidState) && d.voxelWorlds.Select(s => s.worldId).Distinct().Count() == d.voxelWorlds.Length)) && (d.version == 1 || d.version == 2) && (d.version == 1 || ForestExpedition.ValidState(d.expedition)) && !string.IsNullOrEmpty(d.scene) && !string.IsNullOrEmpty(d.checkpointName) &&
            ValidPosition(d.position) && Finite(d.rotation.x) && Finite(d.rotation.y) && Finite(d.rotation.z) && Finite(d.rotation.w) &&
            Mathf.Abs(Quaternion.Dot(d.rotation, d.rotation) - 1f) < .01f && Finite(d.pitch) && Mathf.Abs(d.pitch) <= 80f &&
            d.storyStep >= 0 && d.money >= 0 && d.debt >= 0 && d.jobs >= 0 && d.day >= 1 && Finite(d.hour) && d.hour >= 0f && d.hour < 24f &&
            d.selectedSlot >= 0 && d.selectedSlot < ForestPlayerInventory.SlotCount &&
            d.owned != null && ForestPlayerInventory.ValidSavedToolCount(d.owned.Length) && d.selectedSlot < d.owned.Length && ForestPlayerInventory.ValidEquipment(d.equipmentTools,d.owned) && (!d.equipped || d.owned[d.selectedSlot]) &&
            d.bag != null && d.bag.Length == ForestResourceInventory.Capacity &&
            d.bag.All(s => s == null || ((int)s.item >= 0 && (int)s.item < ForestMarket.ItemCount && s.count >= 0 && s.count <= ForestResourceInventory.StackLimit)) &&
            d.work != null && d.work.All(w => w != null && !string.IsNullOrEmpty(w.id) && w.progress >= 0 && w.regrowDay>=0 && Finite(w.renewRemaining) && w.renewRemaining >= 0f) &&
            d.work.Select(w => w.id).Distinct().Count() == d.work.Length &&
            d.drops != null && d.drops.All(s => s != null && (int)s.item >= 0 && (int)s.item < ForestMarket.ItemCount && s.amount > 0 && ValidPosition(s.position)) && ForestMarket.IsValid(d.market);
    }
    public static bool TryWrite(string path, Data data, out string error)
    {
        if (!Validate(data)) { error = "저장 데이터 검증 실패"; return false; }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            // JsonUtility expands null inline objects/arrays; record their presence explicitly.
            data.optionalData=1|(data.economy!=null?2:0)|(data.farming!=null?4:0)|(data.quests!=null?8:0)|(data.storyChapterIds!=null?16:0);
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak"); else File.Move(temp, path);
            error = null; return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        { error = e.Message; return false; }
    }
    public static bool TryRead(string path, out Data data, out string error)
    {
        foreach (string candidate in new[] { path, path + ".bak" })
        {
            try
            {
                if (!File.Exists(candidate)) continue;
                var parsed = JsonUtility.FromJson<Data>(File.ReadAllText(candidate));
                if(parsed!=null&&(parsed.optionalData&1)!=0)
                {
                    if((parsed.optionalData&2)==0)parsed.economy=null;
                    if((parsed.optionalData&4)==0)parsed.farming=null;
                    if((parsed.optionalData&8)==0)parsed.quests=null;
                    if((parsed.optionalData&16)==0)parsed.storyChapterIds=null;
                }
                // JsonUtility turns an absent array into [] and an absent object into a default instance.
                // Capture never writes these shapes, so they mean "field missing" (older saves).
                if(parsed!=null&&parsed.equipmentTools!=null&&parsed.equipmentTools.Length==0)parsed.equipmentTools=null;
                if(parsed!=null&&parsed.farming!=null&&parsed.farming.plots==null)parsed.farming=null;
                if (Validate(parsed)) { data = parsed; error = null; return true; }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { }
        }
        data = null; error = "저장 파일이 없거나 손상되었습니다"; return false;
    }
}
