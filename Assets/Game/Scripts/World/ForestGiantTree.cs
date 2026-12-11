using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestGiantTree : MonoBehaviour
{
    public ForestProduction production;
    private float nextAxeAt;

    public static ForestGiantTree AimedWithAxe(ForestFirstPersonTool tool, out RaycastHit hit)
    {
        hit = default;
        if (tool == null || tool.game == null || !tool.Equipped || !tool.game.CanControl ||
            tool.game.inventory == null || !tool.game.inventory.CanChop || tool.viewCamera == null) return null;
        var camera = tool.viewCamera.transform;
        return Physics.Raycast(camera.position, camera.forward, out hit, 2.25f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? hit.collider.GetComponentInParent<ForestGiantTree>() : null;
    }

    public bool Swing(ForestFirstPersonTool tool, Vector3 point, Vector3 normal)
    {
        if (production == null || tool.game != production.game || !tool.Equipped ||
            !tool.game.CanControl || ForestVehicle.Mounted(tool.game) != null) return false;
        if (tool.game.SelectedSlot != 0 && tool.game.SelectedSlot != 5) return false;
        if (Time.time < nextAxeAt) return true;
        nextAxeAt = Time.time + .24f;
        production.ProduceWood(tool.game.SelectedSlot == 0 ? 1 : production.Catalog.axeLogs, point, normal);
        return true;
    }

    public void ResetContact() => nextAxeAt = 0;
}
