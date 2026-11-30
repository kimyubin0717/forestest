from pathlib import Path
import json, hashlib

project=Path('C:/work/forest')
base=Path(__file__).parent
files={}
def new(path,text):
    assert not (project/path).exists(),path
    files[path]=text.strip()+'\n'
def edit(path,changes):
    text=(project/path).read_text(encoding='utf-8-sig')
    for old,new in changes:
        assert text.count(old)==1,(path,old[:100],text.count(old))
        text=text.replace(old,new)
    files[path]=text

new('Assets/Game/Scripts/World/ForestInteractionFocus.cs',r'''
using System;
using UnityEngine;

public static class ForestInteractionFocus
{
    public static T Find<T>(ForestGameSession game) where T : Component
    {
        if (game == null || !game.IsPlaying || game.tool == null || game.tool.viewCamera == null) return null;
        var camera = game.tool.viewCamera.transform;
        var hits = Physics.RaycastAll(camera.position, camera.forward, 3.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (game.player != null && hit.transform.IsChildOf(game.player.transform)) continue;
            var target = hit.collider.GetComponentInParent<T>();
            if (target != null) return target;
            if (!hit.collider.isTrigger) break;
        }
        return null;
    }
}
''')
new('Assets/Game/Scripts/World/ForestDoor.cs',r'''
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestDoor : MonoBehaviour
{
    public Rigidbody hinge;
    public BoxCollider doorway;
    public Collider leaf;
    public bool IsOpen { get; private set; }
    private Quaternion closed;
    private void Awake() { closed = hinge.transform.localRotation; }
    public string Prompt => IsOpen ? "E · 집 문 닫기" : "E · 집 문 열기";
    public static ForestDoor Focused(ForestGameSession game) => ForestInteractionFocus.Find<ForestDoor>(game);
    public bool Interact(ForestGameSession game)
    {
        if (!isActiveAndEnabled || game == null || !game.IsPlaying || game.player == null ||
            Vector3.Distance(leaf.ClosestPoint(game.player.transform.position), game.player.transform.position) > 3.5f) return false;
        var player = game.player.GetComponent<CharacterController>();
        if (IsOpen && player != null && doorway.bounds.Intersects(player.bounds))
        { game.Notify("문에서 한 걸음 비켜서 닫아 주세요"); return false; }
        IsOpen = !IsOpen; return true;
    }
    private void FixedUpdate()
    {
        Quaternion target = Quaternion.AngleAxis(IsOpen ? -90f : 0f, Vector3.up) * hinge.transform.parent.rotation * closed;
        hinge.MoveRotation(Quaternion.RotateTowards(hinge.rotation, target, 200f * Time.fixedDeltaTime));
    }
}
''')
new('Assets/Game/Scripts/Save/ForestSavePoint.cs',r'''
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestSavePoint : MonoBehaviour
{
    public enum SaveKind { Fountain, Bed }
    public SaveKind kind;
    public string displayName;
    public Collider interactionCollider;
    public Transform respawnPoint;
    public Transform bedView;
    private ForestGameSession sleepingGame;
    public string Prompt => kind == SaveKind.Bed ? "E · 침대에서 자기 · 다음 날 아침 / 자동 저장" : "E · 분수대에서 저장";
    public static ForestSavePoint Focused(ForestGameSession game) => ForestInteractionFocus.Find<ForestSavePoint>(game);
    public bool InRange(ForestGameSession game) => isActiveAndEnabled && game != null && game.player != null &&
        game.gameObject.scene == gameObject.scene && interactionCollider != null && respawnPoint != null &&
        Vector3.Distance(interactionCollider.ClosestPoint(game.player.transform.position), game.player.transform.position) <= 3.5f;
    public bool IsSleepingFor(ForestGameSession game) => sleepingGame == game && game != null && game.State == ForestGameSession.ScreenState.Sleeping;
    public void Interact(ForestGameSession game)
    {
        if (game == null || !game.IsPlaying || !InRange(game) || game.checkpoint == null) return;
        if (kind == SaveKind.Fountain) game.checkpoint.SaveAt(this);
        else if (kind == SaveKind.Bed && sleepingGame == null && bedView != null) StartCoroutine(Sleep(game));
    }
    private IEnumerator Sleep(ForestGameSession game)
    {
        sleepingGame = game;
        var pivot = game.view.cameraPivot;
        Vector3 position = pivot.localPosition;
        Quaternion rotation = pivot.localRotation;
        bool saved = false;
        game.BeginSleep();
        try
        {
            pivot.SetPositionAndRotation(bedView.position, bedView.rotation);
            saved = game.checkpoint.SaveAt(this);
            if (saved) yield return new WaitForSecondsRealtime(1.1f);
        }
        finally
        {
            pivot.localPosition = position; pivot.localRotation = rotation;
            if (saved)
            {
                game.player.ResetPosition(respawnPoint.position, respawnPoint.rotation);
                game.view.pitch = 6f; game.view.ApplyLookDelta(Vector2.zero);
                game.Notify("푹 쉬었습니다 · 다음 날 오전 8시 · 자동 저장 완료");
            }
            sleepingGame = null;
            if (game.State == ForestGameSession.ScreenState.Sleeping) game.Resume();
        }
    }
}
''')
edit('Assets/Game/Scripts/Core/ForestGameSession.cs',[
 ('Inventory, Dialogue }','Inventory, Dialogue, Sleeping }'),
 ('    public void Pause() { SetScreen(ScreenState.Pause); }','    public void BeginSleep() { if (IsPlaying) SetScreen(ScreenState.Sleeping); }\n    public void Pause() { SetScreen(ScreenState.Pause); }')])
