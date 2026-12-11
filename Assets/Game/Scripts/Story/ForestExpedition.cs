using System;
using System.Linq;
using UnityEngine;

public sealed class ForestExpedition : MonoBehaviour
{
    [Serializable] public sealed class State
    {
        public int generation = 1, seed = 20261114;
        public int[] cells;
        public float maxDepth;
        public bool[] found, read;
        public bool endingA, endingB;
        public ForestVehicle.State[] vehicles;
        public string selectedVehicle;
    }
    public ForestGameSession game;
    public ForestSlopedMine mine;
    public ForestVehicle[] vehicles = new ForestVehicle[0];
    public ForestRecord[] records = new ForestRecord[0];
    public GameObject[] mineralModels = new GameObject[7];
    public string[] titles, bodies;
    public bool[] Found { get; private set; } = new bool[4];
    public bool[] Read { get; private set; } = new bool[4];
    public bool EndingASeen { get; private set; }
    public bool EndingBSeen { get; private set; }
    public string SelectedVehicleId { get; private set; }
    public ForestVehicle SelectedVehicle => vehicles.FirstOrDefault(v => v != null && v.Owned && v.vehicleId == SelectedVehicleId);
    public bool SelectVehicle(string id)
    {
        if (!vehicles.Any(v => v != null && v.Owned && v.vehicleId == id)) return false;
        SelectedVehicleId = id; return true;
    }
    public bool ToggleVehicle()
    {
        if (game == null || !game.CanControl || ForestContinuousMine.AnyBusy || ForestGameUI.Loading) return false;
        var mounted = ForestVehicle.Mounted(game);
        if (mounted != null) return mounted.TryDismount();
        var selected = SelectedVehicle;
        if (selected == null) { game.Notify("가방에서 자전거 또는 미니 굴착기를 선택하세요"); return false; }
        return selected.TrySummon();
    }
    public int ActiveRecord { get; private set; } = -1;
    public int ReadingVersion { get; private set; }
    public string ActiveEnding { get; private set; }
    private bool readingInRoom;
    public void ResetProgress()
    {
        foreach (var v in vehicles) v.ResetVehicle();
        SelectedVehicleId = vehicles.FirstOrDefault(v => v.Owned)?.vehicleId;
        mine.ResetMine(); Found = new bool[4]; Read = new bool[4];
        EndingASeen = EndingBSeen = false; ActiveRecord = -1; ActiveEnding = null; readingInRoom = false;
    }
    public void OpenRecord(int index, bool physical)
    {
        if (index < 0 || index >= 4 || (!physical && !Found[index])) return;
        if (physical && (game == null || !game.CanControl || !records.Any(r => r.index == index && r.InRange(game)))) return;
        if (physical && index == 3)
        {
            if (mine != null && mine.continuousTerrain != null && !mine.continuousTerrain.InsideTruthRoom(game.player.transform.position)) return;
            game.quests?.ArriveRoom();
        }
        Found[index] = true; ActiveRecord = index; readingInRoom = physical && index == 3; ReadingVersion++;
        game.ShowRecord();
        ForestSounds.Play(ForestSoundId.BookOpen, pitchJitter: 0f);
    }
    public void OpenLedger(ForestRecord source)
    {
        if (source == null || source.index != -1 || !game.CanControl || !records.Contains(source) || !source.InRange(game)) return;
        game.quests?.Record("ledger");
        game.ShowSettlement();
        ForestSounds.Play(ForestSoundId.BookOpen, pitchJitter: 0f);
    }
    public bool CanRepayAtLedger => game != null && game.wallet != null &&
        game.State == ForestGameSession.ScreenState.Settlement &&
        records.Any(record => record != null && record.index == -1 && record.InRange(game));

    public int RepayAtLedger(int requested)
    {
        if (!CanRepayAtLedger || requested <= 0) return 0;
        int amount = game.wallet.Repay(requested);
        if (amount > 0)
        {
            ForestSounds.Play(ForestSoundId.TradeComplete);
            game.Notify(game.Debt == 0 ? "빚을 모두 갚았습니다. 이 장부에서 정착을 선택할 수 있습니다." :
                "$" + amount.ToString("N0") + " 상환했습니다");
        }
        return amount;
    }

