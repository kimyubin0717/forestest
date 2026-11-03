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
        public int progress;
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
        public string scene, checkpointName, savedAt;
        public Vector3 position;
        public Quaternion rotation;
        public float pitch;
        public int money, debt, jobs, selectedSlot, day;
        public float hour;
        public bool[] owned;
        public bool equipped, axeCollected;
        public ForestResourceInventory.Stack[] bag;
        public WorkState[] work;
        public DropState[] drops;
        public ForestMarket.Snapshot market;
    }

    public ForestGameSession game;
    public Data Saved { get; private set; }
    public bool HasSave => Saved != null;
    public string Summary => Saved == null ? "저장된 체크포인트가 없습니다" : Saved.checkpointName + " · " + Saved.day + "일째 " +
        Mathf.FloorToInt(Saved.hour).ToString("00") + ":" + Mathf.FloorToInt(Saved.hour % 1f * 60).ToString("00");
    public string SavePath => Path.Combine(Application.persistentDataPath, "forest-checkpoint-v1.json");

    public void Refresh() { Saved = TryRead(SavePath, out Data data, out _) ? data : null; }

    public bool Save(ForestNpc npc)
    {
        if (game == null || npc == null || !npc.checkpoint || !npc.CanInteract(game) ||
            game.State != ForestGameSession.ScreenState.Dialogue || game.ActiveNpc != npc) return false;
        Data data = Capture(npc.displayName, npc.respawnPoint);
        if (!TryWrite(SavePath, data, out string error)) { game.Notify("저장하지 못했습니다: " + error); return false; }
        Saved = data; game.Notify("체크포인트 저장 완료 · " + Summary); return true;
    }

    public Data Capture(string name, Transform anchor = null)
    {
        return new Data {
            scene = game.gameObject.scene.name, checkpointName = name, savedAt = DateTime.UtcNow.ToString("O"),
            position = anchor != null ? anchor.position : game.player.transform.position,
            rotation = anchor != null ? anchor.rotation : game.player.transform.rotation,
            pitch = game.view.pitch, money = game.Money, debt = game.Debt, jobs = game.CompletedJobs,
            owned = game.inventory.CaptureOwned(), selectedSlot = game.SelectedSlot, equipped = game.tool.Equipped,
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
        if (!TryRead(SavePath, out Data data, out string error)) { Saved = null; game.Notify("불러올 수 없습니다: " + error); return false; }
        if (!Apply(data, out error)) { game.Notify("불러올 수 없습니다: " + error); return false; }
        Saved = data; game.Notify("저장 시점으로 돌아왔습니다 · " + Summary); return true;
    }

    public bool Apply(Data data, out string error)
    {
        if (!Validate(data)) { error = "저장 데이터가 올바르지 않습니다"; return false; }
        if (data.scene != game.gameObject.scene.name) { error = "다른 씬의 저장 파일입니다"; return false; }
        var targets = (game.trees ?? new ForestWorkTree[0]).Where(t => t != null).ToDictionary(t => StableId(t.transform));
        if (data.work.Length != targets.Count || data.work.Any(w => !targets.ContainsKey(w.id)))
        { error = "월드 구성이 저장 시점과 달라 불러올 수 없습니다"; return false; }
        for (int i = 0; i < data.owned.Length; i++)
            if (data.owned[i] && !game.inventory.HasModel(i)) { error = "저장된 도구 모델이 없습니다"; return false; }
        // Everything above is checked before touching the current run.
        game.StartGame();
        game.wallet.Restore(data.money, data.debt, data.jobs);
        game.resources.slots = data.bag.Select(s => s == null || s.count == 0 ? null : new ForestResourceInventory.Stack { item = s.item, count = s.count }).ToArray();
        game.player.ResetPosition(data.position, data.rotation);
        game.view.pitch = data.pitch; game.view.ApplyLookDelta(Vector2.zero);
        game.inventory.Restore(data.owned, data.selectedSlot, data.equipped);
        if (game.pickup != null) game.pickup.RestoreCollected(data.axeCollected);
        foreach (var state in data.work) targets[state.id].RestoreState(state);
        foreach (var drop in data.drops) ForestResourcePickup.Spawn(game, drop.item, drop.amount, drop.position);
        game.market.Restore(data.market); game.clock.Restore(data.day, data.hour);
        game.tool.contactLimiter?.ResetContact(); game.tool.ResetGesture();
        Physics.SyncTransforms();
        if (game.Debt == 0) game.ShowSuccess(); else game.Resume();
        error = null; return true;
    }

    public static string StableId(Transform value)
    {
        // Sibling index distinguishes identically named trees; appending other roots preserves IDs.
        string own = value.name + "[" + value.GetSiblingIndex() + "]";
        return value.parent == null ? own : StableId(value.parent) + "/" + own;
    }
    private static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
    private static bool ValidPosition(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
    public static bool Validate(Data d)
    {
        return d != null && d.version == 1 && !string.IsNullOrEmpty(d.scene) && !string.IsNullOrEmpty(d.checkpointName) &&
            ValidPosition(d.position) && Finite(d.rotation.x) && Finite(d.rotation.y) && Finite(d.rotation.z) && Finite(d.rotation.w) &&
            Mathf.Abs(Quaternion.Dot(d.rotation, d.rotation) - 1f) < .01f && Finite(d.pitch) && Mathf.Abs(d.pitch) <= 80f &&
            d.money >= 0 && d.debt >= 0 && d.jobs >= 0 && d.day >= 1 && Finite(d.hour) && d.hour >= 0f && d.hour < 24f &&
            d.selectedSlot >= 0 && d.selectedSlot < ForestPlayerInventory.SlotCount &&
            d.owned != null && d.owned.Length == ForestPlayerInventory.SlotCount && (!d.equipped || d.owned[d.selectedSlot]) &&
            d.bag != null && d.bag.Length == ForestResourceInventory.Capacity &&
            d.bag.All(s => s == null || ((int)s.item >= 0 && (int)s.item < ForestMarket.ItemCount && s.count >= 0 && s.count <= ForestResourceInventory.StackLimit)) &&
            d.work != null && d.work.All(w => w != null && !string.IsNullOrEmpty(w.id) && w.progress >= 0 && Finite(w.renewRemaining) && w.renewRemaining >= 0f) &&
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
                if (Validate(parsed)) { data = parsed; error = null; return true; }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { }
        }
        data = null; error = "저장 파일이 없거나 손상되었습니다"; return false;
    }
}
