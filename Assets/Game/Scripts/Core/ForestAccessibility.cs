using UnityEngine;

public static class ForestAccessibility
{
    public static float Sensitivity(float fallback) => PlayerPrefs.GetFloat("forest.mouse.sensitivity", fallback);
    public static float TextSpeed { get => PlayerPrefs.GetFloat("forest.dialogue.speed", 60); set { PlayerPrefs.SetFloat("forest.dialogue.speed", Mathf.Max(0,value)); PlayerPrefs.Save(); } }
    public static bool ReducedMotion { get => PlayerPrefs.GetInt("forest.motion.reduced",0)!=0; set { PlayerPrefs.SetInt("forest.motion.reduced",value?1:0); PlayerPrefs.Save(); } }
    public static void SetSensitivity(float value) { PlayerPrefs.SetFloat("forest.mouse.sensitivity",Mathf.Clamp(value,.04f,.3f)); PlayerPrefs.Save(); }
}

/// <summary>한 문장의 출력과 넘기기만 관리합니다. 진행과 보상은 기존 게임 상태가 담당합니다.</summary>
public sealed class ForestDialogueReader
{
    private string key, text = "";
    private float began, nextInput;
    private bool revealed, held;
    public void Begin(string context,string line)
    {
        if(key==context&&text==line)return;
        key=context;text=line??"";began=Time.unscaledTime;revealed=false;nextInput=began+.18f;
    }
    public bool Complete => revealed || ForestAccessibility.TextSpeed<=0 || (Time.unscaledTime-began)*ForestAccessibility.TextSpeed>=text.Length;
    public string Visible => Complete?text:text.Substring(0,Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime-began)*ForestAccessibility.TextSpeed),0,text.Length));
    public bool Advance()
    {
        if(Time.unscaledTime<nextInput)return false;
        nextInput=Time.unscaledTime+.18f;
        ForestSounds.Play(ForestSoundId.UISelect, null, .55f, 0f);
        if(!Complete){revealed=true;return false;}
        return true;
    }
    public bool NextKey()
    {
        var e=Event.current;if(e==null||(e.keyCode!=KeyCode.Return&&e.keyCode!=KeyCode.Space&&e.keyCode!=KeyCode.E))return false;
        if(e.type==EventType.KeyUp){held=false;return false;}
        if(e.type!=EventType.KeyDown||held)return false;
        held=true;e.Use();return true;
    }
    public static string Content(string line,out string speaker)
    {
        int split=(line??"").IndexOf(':');speaker=split>=0?line.Substring(0,split):"";
        return split>=0?line.Substring(split+1).Trim():line??"";
    }
}
