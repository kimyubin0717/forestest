using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestResourceYield : MonoBehaviour
{
    public ForestResource item;
    public int amount=3;
    public bool directToInventory;
    public GameObject dropPrefab;
    public void Drop(ForestGameSession game)
    {
        int remaining = amount;
        if (directToInventory && game != null && game.resources != null)
        {
            remaining -= game.resources.Add(item, remaining);
            if (remaining <= 0) { game.Notify(ForestResourceInventory.Name(item) + " +" + amount); return; }
        }
        Vector3 point = transform.position;
        RaycastHit floor;
        if (Physics.Raycast(point + Vector3.up * 3, Vector3.down, out floor, 15, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) point.y = floor.point.y;
        ForestResourcePickup.Spawn(game, item, remaining, point, dropPrefab);
    }
}
