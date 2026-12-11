using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ForestMinePortal : MonoBehaviour
{
    public ForestGameSession game;
    public ForestVoxelWorld world;
    public Transform destination;
    public bool returning;
    public string Prompt=>returning?"E · 광산 입구로 돌아가기":"E · 자유 채굴 구역으로 이동";
    public static ForestMinePortal Focused(ForestGameSession game)
    {
        if(game==null||game.tool==null||game.tool.viewCamera==null)return null;var camera=game.tool.viewCamera.transform;
        // A mounted excavator's bucket keeps the seat ~2.4m from walls, so allow a longer reach while riding.
        float reach=ForestVehicle.Mounted(game)!=null?6f:3.2f;
        if(!Physics.Raycast(camera.position,camera.forward,out var hit,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return null;
        var portal=hit.collider.GetComponentInParent<ForestMinePortal>();return portal!=null&&portal.game==game?portal:null;
    }
    public bool Interact()
    {
        if(game==null||!game.CanControl||destination==null||world==null||Focused(game)!=this)return false;
        var ui=Object.FindObjectsByType<ForestGameUI>(FindObjectsSortMode.None).FirstOrDefault(u=>u.game==game);
        return ui!=null?ui.StartTravel(Move):Move();
    }
    private bool Move()
    {
        if(game==null||destination==null||world==null)return false;
        if(!returning)world.PrepareLanding(destination.position);
        Physics.SyncTransforms();
        var vehicle=ForestVehicle.Mounted(game);var controller=vehicle!=null?vehicle.GetComponent<CharacterController>():game.player.GetComponent<CharacterController>();
        Vector3 position=destination.position, center=position+destination.rotation*controller.center;
        float offset=Mathf.Max(0,controller.height*.5f-controller.radius);var physics=game.gameObject.scene.GetPhysicsScene();var overlaps=new Collider[64];
        int count=physics.OverlapCapsule(center+Vector3.up*offset,center-Vector3.up*offset,controller.radius,overlaps,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(count>=overlaps.Length||overlaps.Take(count).Any(c=>!c.transform.IsChildOf(game.player.transform)&&(vehicle==null||!c.transform.IsChildOf(vehicle.transform)))||
            !physics.Raycast(position+Vector3.up*.3f,Vector3.down,out var floor,.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||floor.normal.y<.7f)
        {game.Notify("이동 지점이 막혀 있습니다. 주변 공간을 비워 주세요");return false;}
        if(vehicle!=null){var state=vehicle.Capture();state.position=position;state.rotation=destination.rotation;vehicle.Restore(state);game.player.transform.position=vehicle.seat.position;}
        else game.player.ResetPosition(position,destination.rotation);
        if (!returning) world.LoadAll();
        game.tool.contactLimiter?.ResetContact();
        ForestSounds.Play(ForestSoundId.PortalTravel, pitchJitter: 0f);
        game.Notify(returning?"기존 광산 입구로 돌아왔습니다":"자유 채굴 구역 · Home으로 안전 귀환");return true;
    }
}
