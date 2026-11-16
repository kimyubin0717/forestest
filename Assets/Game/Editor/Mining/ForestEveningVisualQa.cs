using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class ForestEveningVisualQa
{
    private static ForestGameSession Game=>UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
    private static int previousSize=-1;
    public static void ViewSize(int width,int height)
    {
        var assembly=typeof(Editor).Assembly;var type=assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(type).GetProperty("instance").GetValue(null);
        var group=type.GetMethod("GetGroup").Invoke(singleton,new object[]{0});
        var sizeType=assembly.GetType("UnityEditor.GameViewSize");var kind=assembly.GetType("UnityEditor.GameViewSizeType");
        int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);int selected=-1;
        for(int i=0;i<count;i++)
        {var size=group.GetType().GetMethod("GetGameViewSize").Invoke(group,new object[]{i});if((int)sizeType.GetProperty("width").GetValue(size)==width&&(int)sizeType.GetProperty("height").GetValue(size)==height){selected=i;break;}}
        if(selected<0){var size=Activator.CreateInstance(sizeType,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new object[]{Enum.Parse(kind,"FixedResolution"),width,height,"Forest QA "+width+"x"+height},null);group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});selected=count;}
        var view=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"),false,"Game",false);
        var property=view.GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
        if(previousSize<0)previousSize=(int)property.GetValue(view);property.SetValue(view,selected);view.Repaint();EditorApplication.QueuePlayerLoopUpdate();
    }
    public static void Map()
    {
        var game=Game;game.StartGame();game.player.enabled=false;game.view.enabled=false;
        if(!UnityEngine.Object.FindFirstObjectByType<ForestGameUI>().village.MapOpen)UnityEngine.Object.FindFirstObjectByType<ForestGameUI>().village.ToggleMap();
        ViewSize(1280,720);
    }
    public static void Npc(bool ready)
    {
        var game=Game;var npc=UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).First(n=>n.displayName.Contains("나루"));
        var overlay=UnityEngine.Object.FindFirstObjectByType<ForestVillageOverlay>();if(overlay.MapOpen)overlay.ToggleMap();
        game.player.ResetPosition(npc.transform.position-npc.transform.forward*2.7f,Quaternion.LookRotation(npc.transform.forward));
        var camera=game.tool.viewCamera;camera.transform.LookAt(npc.transform.position+Vector3.up*1.8f);
        var task=game.quests.Get("Q001");task.accepted=ready;task.completed=false;
        if(ready){game.quests.Record("leader");game.quests.Record("ledger");game.quests.Record("equip");}
        foreach(var marker in npc.GetComponentsInChildren<ForestNpcQuestMarker>())marker.Refresh();
        ViewSize(1280,720);
    }
    public static string Mine(bool dig)
    {
        var game=Game;var mine=game.expedition.mine;var world=mine.continuousTerrain.terrain;
        if(!dig)
        {
            game.inventory.SelectSlot(1);game.player.ResetPosition(mine.entrance.position+mine.entrance.forward*.8f-Vector3.up*.2f,mine.entrance.rotation);
            world.PrepareLanding(game.player.transform.position);game.tool.viewCamera.transform.LookAt(game.player.transform.position+mine.entrance.forward*1.2f-Vector3.up*.3f);
        }
        var camera=game.tool.viewCamera;var ray=new Ray(camera.transform.position,camera.transform.forward);
        float distance=float.PositiveInfinity;RaycastHit nearest=default;
        foreach(var chunk in world.GetComponentsInChildren<ForestVoxelChunk>())if(chunk.GetComponent<Collider>().Raycast(ray,out var hit,8)&&hit.distance<distance){distance=hit.distance;nearest=hit;}
        string first=Physics.Raycast(ray,out var actual,8)?actual.collider.name+" "+actual.point:"none";
        if(float.IsInfinity(distance))return "No ground hit; first collider="+first;
        if(dig){if(!world.Dig(nearest.point-nearest.normal*.2f,.85f,2))throw new Exception("Basic pickaxe dig failed");}
        var message="Ground="+nearest.point+" distance="+distance+" first collider="+first+" edited="+dig;
        Directory.CreateDirectory("Verification/EveningFixes");File.WriteAllText("Verification/EveningFixes/"+(dig?"dig-after":"dig-before")+".txt",message);return message;
    }
    public static void RestoreView()
    {
        if(previousSize>=0)
        {var type=typeof(Editor).Assembly.GetType("UnityEditor.GameView");var view=EditorWindow.GetWindow(type,false,"Game",false);type.GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(view,previousSize);previousSize=-1;}
    }
}