p='Assets/Game/Scripts/Save/ForestCheckpoint.cs'
old=(project/p).read_text(encoding='utf-8-sig')
start=old.index('    public bool Save(ForestNpc npc)')
end=old.index('    public Data Capture(',start)
edit(p,[(old[start:end],r'''    // Historical editor callers still compile; residents never save progress.
    public bool Save(ForestNpc npc) => false;

    public bool SaveAt(ForestSavePoint source)
    {
        if (game == null || source == null || !source.InRange(game)) return false;
        bool sleep = source.kind == ForestSavePoint.SaveKind.Bed;
        if (sleep ? !source.IsSleepingFor(game) : source.kind != ForestSavePoint.SaveKind.Fountain || !game.IsPlaying) return false;
        int day = game.clock.Day;
        float hour = game.clock.Hour;
        var market = game.market.Capture();
        bool committed = false;
        try
        {
            if (sleep) { game.market.AdvanceDay(); game.clock.Restore(day + 1, 8f); }
            Data data = Capture(source.displayName, source.respawnPoint);
            if (sleep) data.pitch = 6f;
            if (!TryWrite(SavePath, data, out string error))
            { game.Notify("저장하지 못했습니다: " + error); return false; }
            Saved = data; committed = true;
            game.Notify("저장 완료 · " + Summary); return true;
        }
        finally
        {
            if (sleep && !committed) { game.market.Restore(market); game.clock.Restore(day, hour); }
        }
    }

'''),
 ('    public string SavePath => Path.Combine',r'''#if UNITY_EDITOR
    // Scoped checks redirect IO here so they never overwrite the player's checkpoint.
    [NonSerialized] private string verificationPath;
#endif
    public string SavePath {
        get {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(verificationPath)) return verificationPath;
#endif
            return DefaultSavePath;
        }
    }
    private string DefaultSavePath => Path.Combine''')])
edit('Assets/Game/Scripts/Tools/ForestToolInteraction.cs',[
 ('            var npc = ForestNpc.Focused(tool.game);',r'''            var point = ForestSavePoint.Focused(tool.game);
            if (point != null) { point.Interact(tool.game); return; }
            var door = ForestDoor.Focused(tool.game);
            if (door != null) { door.Interact(tool.game); return; }
            var npc = ForestNpc.Focused(tool.game);''')])
