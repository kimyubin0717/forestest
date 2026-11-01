using UnityEngine;

public sealed class ForestMerchant : MonoBehaviour
{
    public string merchantName="도구 상인 · 로빈";
    public bool CanTrade(ForestGameSession game)=>isActiveAndEnabled&&game!=null&&game.player!=null&&Vector3.Distance(game.player.transform.position,transform.position)<3.6f;
    public static ForestMerchant Focused(ForestGameSession game)
    {
        if(game==null||game.tool==null||game.tool.viewCamera==null)return null;
        var c=game.tool.viewCamera.transform;RaycastHit hit;
        if(!Physics.Raycast(c.position,c.forward,out hit,3.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return null;
        var merchant=hit.collider.GetComponentInParent<ForestMerchant>();
        return merchant!=null&&merchant.CanTrade(game)?merchant:null;
    }
}
