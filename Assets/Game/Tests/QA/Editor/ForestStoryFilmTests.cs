using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Timeline;

public class ForestStoryFilmTests
{
    [TestCase("Opening",36,8)]
    [TestCase("EndingA",43,10)]
    [TestCase("EndingB",31,6)]
    public void TimelinesReloadWithValidScriptsCaptionsAndContinuousTime(string id,double seconds,int count)
    {
        var asset=Resources.Load<TimelineAsset>("Story/Films/"+id);Assert.That(asset,Is.Not.Null);
        Assert.That(asset.duration,Is.EqualTo(seconds).Within(.002));
        var track=asset.GetOutputTracks().Single();Assert.That(track.GetType().Name,Is.EqualTo("ForestStoryTrack"));
        var clips=track.GetClips().OrderBy(c=>c.start).ToArray();Assert.That(clips.Length,Is.EqualTo(count));
        var font=Resources.Load<Font>("Fonts/NanumGothic-Regular");Assert.That(font,Is.Not.Null);
        var style=new GUIStyle{font=font,fontSize=21,wordWrap=true};double end=0;
        foreach(var clip in clips)
        {
            Assert.That(clip.start,Is.EqualTo(end).Within(.002));end=clip.end;
            Assert.That(clip.asset,Is.Not.Null);string text=(string)clip.asset.GetType().GetMethod("Text").Invoke(clip.asset,null);
            Assert.That(text,Is.Not.Empty);Assert.That(text,Does.Not.Contain("CLI"));
            int split=text.IndexOf(':');string content=split>=0?text.Substring(split+1).Trim():text;
            Assert.That(style.CalcHeight(new GUIContent(content),748),Is.LessThanOrEqualTo(split>=0?68:88),clip.displayName+" subtitle overflow");
            foreach(string field in new[]{"from","to","look"})
            {
                var v=(Vector3)clip.asset.GetType().GetField(field).GetValue(clip.asset);
                Assert.That(float.IsNaN(v.x)||float.IsInfinity(v.x)||float.IsNaN(v.y)||float.IsInfinity(v.y)||float.IsNaN(v.z)||float.IsInfinity(v.z),Is.False);
            }
        }
    }
}
