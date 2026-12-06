var lib=UnityEngine.Resources.Load<ForestSoundLibrary>(ForestSoundLibrary.ResourcePath);
var lines=new System.Collections.Generic.List<string>();
foreach(var id in new[]{ForestSoundId.UISelect,ForestSoundId.UICancel,ForestSoundId.UIDenied})
{
    var entry=lib.entries.Single(e=>e.id==id);
    var clip=(UnityEngine.AudioClip)typeof(ForestSounds).GetMethod("Clip",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{id});
    var data=new float[clip.samples*clip.channels];clip.GetData(data,0);float peak=0;foreach(float sample in data)peak=UnityEngine.Mathf.Max(peak,UnityEngine.Mathf.Abs(sample));
    if(clip.length>.15f||peak>.2f||entry.gain>1f||entry.trim!=0f)throw new System.Exception("UI cue too long/loud or fade trimmed: "+id);
    lines.Add(id+" duration="+clip.length.ToString("F3")+" peak="+peak.ToString("F4")+" gain="+entry.gain.ToString("F3"));
}
ForestSounds.Play(ForestSoundId.UISelect,null,.55f,0);
return "PASS runtime quiet cues; "+string.Join(";",lines);
