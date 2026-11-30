using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Opening-only staging; authored characters and the normal first-person view are restored afterward.
[DisallowMultipleComponent]
public sealed partial class ForestOpeningConversation : MonoBehaviour
{
    public ForestGameSession game;
    public ForestNpc elder;
    public Transform elderMark, cameraMark, lookTarget;
    public bool Active { get; private set; }
    private Vector3 elderPosition, cameraPosition;
    private Quaternion elderRotation, cameraRotation;
    private float fieldOfView;
    private CharacterController elderController;
    private ForestResidentWander wander;
    private bool controllerEnabled, wanderEnabled, stagedElder;
    private readonly Dictionary<Renderer, bool> hidden = new Dictionary<Renderer, bool>();
    private readonly Dictionary<Renderer, ShadowCastingMode> body = new Dictionary<Renderer, ShadowCastingMode>();

    public void Begin()
    {
        if(Active)return;
        End();
        if(game==null||game.player==null||game.view==null||game.tool==null||game.tool.viewCamera==null||elder==null||elderMark==null||cameraMark==null||lookTarget==null)return;
        playerRotation=game.player.transform.rotation;savedPitch=game.view.pitch;
        var camera=game.tool.viewCamera;
        elderPosition=elder.transform.position;elderRotation=elder.transform.rotation;
        cameraPosition=camera.transform.localPosition;cameraRotation=camera.transform.localRotation;fieldOfView=camera.fieldOfView;
        elderController=elder.GetComponent<CharacterController>();controllerEnabled=elderController!=null&&elderController.enabled;
        wander=elder.GetComponent<ForestResidentWander>();wanderEnabled=wander!=null&&wander.enabled;
        Active=true;stagedElder=true;
        if(elderController!=null)elderController.enabled=false;
        if(wander!=null)wander.enabled=false;
        elder.transform.position=elderMark.position;
        var direction=elder.transform.position-game.player.transform.position;direction.y=0;
        if(direction.sqrMagnitude>.01f){game.player.transform.rotation=Quaternion.LookRotation(direction);elder.transform.rotation=Quaternion.LookRotation(-direction);}
        foreach(var renderer in game.view.worldBody)if(renderer!=null){body[renderer]=renderer.shadowCastingMode;renderer.shadowCastingMode=ShadowCastingMode.On;}
        foreach(var renderer in camera.GetComponentsInChildren<Renderer>(true))Hide(renderer);
        foreach(var label in elder.GetComponentsInChildren<TextMesh>(true))Hide(label.GetComponent<Renderer>());
        camera.transform.SetPositionAndRotation(cameraMark.position,Quaternion.LookRotation(lookTarget.position-cameraMark.position));camera.fieldOfView=58;
        StartFilm("Opening");
    }
    private void Hide(Renderer renderer){if(renderer!=null){if(!hidden.ContainsKey(renderer))hidden[renderer]=renderer.enabled;renderer.enabled=false;}}
    public void End()
    {
        if(!Active)return;
        StopFilm();
        Active=false;
        var camera=game!=null&&game.tool!=null?game.tool.viewCamera:null;
        if(camera!=null){camera.transform.localPosition=cameraPosition;camera.transform.localRotation=cameraRotation;camera.fieldOfView=fieldOfView;}
        foreach(var pair in hidden)if(pair.Key!=null)pair.Key.enabled=pair.Value;hidden.Clear();
        foreach(var pair in body)if(pair.Key!=null)pair.Key.shadowCastingMode=pair.Value;body.Clear();
        if(stagedElder&&elder!=null){elder.transform.SetPositionAndRotation(elderPosition,elderRotation);if(elderController!=null)elderController.enabled=controllerEnabled;if(wander!=null)wander.enabled=wanderEnabled;}
        stagedElder=false;
    }
    private void OnDisable(){if(IsFilm&&game!=null&&game.narrative!=null)game.narrative.Finish();else End();}
    public void Render(ForestGameUI ui)
    {
        if(IsFilm){RenderFilm(ui);return;}
        var story=game.narrative;if(!story.Active)return;
        string line=story.Lines[story.Page];int split=line.IndexOf(':');string speaker=split>=0?line.Substring(0,split):"";
        string text=split>=0?line.Substring(split+1).Trim():line;
        ui.Card(new Rect(24,344,912,176));
        ui.Text(48,356,700,30,speaker=="나루"?"나루 · 마을 이장":speaker,ui.Label(21,ui.Gold));
        ui.ReadDialogue("opening:"+story.Page,text,new Rect(48,394,864,62));
        bool next=ui.reader.NextKey();
        ui.Text(48,472,90,30,(story.Page+1)+" / "+story.Lines.Length,ui.Small);
        if(story.Page>0&&ui.Button(580,470,130,34,"이전"))story.Previous();
        if(ui.Button(724,470,188,34,!ui.reader.Complete?"모두 보기":story.Page+1<story.Lines.Length?"다음 →":"집 둘러보기",true,true))next=true;
        if(next&&ui.reader.Advance())story.Next();
    }
}
