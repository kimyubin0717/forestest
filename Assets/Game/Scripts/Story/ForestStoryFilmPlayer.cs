using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.Rendering;

// Extends the existing controller; camera, input and restore have one owner.
public sealed partial class ForestOpeningConversation
{
    public bool IsFilm { get; private set; }
    public bool FilmPaused { get; private set; }
    public bool AutoAdvance { get; set; }
    public bool CaptureMode { get; set; }
    public double FilmTime => director != null ? director.time : 0;
    public double FilmDuration => timeline != null ? timeline.duration : 0;
    public string FilmId { get; private set; }
    public bool WaitingForReader { get; private set; }
    public string FilmCaption => currentShot != null ? currentShot.Text() : "";
    private PlayableDirector director;
    private TimelineAsset timeline;
    private TimelineClip[] clips;
    private ForestStoryShot currentShot;
    private Vector3 startEye;
    private Quaternion startEyeRotation, playerRotation;
    private float savedPitch;
    private bool savedViewEnabled, settings, completing;
    private double clock;
    private int currentIndex;
    private float entered, endFade = -1;
    private Light fill;
    private readonly System.Collections.Generic.Dictionary<ForestVoxelWorld, Transform> filmObservers = new System.Collections.Generic.Dictionary<ForestVoxelWorld, Transform>();
    private readonly System.Collections.Generic.Dictionary<ForestStoryShot, Matrix4x4> frames = new System.Collections.Generic.Dictionary<ForestStoryShot, Matrix4x4>();
    private void StartFilm(string id)
    {
        try { StartFilmCore(id); }
        catch(Exception error) { IsFilm=true; End(); Debug.LogException(error); }
    }
    private void StartFilmCore(string id)
    {
        if (!Application.isPlaying || game.gameObject.scene.path != "Assets/Scenes/Gameplay/ForestPlayground.unity") return;
        timeline = Resources.Load<TimelineAsset>("Story/Films/" + id);
        if (timeline == null) return;
        FilmId = id; clock = 0; entered = Time.unscaledTime; endFade = -1;
        AutoAdvance = false; CaptureMode = false; FilmPaused = settings = WaitingForReader = false;
        currentShot = null; currentIndex = 0; frames.Clear();
        var camera = game.tool.viewCamera;
        game.player.transform.rotation = playerRotation;
        var parent = camera.transform.parent;
        startEye = parent != null ? parent.TransformPoint(cameraPosition) : cameraPosition;
        startEyeRotation = parent != null ? parent.rotation * cameraRotation : cameraRotation;
        savedViewEnabled = game.view.enabled; game.view.enabled = false;
        foreach (var r in game.view.worldBody) if (r != null) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        foreach (var r in camera.GetComponentsInChildren<Renderer>(true)) if (!hidden.ContainsKey(r)) Hide(r);
        foreach (var label in FindObjectsByType<TextMesh>(FindObjectsSortMode.None)) Hide(label.GetComponent<Renderer>());
        foreach (var marker in FindObjectsByType<ForestNpcQuestMarker>(FindObjectsSortMode.None)) foreach (var r in marker.GetComponentsInChildren<Renderer>()) Hide(r);
        // A village insert must not unload the mine around the player before cutting back.
        foreach(var world in ForestVoxelWorld.For(game)){filmObservers[world]=world.observer;world.observer=game.player.transform;}
        game.tool.ResetGesture();
        var track = timeline.GetOutputTracks().OfType<ForestStoryTrack>().Single();
        clips = track.GetClips().OrderBy(c => c.start).ToArray();
        foreach (var clip in clips)
        {
            var shot = (ForestStoryShot)clip.asset; var npc = Actor(shot.anchor);
            frames[shot] = npc != null ? Matrix4x4.TRS(npc.transform.position, npc.transform.rotation, Vector3.one) : Matrix4x4.identity;
        }
        // Reuse the director: Destroy is deferred, so close/reopen in one frame cannot add another.
        if(director==null)director=GetComponent<PlayableDirector>();
        if(director==null)director=gameObject.AddComponent<PlayableDirector>();
        director.playOnAwake = false; director.timeUpdateMode = DirectorUpdateMode.Manual;
        director.extrapolationMode = DirectorWrapMode.Hold; director.playableAsset = timeline; director.SetGenericBinding(track, this);
        var lamp = new GameObject("Story camera soft fill"); lamp.transform.SetParent(camera.transform, false);
        fill = lamp.AddComponent<Light>(); fill.type = LightType.Point; fill.range = 9; fill.intensity = .55f;
        fill.color = new Color(1f, .87f, .69f); fill.shadows = LightShadows.None;
        IsFilm = true; director.time = 0; director.Evaluate();
    }
    private ForestNpc Actor(ForestStoryShot.Anchor anchor)
    {
        if (anchor == ForestStoryShot.Anchor.Naru) return elder;
        string name = anchor == ForestStoryShot.Anchor.Dori ? "도리" : anchor == ForestStoryShot.Anchor.Bom ? "봄" : anchor == ForestStoryShot.Anchor.Pico ? "피코" : null;
        return name == null ? null : FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).FirstOrDefault(n => n.displayName.Contains(name));
    }
    public void BeginEnding(bool b)
    {
        if(Active)return;
        End(); if (game == null || game.tool == null || game.tool.viewCamera == null) return;
        var camera = game.tool.viewCamera;
        cameraPosition = camera.transform.localPosition; cameraRotation = camera.transform.localRotation; fieldOfView = camera.fieldOfView;
        playerRotation = game.player.transform.rotation; savedPitch = game.view.pitch;
        Active = true; StartFilm(b ? "EndingB" : "EndingA"); if (!IsFilm) Active = false;
    }
    public void SampleShot(ForestStoryShot shot, float progress)
    {
        if (!IsFilm || shot == null) return;
        currentShot = shot;
        float p = ForestAccessibility.ReducedMotion ? (shot.anchor == ForestStoryShot.Anchor.StartView ? 1f : .5f) : Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress));
        Vector3 eye, target;
        if (shot.anchor == ForestStoryShot.Anchor.StartView)
        { if(FilmId=="Opening"&&elder!=null)elder.transform.SetPositionAndRotation(elderPosition,elderRotation);
            eye = startEye + startEyeRotation * Vector3.Lerp(shot.from, shot.to, p); target = startEye + startEyeRotation * shot.look; }
        else
        { var frame = frames[shot]; eye = frame.MultiplyPoint3x4(Vector3.Lerp(shot.from, shot.to, p)); target = frame.MultiplyPoint3x4(shot.look); }
        var cam = game.tool.viewCamera;
        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); cam.fieldOfView = shot.fieldOfView;
    }
    private void LateUpdate()
    {
        if (!IsFilm || director == null) return;
        try
        {
            if (game.State != ForestGameSession.ScreenState.Narrative && game.State != ForestGameSession.ScreenState.Success) { End(); return; }
            if (ForestGameUI.Loading || FilmPaused) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            if (endFade >= 0) { endFade += dt; if (endFade >= .22f) CompleteFilm(); return; }
            if (!WaitingForReader)
            {
                var clip = clips[currentIndex]; clock = Math.Min(clock + dt, clip.end - .001);
                director.time = clock; director.Evaluate();
                if (clock >= clip.end - .001)
                { if (!AutoAdvance && ((ForestStoryShot)clip.asset).waitForReader) WaitingForReader = true; else AdvanceFilm(); }
            }
        }
        catch (Exception e) { Debug.LogException(e); CompleteFilm(); }
    }
    public void AdvanceFilm()
    {
        if (!IsFilm || FilmPaused || ForestGameUI.Loading || Time.unscaledTime - entered < .3f) return;
        WaitingForReader = false;
        if (++currentIndex >= clips.Length) { endFade = 0; return; }
        clock = clips[currentIndex].start; director.time = clock; director.Evaluate();
    }
    public void ToggleFilmPause() { if (IsFilm) { FilmPaused = !FilmPaused; settings = false; } }
    public void SkipFilm() { if (IsFilm && !ForestGameUI.Loading) CompleteFilm(); }
    private void CompleteFilm()
    {
        if (!IsFilm || completing) return; completing = true;
        bool opening = FilmId == "Opening";
        try { game.narrative.Finish(); if (opening) game.Notify("집과 도구 상자를 둘러본 뒤 광장으로 가세요"); }
        finally { End(); completing = false; }
    }
    private void StopFilm()
    {
        if (!IsFilm) return;
        IsFilm = false; FilmPaused = settings = WaitingForReader = false;
        if (director != null) { director.Stop();if(timeline!=null)foreach(var track in timeline.GetOutputTracks())director.ClearGenericBinding(track);director.playableAsset=null;director.time=0; }
        if (fill != null) { Destroy(fill.gameObject); fill = null; }
        if (game != null && game.view != null) { game.view.enabled = savedViewEnabled; game.view.pitch = savedPitch; }
        if(game!=null&&game.player!=null)game.player.transform.rotation = playerRotation; frames.Clear(); currentShot = null; timeline = null;
        foreach(var pair in filmObservers)if(pair.Key!=null)pair.Key.observer=pair.Value;filmObservers.Clear();
    }
    public void SeekFilm(double time)
    {
        if (!IsFilm) return; clock = Math.Max(0, Math.Min(time, FilmDuration - .002));
        currentIndex = Array.FindIndex(clips, c => clock >= c.start && clock < c.end);
        if (currentIndex < 0) currentIndex = clips.Length - 1;
        WaitingForReader = false; director.time = clock; director.Evaluate();
    }
    private void RenderFilm(ForestGameUI ui)
    {
        ui.Panel(new Rect(0,0,960,30), new Color(.025f,.035f,.03f,.92f));
        ui.Panel(new Rect(0,508,960,32), new Color(.025f,.035f,.03f,.92f));
        if (FilmPaused)
        {
            ui.Panel(new Rect(0,30,960,478),new Color(0,0,0,.45f));
            if (settings) { if (!ui.menu.RenderFilmSettings()) settings = false; return; }
            ui.Card(new Rect(275,150,410,250)); ui.Text(305,170,350,36,"잠시 멈춤",ui.Label(28,ui.White));
            if(ui.Button(305,225,350,36,"계속 보기 · Esc",true,true))ToggleFilmPause();
            if(ui.Button(305,270,350,36,"설정 · 소리와 화면 움직임"))settings=true;
            if(ui.Button(305,315,350,36,"연출 건너뛰기"))SkipFilm(); return;
        }
        if (currentShot != null && FilmCaption.Length > 0)
        {
            string speaker; string text = ForestDialogueReader.Content(FilmCaption,out speaker);
            ui.Panel(new Rect(82,382,796,115),new Color(.035f,.045f,.038f,.9f));
            if(speaker.Length>0)ui.Text(106,390,740,26,speaker=="나루"?"나루 · 마을 이장":speaker,ui.Label(17,new Color(.87f,.76f,.5f)));
            var style=new GUIStyle(ui.Label(21,new Color(.98f,.96f,.9f)));style.wordWrap=true;
            if(text.Contains("ENDING ")){style.fontSize=28;style.alignment=TextAnchor.MiddleCenter;style.font=ui.Serif;}
            ui.reader.Begin("film:"+FilmId+":"+currentIndex,text);
            ui.Text(106,speaker.Length>0?421:401,748,speaker.Length>0?68:88,CaptureMode?text:ui.reader.Visible,style);
        }
        if (!CaptureMode)
        {
            if(ui.Button(32,510,180,28,"일시정지 · Esc"))ToggleFilmPause();
            if(ui.Button(734,510,194,28,!ui.reader.Complete?"모두 보기 · Enter":"다음 장면 · Enter")&&ui.reader.Advance())AdvanceFilm();
            if(ui.reader.NextKey()&&ui.reader.Advance())AdvanceFilm();
        }
        float fade = ForestGameUI.Loading ? 0 : Mathf.Clamp01(1-(Time.unscaledTime-entered)/.45f);
        if(endFade>=0)fade=Mathf.Max(fade,endFade/.22f);
        if(fade>0)ui.Panel(new Rect(0,0,960,540),new Color(.025f,.035f,.03f,fade));
    }
}
