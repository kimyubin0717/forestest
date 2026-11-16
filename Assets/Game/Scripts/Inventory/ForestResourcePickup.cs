using UnityEngine;

public sealed class ForestResourcePickup : MonoBehaviour
{
    public ForestGameSession game;
    public ForestResource item;
    public int amount;
    public GameObject itemModel;
    private float born;
    private Vector3 floor;
    public Vector3 FloorPosition => floor;
    private float nextNotice;
    private Material ownedMaterial;
    private void OnEnable(){born=Time.unscaledTime;floor=transform.position;}
    public static ForestResourcePickup Spawn(ForestGameSession game,ForestResource item,int count,Vector3 floor,GameObject prefab=null)
    {
        var go=new GameObject("Drop · "+ForestResourceInventory.Name(item));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,game.gameObject.scene);
        go.transform.position=floor;
        var drop=go.AddComponent<ForestResourcePickup>();drop.game=game;drop.item=item;drop.amount=count;drop.floor=floor;
        // Resolve the same asset after checkpoint restore and inventory drops.
        int mineral = (int)item - (int)ForestResource.Coal;
        if (prefab == null && game.expedition != null && game.expedition.mineralModels != null &&
            mineral >= 0 && mineral < game.expedition.mineralModels.Length)
            prefab = game.expedition.mineralModels[mineral];
        if (prefab == null && game.trees != null)
            foreach (var target in game.trees)
            {
                var yield = target != null ? target.GetComponent<ForestResourceYield>() : null;
                if (yield != null && yield.item == item && yield.dropPrefab != null) { prefab = yield.dropPrefab; break; }
            }
        GameObject model;
        if(prefab!=null){model=Instantiate(prefab,go.transform);model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;model.transform.localScale=Vector3.one*.3f;}
        else{model=GameObject.CreatePrimitive(item==ForestResource.Stone?PrimitiveType.Sphere:PrimitiveType.Cube);model.transform.SetParent(go.transform,false);model.transform.localScale=item==ForestResource.Wood?new Vector3(.26f,.12f,.12f):Vector3.one*.18f;}
        foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
        if(prefab==null){var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.SetColor("_BaseColor",ForestResourceInventory.ColorOf(item));model.GetComponent<Renderer>().sharedMaterial=mat;drop.ownedMaterial=mat;}
        drop.itemModel=model;return drop;
    }
    private void Update()
    {
        if(game==null||!game.IsPlaying)return;
        transform.position=floor+Vector3.up*(.20f+Mathf.Sin(Time.time*3f)*.035f);
        if(itemModel!=null)itemModel.transform.Rotate(0,45f*Time.deltaTime,0);
        if(Time.unscaledTime-born>.65f&&game.player!=null&&Vector3.Distance(game.player.transform.position+Vector3.up*.3f,transform.position)<1.65f)TryCollect();
    }
    public int TryCollect()
    {
        if(game==null||game.resources==null||amount<=0)return 0;
        int accepted=game.resources.Add(item,amount);amount-=accepted;
        if(accepted>0&&item==ForestResource.Wood)game.quests?.Record("woodcollected");
        if(accepted>0)game.Notify(ForestResourceInventory.Name(item)+" +"+accepted+" · I 가방");
        else if(Time.unscaledTime>nextNotice){game.Notify("가방이 가득 찼습니다 · I로 정리하세요");nextNotice=Time.unscaledTime+2;}
        if(amount==0){gameObject.SetActive(false);if(Application.isPlaying)Destroy(gameObject);else DestroyImmediate(gameObject);}
        return accepted;
    }
    public static void ClearFor(ForestGameSession game)
    {
        foreach(var drop in FindObjectsByType<ForestResourcePickup>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(drop.game==game){drop.gameObject.SetActive(false);if(Application.isPlaying)Destroy(drop.gameObject);else DestroyImmediate(drop.gameObject);}
    }
    private void OnDestroy(){if(ownedMaterial!=null){if(Application.isPlaying)Destroy(ownedMaterial);else DestroyImmediate(ownedMaterial);}}
}
