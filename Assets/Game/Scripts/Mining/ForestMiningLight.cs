using UnityEngine;

// A local work light gives freshly cut faces directional shading underground.
public sealed class ForestMiningLight : MonoBehaviour
{
    public ForestGameSession game;
    private Light lamp;
    public static void Ensure(ForestGameSession game)
    {
        if(game==null||game.tool==null||game.tool.viewCamera==null)return;
        var camera=game.tool.viewCamera;
        var existing=camera.GetComponentInChildren<ForestMiningLight>();if(existing!=null){existing.game=game;return;}
        var lamp=new GameObject("Mining work light");lamp.transform.SetParent(camera.transform,false);lamp.transform.localPosition=new Vector3(.25f,.12f,0);lamp.AddComponent<ForestMiningLight>().game=game;
    }
    private void Awake()
    {
        lamp=GetComponent<Light>();if(lamp==null)lamp=gameObject.AddComponent<Light>();lamp.type=LightType.Spot;lamp.range=11;lamp.spotAngle=105;
        lamp.innerSpotAngle=55;lamp.intensity=5;lamp.color=new Color(1,.86f,.68f);lamp.shadows=LightShadows.Soft;
        lamp.shadowBias=.025f;lamp.shadowNormalBias=.08f;lamp.enabled=false;
    }
    private void LateUpdate()
    {
        bool underground=false;
        if(game!=null&&game.player!=null&&(game.IsPlaying||game.State==ForestGameSession.ScreenState.Dialogue))
            foreach(var world in ForestVoxelWorld.For(game))if(world.Contains(game.player.transform.position)){underground=true;break;}
        lamp.enabled=underground;
    }
}
