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
    public void Clear(){Lines=new string[0];Choices=new ForestScenario.Choice[0];Page=0;}
    public void Show(string title,string[] lines,ForestScenario.Choice[] choices=null,bool ending=false)
    {
        Clear();if(lines==null||lines.Length==0)return;
        Title=title;Lines=lines;Choices=choices??new ForestScenario.Choice[0];returnTo=ending?ForestGameSession.ScreenState.Success:ForestGameSession.ScreenState.Playing;
        game.ShowNarrative(ending);
    }
    public void Next()
    {
        if(!Active)return;
        if(Page+1<Lines.Length){Page++;return;}
        if(Choices.Length>0)return;
        Finish();
    }
    public void Choose(int index)
    {
        if(!Active||Page!=Lines.Length-1||index<0||index>=Choices.Length)return;
        Lines=Choices[index].lines;Page=0;Choices=new ForestScenario.Choice[0];
    }
    public void Finish(){bool ending=returnTo==ForestGameSession.ScreenState.Success;Clear();if(!ending)game.Resume();}
    public void Ending()
    {
        bool b=game.expedition!=null&&game.expedition.ActiveEnding=="B";
        var lines=b?ForestScenario.Text.endingB:ForestScenario.QuestText("A105").groups.Skip(1).SelectMany(g=>g.lines).ToArray();
        if(!b)lines=new[]{game.story!=null&&game.story.Complete?"광장 식탁. 비워 둔 의자에 당신의 자리가 남아 있다.":"집 앞. 이웃들이 작은 인사를 건넨다."}.Concat(lines).ToArray();
        Show(b?"마지막 페이지의 주어":"내 이름으로 남는 자리",lines,null,true);
    }
    public void Render(ForestGameUI ui)
    {
        if(!Active)return;
        ui.Card(new Rect(125,75,710,390));ui.Text(165,102,630,52,Title,ui.Label(28,ui.White));
        ui.Text(165,174,630,164,Lines[Page],ui.Label(23,ui.White));
        ui.Text(165,348,630,24,(Page+1)+" / "+Lines.Length,ui.Small);
        if(Page==Lines.Length-1&&Choices.Length>0)
        {
            for(int i=0;i<Choices.Length;i++)if(ui.Button(165,382+i*36,630,32,Choices[i].label,true,i==0))Choose(i);
        }
        else
        {
            if(Page>0&&ui.Button(165,402,135,40,"이전"))Page--;
            if(ui.Button(315,402,480,40,Page+1<Lines.Length?"다음 →":"이야기 계속하기",true,true))Next();
        }
    }
}