using UnityEngine;

[CreateAssetMenu(menuName="Forest/광석 정의")]
public sealed class ForestVoxelOreDefinition : ScriptableObject
{
    public string oreId="iron", displayName="철광석";
    public GameObject prefab;
    [Range(0,1)] public float probability=.65f;
    public Vector2 depthRange=new Vector2(1,10), scaleRange=new Vector2(.35f,.6f), yawRange=new Vector2(0,360);
    [Min(1)] public int durability=3, requiredTier=2, reward=3;
    public ForestResource item=ForestResource.IronOre;
    [Min(0)] public int salePrice=80;
    public bool Valid => !string.IsNullOrWhiteSpace(oreId)&&probability>=0&&probability<=1&&ForestVoxelField.Finite(probability)&&
        ForestVoxelField.Finite(depthRange.x)&&ForestVoxelField.Finite(depthRange.y)&&depthRange.x>=0&&depthRange.y>=depthRange.x&&
        ForestVoxelField.Finite(scaleRange.x)&&ForestVoxelField.Finite(scaleRange.y)&&scaleRange.x>=.15f&&scaleRange.y>=scaleRange.x&&scaleRange.y<=1&&
        ForestVoxelField.Finite(yawRange.x)&&ForestVoxelField.Finite(yawRange.y)&&yawRange.y>=yawRange.x&&
        durability>0&&durability<=10000&&requiredTier>=1&&requiredTier<=5&&reward>0&&reward<=64&&salePrice>=0&&(int)item>=0&&(int)item<ForestMarket.ItemCount;
}
