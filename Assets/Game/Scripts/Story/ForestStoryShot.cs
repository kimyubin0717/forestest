using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// Gameplay and Recorder evaluate this same camera and caption source.
[Serializable]
public sealed class ForestStoryShot : PlayableAsset, ITimelineClipAsset
{
    public enum Anchor { World, Naru, Dori, Bom, Pico, StartView }
    public Anchor anchor;
    public Vector3 from, to, look;
    public float fieldOfView = 52;
    public string textSource;
    public int textIndex;
    [TextArea] public string caption;
    public bool waitForReader = true;
    public ClipCaps clipCaps => ClipCaps.None;
    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<ForestStoryShotBehaviour>.Create(graph);
        playable.GetBehaviour().shot = this; return playable;
    }
    public string Text()
    {
        string[] lines = textSource == "Opening" ? ForestScenario.Text.prologue : textSource == "B" ? ForestScenario.Text.endingB : textSource == "A" ? System.Linq.Enumerable.ToArray(System.Linq.Enumerable.SelectMany(ForestScenario.QuestText("A105").groups, g => g.lines)) : null;
        return lines != null && textIndex >= 0 && textIndex < lines.Length ? lines[textIndex] : caption ?? "";
    }
}
public sealed class ForestStoryShotBehaviour : PlayableBehaviour
{
    public ForestStoryShot shot;
    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        var owner = playerData as ForestOpeningConversation;
        if (owner != null && owner.IsFilm && info.effectiveWeight > 0) owner.SampleShot(shot, (float)(playable.GetTime() / Math.Max(.001, playable.GetDuration())));
    }
}
