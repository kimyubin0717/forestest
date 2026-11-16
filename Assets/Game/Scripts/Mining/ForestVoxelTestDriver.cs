using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Only attached to the standalone test scene; never creates or overwrites a player checkpoint.
public sealed class ForestVoxelTestDriver : MonoBehaviour
{
    public ForestGameSession game;
    public ForestVoxelWorld world;
    private IEnumerator Start()
    {
#if UNITY_EDITOR
        typeof(ForestCheckpoint).GetField("verificationPath",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(game.checkpoint,System.IO.Path.Combine(Application.temporaryCachePath,"forest-free-mining-checkpoint.json"));
#endif
        yield return null;
        game.StartGame();foreach(int slot in new[]{0,2,1,6,7})game.GrantTool(slot);game.inventory.SelectSlot(1);
    }
    private void Update()
    {
        var key=Keyboard.current;if(key==null)return;
        string path=System.IO.Path.Combine(Application.temporaryCachePath,"forest-free-mining-checkpoint.json");
        if(key.f5Key.wasPressedThisFrame){bool ok=ForestCheckpoint.TryWrite(path,game.checkpoint.Capture("자유 채굴 테스트"),out string error);game.Notify(ok?"테스트 저장 완료":error);}
        if(key.f9Key.wasPressedThisFrame&&ForestCheckpoint.TryRead(path,out var saved,out _))game.checkpoint.Apply(saved,out _);
        if(key.homeKey.wasPressedThisFrame)world.ReturnToSafety();
    }
    private void OnGUI()
    {
        GUI.Box(new Rect(8,8,640,110),"자유 채굴 테스트 · 기존 도구 접촉 사용\nWASD 이동 · 마우스 도구 조작 · 1/2/3 장비 · Home 지상 귀환\nF5 테스트 파일 저장 · F9 복원 · Esc 커서 해제\n마지막 굴착 "+world.LastEditMilliseconds.ToString("F1")+"ms · 청크 재생성 누적 "+world.RebuildCount);
        if(!game.CanControl&&GUI.Button(new Rect(20,125,200,35),"테스트 계속하기"))game.Resume();
        if(!game.CanControl)
        {
            if(GUI.Button(new Rect(230,125,130,35),"곡괭이")){game.inventory.SelectSlot(1);game.Resume();}
            if(GUI.Button(new Rect(370,125,130,35),"일반 드릴")){game.inventory.SelectSlot(6);game.Resume();}
            if(GUI.Button(new Rect(510,125,130,35),"폭발 드릴")){game.inventory.SelectSlot(7);game.Resume();}
        }
        GUI.Label(new Rect(20,170,640,30),"철광석 보유: "+game.resources.Count(ForestResource.IronOre)+" · "+game.Notice);
    }
}