edit('Assets/Game/Scripts/UI/ForestHUD.cs',[
 ('        if (npc != null) ui.Text(230, 410, 500, 30, "E · " + npc.displayName + "와 대화" + (npc.checkpoint ? " / 진행 저장" : ""), ui.Label(17, ui.Gold, TextAnchor.MiddleCenter));',r'''        var point = ForestSavePoint.Focused(game);
        var door = ForestDoor.Focused(game);
        if (point != null || door != null) ui.Text(160, 410, 640, 30, point != null ? point.Prompt : door.Prompt, ui.Label(17, ui.Gold, TextAnchor.MiddleCenter));
        else if (npc != null) ui.Text(230, 410, 500, 30, "E · " + npc.displayName + "와 대화", ui.Label(17, ui.Gold, TextAnchor.MiddleCenter));'''),
 ('        if (game.tool == null) return;', '        if (game.tool == null || ForestSavePoint.Focused(game) != null || ForestDoor.Focused(game) != null) return;')])
edit('Assets/Game/Scripts/UI/ForestMenuUI.cs',[
 ('            case ForestGameSession.ScreenState.Dialogue: DialogueScreen(); break;',r'''            case ForestGameSession.ScreenState.Dialogue: DialogueScreen(); break;
            case ForestGameSession.ScreenState.Sleeping:
                ui.Panel(new Rect(0, 0, 960, 540), new Color(.02f, .03f, .06f, .97f));
                ui.Text(180, 235, 600, 70, "잠을 자는 중…\n다음 날 아침을 준비합니다", ui.Label(24, ui.White, TextAnchor.MiddleCenter));
                break;'''),
 ('        if (ui.Button(175, 402, 190, 45, "진행 저장", npc.checkpoint && ui.game.checkpoint != null)) ui.game.checkpoint.Save(npc);\n',''),
 ('ui.Button(385, 402, 190, 45, story.Accepted','ui.Button(175, 402, 295, 45, story.Accepted'),
 ('ui.Button(385, 402, 190, 45, "다음 대화','ui.Button(175, 402, 295, 45, "다음 대화'),
 ('ui.Button(595, 402, 190, 45, "대화 종료','ui.Button(490, 402, 295, 45, "대화 종료'),
 ('저장하면 이전 체크포인트를 갱신합니다.','저장은 광장 분수대와 집 침대에서 할 수 있어요.'),
 ('숲지기와 대화하여 체크포인트 저장','E 분수대 저장 · 집 침대에서 자고 저장'),
 ('아이템을 전달하고 진행을 저장하세요','아이템을 전달하세요 · 저장은 분수대나 침대'),
 ('숲지기에게서 진행을 저장하세요','분수대나 집 침대에서 진행을 저장하세요')])
edit('Assets/Game/Scripts/Residents/ForestNpc.cs',[
 ('체크포인트 역할도 선택할 수 있습니다.','주민은 대화와 퀘스트를 담당합니다.'),
 ('여기서 쉬며 진행을 저장할 수 있어요.','광장 분수대나 집 침대에서 진행을 저장할 수 있어요.'),
 ('    public bool checkpoint = true;','    [HideInInspector] public bool checkpoint;')])
edit('Assets/Game/Editor/Residents/Checks/ForestResidentPlayVerification.cs',[
 ('chapter.resident.checkpoint&&chapter.resident.respawnPoint!=null,"Original resident checkpoint retained"','!chapter.resident.checkpoint&&chapter.resident.respawnPoint!=null,"Residents no longer save; legacy arrival points retained"')])
edit('Assets/Game/Editor/Core/Checks/ForestLifePlayVerification.cs',[
 ('npcs.Length == 2 && npcs.All(n => n.checkpoint && n.respawnPoint != null), "Both checkpoint NPCs exist with arrival points"','npcs.Length >= 2 && npcs.All(n => !n.checkpoint), "Residents exist without save functionality"')])

# Unity performs the mutation in one asset-editing batch, after verifying every source hash.
payload=[]
for path,text in files.items():
    source=project/path
    payload.append(dict(path=path,contents=text,sha=hashlib.sha256(source.read_bytes()).hexdigest() if source.exists() else None))
(base/'runtime_changes.json').write_text(json.dumps(payload,ensure_ascii=False),encoding='utf-8')
print('Prepared',len(payload),'scoped scripts. Unity files unchanged until apply_runtime.json is executed.')
