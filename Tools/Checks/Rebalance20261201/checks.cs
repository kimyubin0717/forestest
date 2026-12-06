var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try
{
    var root=new UnityEngine.GameObject("Rebalance focused checks");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
    var shop=root.AddComponent<ForestShop>();shop.sellPrices=new[]{100,300,20,25,30,20,20,25,5,20,20,25,30,500,1000,1000,2000,3000,5000,10000};
    if(shop.SalePrice(ForestResource.Wood)!=1000||shop.SalePrice(ForestResource.Carrot)!=200||shop.SalePrice(ForestResource.Strawberry)!=300||shop.SalePrice(ForestResource.Coal)!=750||shop.SalePrice(ForestResource.Diamond)!=15000||shop.SalePrice(ForestResource.Stone)!=300)throw new System.Exception("Price multipliers");
    if(ForestVoxelMining.DigRadius(5)!=ForestVoxelMining.DigRadius(4)*2)throw new System.Exception("Excavator brush");
    var market=root.AddComponent<ForestMarket>();market.ResetMarket(123);int maxShift=0;bool wider=false;
    for(int day=0;day<128;day++)
    {
        int before=market.Percentage(ForestResource.Carrot);market.AdvanceDay();int after=market.Percentage(ForestResource.Carrot);
        maxShift=System.Math.Max(maxShift,System.Math.Abs(after-before));wider|=after<60||after>160;
        for(int i=0;i<ForestMarket.ItemCount;i++){var item=(ForestResource)i;int n=market.Percentage(item);if(n<ForestMarket.MinimumFor(item)||n>ForestMarket.MaximumFor(item))throw new System.Exception("Market bounds");}
        if(!ForestMarket.IsValid(market.Capture()))throw new System.Exception("Market save rejected");
    }
    if(maxShift<=25||maxShift>40||!wider)throw new System.Exception("Crop volatility did not increase");
    var saved=market.Capture();market.AdvanceDay();string next=UnityEngine.JsonUtility.ToJson(market.Capture());market.Restore(saved);market.AdvanceDay();
    if(next!=UnityEngine.JsonUtility.ToJson(market.Capture()))throw new System.Exception("Market restore changed next day");
    var world=root.AddComponent<ForestVoxelWorld>();world.enabled=false;world.cells=new UnityEngine.Vector3Int(16,16,16);world.spacing=1;world.Initialize();
    var p=new UnityEngine.Vector3(8,6,8);world.Carve(p,ForestVoxelMining.DigRadius(4));
    if(world.Field.Sample(p+UnityEngine.Vector3.right*3)<0||world.Field.Sample(p-UnityEngine.Vector3.up*3)<0)throw new System.Exception("Blast reference invalid");
    world.Initialize();world.Carve(p,ForestVoxelMining.DigRadius(5));
    if(world.Field.Sample(p+UnityEngine.Vector3.right*3)>=0||world.Field.Sample(p-UnityEngine.Vector3.up*3)>=0)throw new System.Exception("Excavator not wider and deeper");
    world.Initialize();var mine=root.AddComponent<ForestSlopedMine>();var continuous=root.AddComponent<ForestContinuousMine>();continuous.mine=mine;continuous.terrain=world;
    var entrance=new UnityEngine.GameObject("probe entrance");entrance.transform.SetParent(root.transform);entrance.transform.position=new UnityEngine.Vector3(8,4,2);
    var door=new UnityEngine.GameObject("probe room");door.transform.SetParent(root.transform);door.transform.position=new UnityEngine.Vector3(8,4,8);
    mine.entrance=entrance.transform;mine.route=new[]{entrance.transform,door.transform};
    var brush=new UnityEngine.Vector3(8,5.3f,3);
    if(continuous.SecretRoomExposed(brush,4))throw new System.Exception("Room detected through solid soil");
    for(float z=3;z<=8;z+=.5f)world.Carve(new UnityEngine.Vector3(8,5.3f,z),1f);
    if(!continuous.SecretRoomExposed(brush,4)||continuous.SecretRoomExposed(new UnityEngine.Vector3(100,5,100),4))throw new System.Exception("Room opening/distance detection");
    world.SetExcavated(true);if(continuous.SecretRoomExposed(brush,4))throw new System.Exception("Duplicate discovery");
    return "PASS prices, unchanged stone, crop bounds/40-point swings/next-day save restore, 4m horizontal+vertical excavation, solid-wall rejection/open-room discovery/far rejection/no duplicate";
}
finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
