using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;

public static class ForestStoryFilmSetup
{
    private static TimelineAsset film;
    private static ForestStoryTrack track;
    private static double time;
    [MenuItem("Forest/Story/Author opening and ending Timelines")]
    public static void Apply()
    {
        if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Edit mode required");
        Directory.CreateDirectory("Assets/Game/Resources/Story/Films");
        Begin("Opening");
        Shot("창문 · 생활의 시작",3, W, V(3,3.6f,-90.8f),V(2.6f,3.5f,-91.4f),V(1,2.6f,-95.7f),50,"Opening",0);
        Shot("나루 · 문턱의 인사",4,N,V(.9f,1.65f,3.1f),V(.75f,1.65f,2.9f),V(0,1.45f,0),52,"Opening",1);
        Shot("방과 빈자리",3,W,V(2.8f,2.8f,-97.7f),V(2.6f,2.8f,-97.8f),V(-1,2.1f,-100.4f),58,"Opening",2);
        Portrait("나루 · 소개",4,N,"Opening",3);
        Portrait("장부의 비용",6,N,"Opening",4);
        Shot("문턱 · 질문",3,W,V(3.3f,3.05f,-98.55f),V(3.15f,3.05f,-98.55f),V(.6f,2.7f,-98.6f),58,"Opening",5);
        Portrait("재촉하지 않는 약속",6,N,"Opening",6);
        Shot("첫 걸음 · 플레이 시점",7,ForestStoryShot.Anchor.StartView,V(.15f,.04f,-.12f),Vector3.zero,V(0,0,12),70,"Opening",8);
        End();
        Begin("EndingA");
        Shot("스스로 남긴 이름",5,W,V(7.7f,3.1f,-6.3f),V(7.55f,3,-6.5f),V(7,1.9f,-8),48,"A",1);
        Portrait("나루 · 이웃",5,N,"A",2);
        Portrait("도리 · 네 집의 가구",5,ForestStoryShot.Anchor.Dori,"A",3);
        Portrait("봄 · 내일의 밭",5,ForestStoryShot.Anchor.Bom,"A",4);
        Portrait("피코 · 이름",4,ForestStoryShot.Anchor.Pico,"A",5);
        Portrait("물음",2,ForestStoryShot.Anchor.Pico,"A",6);
        Portrait("주소가 된 이름",3,ForestStoryShot.Anchor.Pico,"A",7);
        Shot("오프닝과 같은 창문",5,W,V(3,3.6f,-90.8f),V(2.6f,3.5f,-91.4f),V(1,2.6f,-95.7f),50,"A",8);
        Shot("돌아올 집",5,W,V(2.6f,3.5f,-91.4f),V(2.3f,3.4f,-91.9f),V(1,2.6f,-95.7f),50,"A",9);
        Shot("이 마을의 이웃",4,W,V(2.3f,3.4f,-91.9f),V(2.3f,3.4f,-91.9f),V(1,2.6f,-95.7f),50,"A",10);
        End();
        Begin("EndingB");
        Shot("마지막 줄 뒤의 정적",4,W,V(.9f,-41.9f,157.5f),V(.75f,-41.95f,157.3f),V(0,-43.05f,154.9f),48,"B",0);
        Shot("기록에 없는 물음",6,W,V(-1.25f,-42.5f,157.4f),V(-1.1f,-42.5f,157.2f),V(0,-43.05f,154.9f),52,"B",1);
        Shot("그대로인 통로",5,W,V(0,-42.6f,156.7f),V(.15f,-42.6f,157),V(0,-42.4f,165.2f),58,"B",2);
        Shot("익숙한 집",7,W,V(3,3.6f,-90.8f),V(2.6f,3.5f,-91.4f),V(1,2.6f,-95.7f),50,"B",3);
        Shot("다음 선택",5,W,V(.15f,-42.6f,157),V(.1f,-42.6f,157.3f),V(0,-42.4f,165.2f),58,"B",4);
        Shot("주어진 목적 너머로",4,W,V(.1f,-42.6f,157.3f),V(.1f,-42.6f,157.3f),V(0,-42.4f,165.2f),58,"B",5);
        End(); AssetDatabase.SaveAssets();
    }
    private static ForestStoryShot.Anchor W => ForestStoryShot.Anchor.World;
    private static ForestStoryShot.Anchor N => ForestStoryShot.Anchor.Naru;
    private static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    private static void Begin(string id)
    {
        var path="Assets/Game/Resources/Story/Films/"+id+".playable";
        film=AssetDatabase.LoadAssetAtPath<TimelineAsset>(path);
        if(film!=null)throw new System.InvalidOperationException("Existing authored Timeline preserved: "+path);
        film=ScriptableObject.CreateInstance<TimelineAsset>();film.name=id;film.editorSettings.frameRate=30;
        AssetDatabase.CreateAsset(film,path);track=film.CreateTrack<ForestStoryTrack>(null,"Camera · subtitle");time=0;
    }
    private static void Portrait(string name,double length,ForestStoryShot.Anchor anchor,string source,int index)
    { Shot(name,length,anchor,V(.8f,1.68f,3.25f),V(.65f,1.68f,3.05f),V(0,1.5f,0),52,source,index); }
    private static void Shot(string name,double length,ForestStoryShot.Anchor anchor,Vector3 from,Vector3 to,Vector3 look,float fov,string source,int index)
    {
        var clip=track.CreateClip<ForestStoryShot>();clip.displayName=name;clip.start=time;clip.duration=length;
        var s=(ForestStoryShot)clip.asset;s.anchor=anchor;s.from=from;s.to=to;s.look=look;s.fieldOfView=fov;s.textSource=source;s.textIndex=index;
        time+=length;
    }
    private static void End(){EditorUtility.SetDirty(film);}
}
