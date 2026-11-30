using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class ForestUiNoticeTests
{
    private static Rect Notice(string state)
    {
        var type=Type.GetType("ForestHUD, Assembly-CSharp",true);
        var stateType=Type.GetType("ForestGameSession+ScreenState, Assembly-CSharp",true);
        return (Rect)type.GetMethod("NoticeRect").Invoke(null,new[]{Enum.Parse(stateType,state)});
    }
    private static Rect Scale(Rect rect,float scale,Vector2 pivot)=>new Rect(pivot+(rect.position-pivot)*scale,rect.size*scale);
    private static float DialogueTop=>(float)Type.GetType("ForestMenuUI, Assembly-CSharp",true).GetField("DialogueTop").GetValue(null);
    // 대화 중 얼굴은 ForestFirstPersonView가 화면 위 30%(540 기준 y=162)에 맞춘다. 가까운 큰 머리까지 ±85 여유.
    private static readonly Rect FaceZone=new Rect(240,162-85,480,170);
    [Test]public void DialogueNoticesNeverCoverConversationOrQuestControls()
    {
        var panel=new Rect(24,DialogueTop,912,524-DialogueTop);
        foreach(float scale in new[]{.6f,.78f,1f})
        {
            var notice=Notice("Dialogue");notice=Scale(notice,scale,notice.center);
            Assert.That(notice.Overlaps(panel),Is.False,"Conversation/life/festival panel must remain readable and clickable");
            Assert.That(notice.Overlaps(FaceZone),Is.False,"Dialogue notice must not cover the NPC face");
        }
    }
    [Test]public void DialoguePanelStaysBelowTheNpcFace()
    {
        Assert.That(DialogueTop,Is.GreaterThanOrEqualTo(FaceZone.yMax+20),"All dialogue tabs share DialogueTop and must start below the face zone");
        var view=Type.GetType("ForestFirstPersonView, Assembly-CSharp",true);
        var go=new GameObject("view-test");
        try{var c=go.AddComponent(view);float y=(float)view.GetField("dialogueFaceViewportY").GetValue(c);
            Assert.That((1-y)*540,Is.EqualTo(FaceZone.center.y).Within(1f),"Face framing height and the test face zone must agree");}
        finally{UnityEngine.Object.DestroyImmediate(go);}
    }
    [Test]public void MenuNoticesStayBelowScaledModalContents()
    {
        foreach(string state in new[]{"Shop","Inventory","Pause","Record","Journal","Settlement"})
        foreach(float scale in new[]{.6f,.78f,1f})
        {
            var notice=Notice(state);notice=Scale(notice,scale,notice.center);
            // At full scale the shop has an unused footer below its final instruction at y=478.
            float contentBottom=state=="Shop"?478:484;
            var contents=Scale(new Rect(24,30,912,contentBottom-30),scale,new Vector2(480,270));
            Assert.That(notice.Overlaps(contents),Is.False,state+" content overlaps the notice");
            Assert.That(notice.yMax,Is.LessThanOrEqualTo(540));
        }
    }
    [Test]public void PlayingNoticeLeavesCrosshairInteractionPromptAndObjectivesClear()
    {
        var notice=Notice("Playing");
        Assert.That(notice.Overlaps(new Rect(475,266,10,10)),Is.False);
        Assert.That(notice.Overlaps(new Rect(160,410,640,62)),Is.False);
        Assert.That(notice.Overlaps(new Rect(722,16,220,190)),Is.False);
    }
}
