using UnityEngine;

public sealed class ForestExpeditionUI : MonoBehaviour
{
    public ForestGameUI ui;
    private int record = -1, page, readingVersion = -1;
    private bool taskJournal;private Vector2 taskScroll;
    private ForestGameSession.ScreenState previous;
    public void Render()
    {
        var game = ui.game; var progress = game.expedition;
        if (progress == null) return;
        if (previous != game.State || readingVersion != progress.ReadingVersion) { page = 0; record = progress.ActiveRecord; readingVersion = progress.ReadingVersion; }
        previous = game.State;
        if (game.State == ForestGameSession.ScreenState.Record)
        {
            ui.Card(new Rect(165, 55, 630, 430));
            var pages = progress.bodies[record].Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries);
            page = Mathf.Clamp(page, 0, pages.Length - 1);
            ui.Text(200, 82, 560, 44, progress.titles[record], ui.Label(26, ui.White));
            ui.Text(200, 150, 560, 210, pages[page], ui.Label(23, ui.White));
            ui.Text(200, 365, 560, 28, (page + 1) + " / " + pages.Length, ui.Small);
            if (ui.Button(200, 416, 160, 40, "닫기 · Esc")) game.Resume();
            if (page > 0 && ui.Button(375, 416, 140, 40, "← 이전")) page--;
            if (ui.Button(530, 416, 230, 40, page + 1 < pages.Length ? "다음 내용 →" : "읽기 완료", true, true))
            { if (page + 1 < pages.Length) page++; else progress.CompleteRecord(); }
        }
        else if (game.State == ForestGameSession.ScreenState.Journal)
        {
            ui.Card(new Rect(165, 55, 630, 430));
            ui.Text(200, 82, 560, 44, "발견한 기록", ui.Title);
            if(ui.Button(610,90,150,32,taskJournal?"발견 기록":"생활 과제"))taskJournal=!taskJournal;
            if(taskJournal&&game.quests!=null)
            {
                taskScroll=GUI.BeginScrollView(new Rect(200,145,560,255),taskScroll,new Rect(0,0,535,ForestQuestProgress.Ids.Length*62));int row=0;
                for(int j=0;j<ForestQuestProgress.Ids.Length;j++)
                {
                    string id=ForestQuestProgress.Ids[j];if(game.quests.Hidden(id))continue;var q=game.quests.Get(id);float y=row++*62;
                    ui.Text(0,y,520,26,ForestQuestProgress.Titles[j]+(q.completed?" · 완료":q.accepted?" · 진행 중":" · 주민에게 수락"),ui.Body);
                    ui.Text(0,y+28,520,28,game.quests.Hint(id),ui.Small);
                }
                GUI.EndScrollView();
            }
            else
            {
                int shown = 0;
                for (int i = 0; i < 4; i++)
                {
                    if (!progress.Found[i]) continue;
                    if (ui.Button(200, 150 + shown++ * 57, 560, 43, progress.titles[i] + (progress.Read[i] ? " · 읽음" : " · 미열람"))) progress.OpenRecord(i, false);
                }
                // An empty card read as broken (UI check 2026-11-26).
                if (shown == 0) ui.Text(200, 150, 560, 60, "아직 발견한 기록이 없습니다.\n광산 깊은 곳을 탐험하며 기록을 찾아보세요.", ui.Body);
            }
            if (ui.Button(200, 416, 560, 40, "닫기 · J")) game.Resume();
        }
        else if (game.State == ForestGameSession.ScreenState.Settlement)
        {
            ui.Card(new Rect(165, 55, 630, 430));
            ui.Text(200, 82, 560, 44, "정착 확인 · 마을 장부", ui.Title);
            ui.Text(200, 155, 560, 110, (game.wallet.BaselineKnown?"시작 빚":"기록 기준 빚")+"  $"+game.wallet.LedgerBaseline.ToString("N0")+"\n누적 상환  $"+game.wallet.TotalRepaid.ToString("N0")+"\n남은 빚  $"+game.Debt.ToString("N0"), ui.Label(23, ui.White));
            ui.Text(200, 285, 560, 80, game.Debt > 0 ? "상인에게 자원을 판매하고 빚을 갚아 보세요." : progress.EndingASeen ? "당신은 이 마을의 이웃입니다. 탐험과 생활을 이어가세요." : "이 집을 돌아올 곳으로 삼고, 봄빛 마을의 이웃으로 남습니다.", ui.Body);
            if (ui.Button(200, 416, 270, 40, "조금 더 생각하기")) game.Resume();
            if (ui.Button(490, 416, 270, 40, "정착하기", game.Debt == 0 && !progress.EndingASeen, true)) progress.Settle();
        }
    }
}
