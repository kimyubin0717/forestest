using UnityEngine;

/// <summary>플레이어가 가진 도구와 선택한 슬롯을 관리합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestPlayerInventory : MonoBehaviour
{
    public const int SlotCount = 10;
    public const int Chainsaw = 9;
    public const int WateringCan = 8;
    // Slots 3 (retired hammer) and 4 (retired shovel) stay reserved for old save IDs.
    public static bool IsUsableTool(int id) => id >= 0 && id < SlotCount && id != 3 && id != 4;
    public static bool IsPoweredTool(int id) => id == 6 || id == 7;
    public const int EquipmentSlotCount = 3;
    private static readonly int[][] EquipmentGroups = { new[] { 0, 5, Chainsaw }, new[] { 1, 6, 7 }, new[] { 2 } };
    private readonly int[] equipmentTools = { 0, 1, 2 };
    [Header("드래그 연결 — 같은 Player의 도구 제어 컴포넌트")]
    [Tooltip("같은 ForestPlayer의 ForestFirstPersonTool을 드래그하세요.")]
    public ForestFirstPersonTool tool;
    [Header("드래그 연결 — 손에 표시할 도구 모델 8칸")]
    [Tooltip("Player/Tool Pivot 아래 모델 인스턴스. 도끼, 곡괭이, 괭이, 망치, 삽, 개량 도끼, 빈칸, 빈칸 순서.")]
    public GameObject[] toolModels = new GameObject[SlotCount];
    [Header("도구 설정 — 모델과 같은 순서")]
    public string[] toolNames = { "도끼", "곡괭이", "괭이", "망치", "삽", "개량 도끼", "빈 칸", "빈 칸" };
    public int[] prices = { 0, 300, 300, 250, 250, 500, 0, 0 };
    public int[] efficiencies = { 1, 1, 1, 1, 1, 2, 0, 0 };
    public int SelectedSlot { get; private set; }
    public int Efficiency => Mathf.Max(1, efficiencies[SelectedSlot]);
    private readonly bool[] owned = new bool[SlotCount];

    private void Awake()
    {
        OnValidate();
        if (tool == null) tool = GetComponent<ForestFirstPersonTool>();
        if (toolModels[WateringCan] == null && tool != null && tool.toolPivot != null)
        {
            var prefab = Resources.Load<GameObject>("Tools/WateringCan");
            if (prefab != null) { toolModels[WateringCan] = Instantiate(prefab, tool.toolPivot); toolModels[WateringCan].SetActive(false); }
        }
    }
    private void OnValidate()
    {
        System.Array.Resize(ref toolModels, SlotCount);
        System.Array.Resize(ref toolNames, SlotCount);
        System.Array.Resize(ref prices, SlotCount);
        System.Array.Resize(ref efficiencies, SlotCount);
        toolNames[WateringCan] = "물뿌리개"; prices[WateringCan] = 300; efficiencies[WateringCan] = 1;
        toolNames[Chainsaw] = "전기톱"; efficiencies[Chainsaw] = 1;
    }

    public int EquipmentTool(int slot) => slot >= 0 && slot < EquipmentSlotCount ? equipmentTools[slot] : -1;
    public int NextEquipmentTool(int slot)
    {
        if (slot < 0 || slot >= EquipmentSlotCount) return -1;
        var group = EquipmentGroups[slot];
        int current = System.Array.IndexOf(group, equipmentTools[slot]);
        for (int i = 1; i <= group.Length; i++)
        {
            int next = group[(current + i) % group.Length];
            if (HasTool(next) && HasModel(next)) return next;
        }
        // A custom tool can still be kept in any slot.
        return HasTool(equipmentTools[slot]) ? equipmentTools[slot] : -1;
    }
    public bool AssignEquipment(int slot, int toolId)
    {
        if (slot < 0 || slot >= EquipmentSlotCount || toolId != -1 && (!HasTool(toolId) || !HasModel(toolId))) return false;
        for (int i = 0; i < EquipmentSlotCount; i++) if (toolId >= 0 && equipmentTools[i] == toolId) equipmentTools[i] = -1;
        equipmentTools[slot] = toolId;
        return true;
    }
    public void StoreTool(int toolId)
    {
        for (int i = 0; i < EquipmentSlotCount; i++) if (equipmentTools[i] == toolId) equipmentTools[i] = -1;
        if (SelectedSlot == toolId && tool != null) tool.SetEquipped(false);
    }
    public int[] CaptureEquipment() => System.Array.ConvertAll(equipmentTools, id => HasTool(id) ? id : -1);
    public static bool ValidEquipment(int[] slots, bool[] tools) => slots == null ||
        (slots.Length == EquipmentSlotCount && System.Array.TrueForAll(slots, id => id == -1 || id >= 0 && id < tools.Length && id != 4 && tools[id]) &&
         (slots[0] < 0 || slots[0] != slots[1] && slots[0] != slots[2]) && (slots[1] < 0 || slots[1] != slots[2]));
    public bool HasTool(int slot) => IsUsableTool(slot) && owned[slot];
    public bool HasModel(int slot) => IsUsableTool(slot) && slot < toolModels.Length && toolModels[slot] != null;

    public void ResetInventory()
    {
        System.Array.Clear(owned, 0, owned.Length);
        SelectedSlot = 0;
        equipmentTools[0] = 0; equipmentTools[1] = 1; equipmentTools[2] = 2;
        if (tool != null) tool.ResetInventory();
        HideModels();
        if (tool != null)
        {
            tool.heldTool = HasModel(0) ? toolModels[0] : null;
            tool.ResetGesture();
        }
    }

    public void GrantTool(int slot)
    {
        if (!HasModel(slot)) return;
        bool acquired = !owned[slot];
        owned[slot] = true;
        if (acquired && (slot == 5 || IsPoweredTool(slot)))
        {
            var group = EquipmentGroups[slot == 5 ? 0 : 1];
            int tier = System.Array.IndexOf(group, slot);
            int equipped = System.Array.FindIndex(equipmentTools, id => System.Array.IndexOf(group, id) >= 0);
            if (equipped >= 0 && System.Array.IndexOf(group, equipmentTools[equipped]) < tier)
                AssignEquipment(equipped, slot);
        }
        if (System.Array.IndexOf(equipmentTools, slot) < 0)
            for (int i = 0; i < EquipmentSlotCount; i++) if (!HasTool(equipmentTools[i])) { AssignEquipment(i, slot); break; }
        SelectSlot(slot);
    }

    public bool SelectSlot(int slot)
    {
        if (!IsUsableTool(slot)) return false;
        // No equip sound when switching or picking up a tool (user 2026-11-26).
        if (tool != null) tool.SetEquipped(false);
        HideModels();
        SelectedSlot = slot;
        if (tool != null) tool.heldTool = HasModel(slot) ? toolModels[slot] : null;
        if (!HasTool(slot)) return false;

        if (tool != null) tool.SetEquipped(true);
        return true;
    }

    public string UpgradeSummary(int slot)
    {
        if (slot == WateringCan) return "좌클릭 물 주기 · 30초 후 재성장";
        if (slot == Chainsaw) return "거대 나무 가까이에서 좌클릭 유지";
        if (slot == 1) return "7m까지 · 기본 채굴";
        if (slot == 6) return "13m까지 · 누르고 채굴 · 타격 ×" + efficiencies[slot] + " · 반경 1m";
        if (slot == 7) return "20m까지 · 타격 ×" + efficiencies[slot] + " · 반경 2m";
        if (slot == 5) return "나무 타격 ×" + efficiencies[slot];
        return slot == 2 ? "작물 수확" : "목공 작업";
    }
    public bool CanChop => HasTool(SelectedSlot) && (SelectedSlot == 0 || SelectedSlot == 5);
    public bool CanWork(ForestWorkTree.WorkKind kind)
    {
        if (!HasTool(SelectedSlot)) return false;
        switch (kind)
        {
            case ForestWorkTree.WorkKind.Tree: return CanChop;
            case ForestWorkTree.WorkKind.Ore: return SelectedSlot == 1;
            case ForestWorkTree.WorkKind.Soil: return SelectedSlot == 2;
            case ForestWorkTree.WorkKind.Carpentry: return SelectedSlot == 3;
            case ForestWorkTree.WorkKind.Digging: return SelectedSlot == 1;
            default: return false;
        }
    }

    private void HideModels()
    {
        foreach (var model in toolModels)
            if (model != null) model.SetActive(false);
    }

    public static bool ValidSavedToolCount(int length) => length == 8 || length == 9 || length == SlotCount;
    public bool[] CaptureOwned() => (bool[])owned.Clone();
    public void Restore(bool[] saved, int selected, bool equipped, int[] slots = null)
    {
        ResetInventory();
        if (saved == null || !ValidSavedToolCount(saved.Length)) return;
        System.Array.Copy(saved, owned, saved.Length);
        if(owned[4]){owned[1]=true;owned[4]=false;}
        if(selected==4)selected=1;
        if(selected==3)selected=owned[2]?2:owned[1]?1:0;
        for (int i = 0; i < EquipmentSlotCount; i++)
        {
            foreach (int id in EquipmentGroups[i]) if (HasTool(id)) equipmentTools[i] = id;
            // Legacy saves without a layout: the held tool stays on its own slot instead of the group's highest tool.
            if (System.Array.IndexOf(EquipmentGroups[i], selected) >= 0 && HasTool(selected)) equipmentTools[i] = selected;
        }
        if (slots != null && ValidEquipment(slots, saved)) System.Array.Copy(slots, equipmentTools, EquipmentSlotCount);
        for (int i = 0; i < EquipmentSlotCount; i++) if (!HasTool(equipmentTools[i])) equipmentTools[i] = -1;
        if (tool != null && owned[0]) tool.interaction?.RestoreAxeOwnership(true);
        SelectSlot(Mathf.Clamp(selected, 0, SlotCount - 1));
        if (tool != null) tool.SetEquipped(equipped);
    }
}
