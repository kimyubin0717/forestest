using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Map-only component. Class name is retained for existing scene/test references.
public sealed class ForestVillageOverlay : MonoBehaviour
{
    public ForestGameUI ui;
    public bool MapOpen { get; private set; }
    public static readonly Rect MapBounds=new Rect(-210,-125,380,380);
    private ForestNpc[] residents=new ForestNpc[0];
    private float nextRefresh;
    private Texture2D map,arrow;
    public void ToggleMap(){if(ui!=null&&ui.game!=null&&ui.game.IsPlaying)MapOpen=!MapOpen;}
    private void Update()
    {
        if(ui==null||ui.game==null)return;
        if(!ui.game.IsPlaying){MapOpen=false;return;}
        if(Keyboard.current!=null&&Keyboard.current.mKey.wasPressedThisFrame)ToggleMap();
        if(Time.unscaledTime>=nextRefresh)
        {
            var list=new List<ForestNpc>();
            foreach(var npc in FindObjectsByType<ForestNpc>(FindObjectsSortMode.None))if(npc.gameObject.scene==ui.game.gameObject.scene)
            {
                list.Add(npc);

            }
            residents=list.ToArray();nextRefresh=Time.unscaledTime+1;
        }
    }
    public static Vector2 MapPoint(Vector3 position,Rect bounds,Rect area)=>new Vector2(Mathf.Lerp(area.xMin,area.xMax,Mathf.InverseLerp(bounds.xMin,bounds.xMax,position.x)),Mathf.Lerp(area.yMax,area.yMin,Mathf.InverseLerp(bounds.yMin,bounds.yMax,position.z)));
    private void LoadImages()
    {
        if(map==null)map=Resources.Load<Texture2D>("Maps/VillageTopView");
        if(arrow!=null)return;
        arrow=new Texture2D(24,24,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear};
        for(int y=0;y<24;y++)for(int x=0;x<24;x++)
        {float width=(23-y)*.4f;bool inside=y>=3&&Mathf.Abs(x-11.5f)<=width&&(y>=10||Mathf.Abs(x-11.5f)>3);arrow.SetPixel(x,y,inside?new Color(.85f,.12f,.12f):Color.clear);}
        arrow.Apply();
    }
    public void Render()
    {
        var game=ui.game;if(game==null||!game.IsPlaying||game.player==null)return;
        if(!MapOpen){ui.WorldText(new Rect(16,80,250,20),"M 지도 · ! 부탁 있음 · ? 완료 보고",12);return;}
        LoadImages();ui.Card(new Rect(16,86,268,306));ui.Text(30,94,240,24,"마을 지도",ui.Label(16,ui.White));
        ui.Text(205,96,64,22,"M 닫기",ui.Label(11,ui.Muted,TextAnchor.MiddleRight));
        var area=new Rect(30,126,240,240);ui.Panel(area,new Color(.78f,.86f,.72f));
        if(map!=null)GUI.DrawTexture(area,map,ScaleMode.StretchToFill,false);
        var places=new[]{("마을",new Vector3(0,0,-19)),("숲",new Vector3(-150,0,0)),("농장",new Vector3(106,0,0)),("광산",new Vector3(0,0,167)),("집",new Vector3(0,0,-99))};
        foreach(var place in places)
        {var p=MapPoint(place.Item2,MapBounds,area);var box=new Rect(Mathf.Clamp(p.x-21,area.x,area.xMax-42),p.y-20,42,17);ui.Panel(box,new Color(.98f,.98f,.91f,.94f));ui.Text(box.x,box.y,box.width,box.height,place.Item1,ui.Label(11,ui.White,TextAnchor.MiddleCenter));}
        foreach(var npc in residents)if(npc!=null)
        {var dot=MapPoint(npc.transform.position,MapBounds,area);ui.Panel(new Rect(dot.x-2,dot.y-2,4,4),new Color(.12f,.28f,.38f));}
        var player=MapPoint(game.player.transform.position,MapBounds,area);var matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(game.player.transform.eulerAngles.y,player);GUI.DrawTexture(new Rect(player.x-7,player.y-7,14,14),arrow);GUI.matrix=matrix;
        ui.Text(32,369,236,18,"빨강: 내 방향   ·   파랑: 주민   ·   위: 북쪽",ui.Label(10,ui.White));
    }
    private void OnDestroy(){if(arrow!=null)Destroy(arrow);}
}