    public bool CompleteRecord()
    {
        int index = ActiveRecord;
        if (game.State != ForestGameSession.ScreenState.Record || index < 0 || index > 3) return false;
        if (index != 3 || !readingInRoom || EndingBSeen)
        { Read[index] = true; game.Resume(); return true; }
        if (!records.Any(r => r.index == 3 && r.InRange(game))) return false;
        var priorTasks=game.quests?.Capture();
        bool priorRead = Read[3]; Read[3] = true; EndingBSeen = true;game.quests?.CompleteEnding("B206");
        if (game.checkpoint == null || !game.checkpoint.SaveProgress("진실의 방 · 마지막 기록"))
        { Read[3] = priorRead; EndingBSeen = false;game.quests?.Restore(priorTasks); return false; }
        ActiveEnding = "B"; game.ShowSuccess(); return true;
    }
    public bool Settle()
    {
        if (game.State != ForestGameSession.ScreenState.Settlement || game.Debt != 0 || EndingASeen ||
            !records.Any(r => r.index == -1 && r.InRange(game))) return false;
        var priorTasks=game.quests?.Capture();EndingASeen = true;game.quests?.CompleteEnding("A105");
        if (game.checkpoint == null || !game.checkpoint.SaveProgress("마을 광장 · 정착")) { EndingASeen = false;game.quests?.Restore(priorTasks); return false; }
        ActiveEnding = "A"; game.ShowSuccess(); return true;
    }
    public State Capture() => new State { cells = mine.Capture(), maxDepth = mine.MaxDepth,
        found = (bool[])Found.Clone(), read = (bool[])Read.Clone(), endingA = EndingASeen, endingB = EndingBSeen,
        vehicles = vehicles.Select(v => v.Capture()).ToArray(), selectedVehicle = SelectedVehicleId };
    private static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);
    private static bool Position(Vector3 p) => Finite(p.x) && Finite(p.y) && Finite(p.z) && p.sqrMagnitude < 100000000;
    public static bool ValidState(State s)
    {
        return s != null && s.generation == 1 && s.seed == 20261114 && s.cells != null && s.cells.Length > 0 && s.cells.Length <= 256 &&
            s.cells.All(h => h >= 0 && h <= 6) && Finite(s.maxDepth) && s.maxDepth >= 0 && s.maxDepth <= 1000 &&
            s.found != null && s.found.Length == 4 && s.read != null && s.read.Length == 4 &&
            Enumerable.Range(0, 4).All(i => !s.read[i] || s.found[i]) && (!s.endingB || s.read[3]) &&
            s.vehicles != null && s.vehicles.Length == 2 && s.vehicles.All(v => v != null &&
                (v.id == "forest-bicycle" || v.id == "forest-excavator") && Position(v.position) &&
                Finite(v.rotation.x) && Finite(v.rotation.y) && Finite(v.rotation.z) && Finite(v.rotation.w) &&
                Mathf.Abs(Quaternion.Dot(v.rotation, v.rotation) - 1) < .01f && (!v.mounted || v.owned)) &&
            s.vehicles.Select(v => v.id).Distinct().Count() == 2 && s.vehicles.Count(v => v.mounted) <= 1 &&
            (string.IsNullOrEmpty(s.selectedVehicle) || s.vehicles.Any(v => v.id == s.selectedVehicle && v.owned));
    }
    public bool Valid(State s) => ValidState(s) && mine.Valid(s.cells, s.maxDepth) && vehicles.All(v => s.vehicles.Any(saved => saved.id == v.vehicleId));
    public void Restore(State s)
    {
        mine.Restore(s.cells, s.maxDepth); Found = (bool[])s.found.Clone(); Read = (bool[])s.read.Clone();
        EndingASeen = s.endingA; EndingBSeen = s.endingB;
        foreach (var v in vehicles) v.Restore(s.vehicles.First(saved => saved.id == v.vehicleId));
        SelectedVehicleId = string.IsNullOrEmpty(s.selectedVehicle) ? vehicles.FirstOrDefault(v => v.Owned)?.vehicleId : s.selectedVehicle;
    }
    public void RestoreRider(State s)
    {
        var riding = s.vehicles.FirstOrDefault(v => v.mounted);
        if (riding != null) vehicles.First(v => v.vehicleId == riding.id).RestoreMount();
    }
}
