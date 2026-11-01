using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestResourceYield : MonoBehaviour
{
    public ForestResource item;
    public int amount=3;
    public GameObject dropPrefab;
    public void Drop(ForestGameSession game)
    {
        Vector3 point=transform.position;
        RaycastHit floor;
        if(Physics.Raycast(point+Vector3.up*3,Vector3.down,out floor,15,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))point.y=floor.point.y;
        ForestResourcePickup.Spawn(game,item,amount,point,dropPrefab);
    }
}
