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
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) tool.game.NextDialogue();
            return;
        }
        if (tool == null || (tool.game != null && !tool.game.CanControl)) return;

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
            var npc = ForestNpc.Focused(tool.game);
            if (npc != null) { tool.game.OpenDialogue(npc); return; }
            if(tool.game!=null&&ForestMerchant.Focused(tool.game)!=null){tool.game.OpenShop();return;}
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
