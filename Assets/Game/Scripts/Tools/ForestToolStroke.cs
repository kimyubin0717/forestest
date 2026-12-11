using UnityEngine;

/// <summary>마우스 궤적을 한 번의 휘두르기로 묶고 실제 도구 접촉에만 작업 타격을 전달합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestToolStroke : MonoBehaviour
{
    [Header("드래그해서 연결 · 같은 플레이어")]
    [Tooltip("같은 GameObject의 ForestFirstPersonTool을 넣으세요. 비어 있으면 같은 오브젝트에서 찾습니다.")]
    public ForestFirstPersonTool tool;

    private Vector2 strokeDirection;
    private float strokeTravel;
    private float lastGestureTime;
    private int strokeId;
    private bool strokeHit;

    private void Awake()
    {
        if (tool == null) tool = GetComponent<ForestFirstPersonTool>();
    }

    public void ResetGesture()
    {
        strokeId++;
        strokeHit = false;
        strokeTravel = 0f;
        strokeDirection = Vector2.zero;
    }

    public void ProcessGesture(Vector2 delta)
    {
        if (tool == null || tool.game == null || !tool.game.CanControl || ForestVehicle.Mounted(tool.game) != null || tool.game.SelectedSlot >= 6 || delta.sqrMagnitude < 1f)
            return;

        if (tool.IsOverheadTool)
        {
            if (Mathf.Abs(delta.y) < 1f || Mathf.Abs(delta.y) < Mathf.Abs(delta.x) * .5f)
                return;
            delta = new Vector2(0f, delta.y);
        }

        Vector2 direction = delta.normalized;
        if (Time.unscaledTime - lastGestureTime > .22f || Vector2.Dot(direction, strokeDirection) < -.25f)
            ResetGesture();

        strokeDirection = direction;
        lastGestureTime = Time.unscaledTime;
        strokeTravel += delta.magnitude;
        if (strokeHit || strokeTravel < tool.minimumStrokePixels) return;

        // 내리찍기 도구는 올리는 동작으로 준비하고 아래로 내리는 동작에만 타격합니다.
        if (tool.IsOverheadTool && delta.y >= 0f) return;

        ForestToolContactLimiter contact = tool.contactLimiter;
        // A swing through air is silent: tools only sound when they meet a tree, ore/soil or crop (user 2026-11-25).
        if (contact == null || !contact.Blocked || contact.ContactCollider == null) return;

        var giant = contact.ContactCollider.GetComponentInParent<ForestGiantTree>();
        if (giant != null && giant.Swing(tool, contact.ContactPoint, contact.ContactNormal))
        {
            strokeHit = true;
            return;
        }
        if (ForestVoxelMining.TryHit(tool.game, contact.ContactCollider, contact.ContactPoint)) { strokeHit = true; return; }
        var cell = contact.ContactCollider.GetComponentInParent<ForestDigCell>();
        if (cell != null)
        {
            strokeHit = true;
            bool worked = cell.TryWork(ForestDigCell.HeldTier(tool.game), 1);
            if (!worked) tool.game.Notify("T" + cell.requiredTier + " 굴착 장비가 필요합니다");
            ForestWorkEffects.Play(ForestWorkEffects.Effect.Soil, contact.ContactPoint, contact.ContactNormal, worked ? 1f : .35f);
            return;
        }
        ForestWorkTree target = contact.ContactCollider.GetComponentInParent<ForestWorkTree>();
        if (target == null)
        {
            if (tool.IsPickaxe) ForestVoxelMining.HintDigElsewhere(tool.game);
            strokeHit = true;
            return;
        }

        // A sweep can overlap a target and the wall in front of it in the same frame.
        if (tool.viewCamera != null)
        {
            Vector3 eye = tool.viewCamera.transform.position;
            Vector3 towardContact = contact.ContactPoint - eye;
            if (Physics.Raycast(eye, towardContact.normalized, out var first, towardContact.magnitude + .025f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                first.collider.GetComponentInParent<ForestWorkTree>() != target)
            {
                strokeHit = true;
                return;
            }
        }

        if (!target.CanUseSelectedTool)
        {
            tool.game.Notify(target.DisplayName + "에는 " + target.RequiredTool + "를 사용하세요");
            strokeHit = true;
            EmitFeedback(contact, target, false);
        }
        else if (tool.game.SelectedSlot == 2 && target.GetComponent<ForestCropWork>() is ForestCropWork crop &&
            tool.game.production != null && tool.game.production.HarvestWithHoe(crop.plant))
        {
            strokeHit = true;
        }
        else if (target.TryHit(strokeId))
        {
            strokeHit = true;
            EmitFeedback(contact, target, true);
        }
    }

    private void EmitFeedback(ForestToolContactLimiter contact, ForestWorkTree target, bool valid)
    {
        if (tool.feedback != null)
            tool.feedback.Emit(contact.ContactPoint, contact.ContactNormal, target.kind, valid);
    }
}
