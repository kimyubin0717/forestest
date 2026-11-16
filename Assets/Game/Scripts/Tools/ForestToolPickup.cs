using UnityEngine;

public sealed class ForestToolPickup : MonoBehaviour
{
    public string displayName = "도끼";
    public bool Collected { get; private set; }
    public bool Collect(ForestFirstPersonTool player)
    {
        if (Collected || player == null) return false;
        Collected = true;
        player.AcquireAxe();
        gameObject.SetActive(false);
        return true;
    }
    public void ResetPickup() { Collected = false; gameObject.SetActive(true); }
    public void RestoreCollected(bool collected) { Collected = collected; gameObject.SetActive(!collected); }
}
