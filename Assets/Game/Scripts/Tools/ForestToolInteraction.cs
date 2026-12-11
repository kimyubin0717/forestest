using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>시야에 들어온 바닥 도구를 찾고 E키 획득/장착 입력을 처리합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestToolInteraction : MonoBehaviour
{
    [Header("드래그해서 연결 · 같은 플레이어")]
    [Tooltip("같은 GameObject의 ForestFirstPersonTool을 넣으세요. 비어 있으면 같은 오브젝트에서 찾습니다.")]
    public ForestFirstPersonTool tool;

    public bool OwnsAxe { get; private set; }
    public ForestToolPickup FocusedPickup { get; private set; }

    private void Awake()
    {
        if (tool == null) tool = GetComponent<ForestFirstPersonTool>();
    }

    // ForestFirstPersonTool의 Update에서 호출해 기존 입력 실행 순서를 유지합니다.
    public void Tick()
    {
        if (tool != null && tool.game != null && tool.game.State == ForestGameSession.ScreenState.Dialogue)
        {
            return;
        }
        if (tool == null || (tool.game != null && !tool.game.CanControl)) return;

        if (ForestVehicle.Mounted(tool.game) != null)
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame){var gate=ForestMinePortal.Focused(tool.game);if(gate!=null)gate.Interact();else ForestVehicle.Mounted(tool.game).TryDismount();}
            return;
        }
        if (tool.game != null && tool.game.SelectedSlot == ForestPlayerInventory.WateringCan && tool.Equipped && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (tool.game.production != null && tool.game.production.ToolWater()) return;
            var crop = ForestCropPlant.Focused(tool.game);
            if (crop != null) crop.InteractGrowth(tool.game);
            else tool.game.Notify("빈 밭을 가까이서 바라보고 좌클릭하세요");
            return;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            var giant = ForestGiantTree.AimedWithAxe(tool, out RaycastHit treeHit);
            if (giant != null && giant.Swing(tool, treeHit.point, treeHit.normal)) return;
        }
        FocusedPickup = null;
        if (tool.viewCamera != null && Physics.Raycast(
            tool.viewCamera.transform.position, tool.viewCamera.transform.forward,
            out RaycastHit hit, tool.pickupDistance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            FocusedPickup = hit.collider.GetComponentInParent<ForestToolPickup>();
        }

        if (tool.view == null || !tool.view.CursorCaptured) return;
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            var point = ForestSavePoint.Focused(tool.game);
            if (point != null) { point.Interact(tool.game); return; }
            var door = ForestDoor.Focused(tool.game);
            if (door != null) { door.Interact(tool.game); return; }
            var hiddenDoor = ForestTruthRoom.FocusedDoor(tool.game);
            if (hiddenDoor != null) { hiddenDoor.Interact(); return; }
            var record = ForestRecord.Focused(tool.game);
            if (record != null) { record.Interact(); return; }
            var portal=ForestMinePortal.Focused(tool.game);if(portal!=null){portal.Interact();return;}
            var vehicle = ForestVehicle.Focused(tool.game);
            if (vehicle != null) { if (!vehicle.TryMount()) tool.game.Notify("상점에서 " + vehicle.DisplayName + "를 구매하세요"); return; }
            var npc = ForestNpc.Focused(tool.game);
            if (npc != null) { tool.game.OpenDialogue(npc); return; }
            if(tool.game!=null&&ForestMerchant.Focused(tool.game)!=null){tool.game.OpenShop();return;}
            if (tool.game != null && tool.game.production != null && tool.game.production.Interact(tool.viewCamera != null ? tool.viewCamera.transform : null)) return;
            var plant=ForestCropPlant.Focused(tool.game);if(plant!=null){plant.InteractGrowth(tool.game);return;}
            if (FocusedPickup != null)
            {
                FocusedPickup.Collect(tool);
            }
            else if (tool.game != null ? tool.game.HasTool(tool.game.SelectedSlot) : OwnsAxe)
            {
                tool.SetEquipped(!tool.Equipped);
            }
        }

        if (tool.IsManipulating && Mouse.current != null)
            tool.ApplyGesture(Mouse.current.delta.ReadValue());
    }

    public void AcquireAxe()
    {
        OwnsAxe = true;
        if (tool == null) return;
        if (tool.game != null) tool.game.GrantTool(0);
        else tool.SetEquipped(true);
    }

    public void ResetInventory()
    {
        OwnsAxe = false;
        FocusedPickup = null;
    }
    public void RestoreAxeOwnership(bool value) { OwnsAxe = value; }
}
