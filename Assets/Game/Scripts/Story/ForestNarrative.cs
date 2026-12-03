using System.Linq;
using UnityEngine;

public sealed class ForestNarrative : MonoBehaviour
{
    public ForestGameSession game;
    public string Title { get; private set; }
    public string[] Lines { get; private set; }=new string[0];
    public ForestScenario.Choice[] Choices { get; private set; }=new ForestScenario.Choice[0];
    public int Page { get; private set; }
    public bool Active=>Lines.Length>0;
    private ForestGameSession.ScreenState returnTo;
    private int selectedChoice;
    public void Clear(){game?.opening?.End();Lines=new string[0];Choices=new ForestScenario.Choice[0];Page=0;}
    public void Previous(){if(Active&&Page>0)Page--;}
    public void Show(string title,string[] lines,ForestScenario.Choice[] choices=null,bool ending=false)
    {
        Clear();if(lines==null||lines.Length==0)return;
        selectedChoice=0;Title=title;Lines=lines;Choices=choices??new ForestScenario.Choice[0];returnTo=ending?ForestGameSession.ScreenState.Success:ForestGameSession.ScreenState.Playing;
        game.ShowNarrative(ending);
    }
    public void Next()
    {
        if(!Active)return;
        game.quests?.MarkDialogue(Lines[Page]);
        if(Page+1<Lines.Length){Page++;return;}
        if(Choices.Length>0)return;
        Finish();
    }
    public void Choose(int index)
    {
        if(!Active||Page!=Lines.Length-1||index<0||index>=Choices.Length)return;
        game.quests?.MarkDialogue(Lines[Page]);
        Lines=game.quests!=null?game.quests.Unheard(Choices[index].lines):Choices[index].lines;Page=0;Choices=new ForestScenario.Choice[0];if(Lines.Length==0)Finish();
    }
    public void Finish(){bool ending=returnTo==ForestGameSession.ScreenState.Success;bool opening=game!=null&&game.opening!=null&&game.opening.Active;Clear();if(!ending){if(opening)game.quests?.Record("controlsPrompt");game.Resume();}}
    public void Ending()
    {
        bool b=game.expedition!=null&&game.expedition.ActiveEnding=="B";
        var lines=b?ForestScenario.Text.endingB:ForestScenario.QuestText("A105").groups.Skip(1).SelectMany(g=>g.lines).ToArray();
        if(!b)lines=new[]{game.story!=null&&game.story.Complete?"광장 식탁. 비워 둔 의자에 당신의 자리가 남아 있다.":"집 앞. 이웃들이 작은 인사를 건넨다."}.Concat(lines).ToArray();
        Show(b?"주어진 목적 너머로":"이 마을의 이웃",lines,null,true);
        game.opening?.BeginEnding(b);
    }
    public void Render(ForestGameUI ui)
    {
        if(!Active)return;
        if(game.opening!=null&&game.opening.Active){game.opening.Render(ui);return;}
        // Same bottom box as NPC dialogue (ForestMenuUI.DialogueScreen): the world stays visible above it.
        float top=ForestMenuUI.DialogueTop;
        ui.Card(new Rect(24,top,912,524-top));ui.Text(48,top+12,864,30,Title,ui.Label(22,ui.Gold));
        string speaker;string content=ForestDialogueReader.Content(Lines[Page],out speaker);
        ui.ReadDialogue("story:"+Title+":"+Page,content,new Rect(48,top+52,864,68));
        bool next=ui.reader.NextKey();
        if(Page==Lines.Length-1&&Choices.Length>0&&ui.reader.Complete)
        {
            var e=Event.current;
            if(e.type==EventType.KeyDown&&(e.keyCode==KeyCode.LeftArrow||e.keyCode==KeyCode.RightArrow)){selectedChoice=(selectedChoice+(e.keyCode==KeyCode.RightArrow?1:Choices.Length-1))%Choices.Length;e.Use();}
            if(next&&ui.reader.Advance())Choose(selectedChoice);
            if(Choices.Length==0)return;
            float w=(864-(Choices.Length-1)*8f)/Choices.Length;
            for(int i=0;i<Choices.Length;i++)if(ui.Button(48+i*(w+8),476,w,34,Choices[i].label,true,i==selectedChoice)&&ui.reader.Advance())Choose(i);
        }
        else
        {
            if(ui.Button(48,476,80,34,"이전",Page>0))Page--;
            ui.Text(142,476,100,34,(Page+1)+" / "+Lines.Length,ui.Label(12,ui.Muted));
            if(ui.Button(694,476,218,34,!ui.reader.Complete?"모두 보기":Page+1<Lines.Length?"다음 →":"이야기 계속하기",true,true))next=true;
            if(next&&ui.reader.Advance())Next();
        }
    }
}