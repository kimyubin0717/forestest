using System.Linq;
using UnityEngine;

public sealed class ForestExpeditionUI : MonoBehaviour
{
    private static readonly int[] JournalOrder = Enumerable.Range(0, ForestQuestProgress.Ids.Length)
        .OrderByDescending(index => ForestQuestProgress.IsDaily(ForestQuestProgress.Ids[index])).ToArray();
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
            ui.Text(200, 82, 400, 44, taskJournal ? "생활 과제" : "발견한 기록", ui.Title);
            if(ui.Button(610,90,150,32,taskJournal?"발견 기록":"생활 과제"))taskJournal=!taskJournal;
            if(taskJournal&&game.quests!=null)
            {
                const int rowHeight = 80;
                int visible = 0;
                foreach (var id in ForestQuestProgress.Ids)
                    if (!game.quests.Hidden(id)) visible++;
                if (visible == 0)
                    ui.Text(200, 150, 560, 60, "받을 수 있는 과제가 없습니다.", ui.Body);
                var viewport = new Rect(200, 145, 560, 255);
                taskScroll = GUI.BeginScrollView(viewport, taskScroll, new Rect(0, 0, 535, Mathf.Max(viewport.height, visible * rowHeight)));
                int row = 0;
                foreach (int i in JournalOrder)
                {
                    string id = ForestQuestProgress.Ids[i];
                    if (game.quests.Hidden(id)) continue;
                    var task = game.quests.Get(id);
                    float y = row++ * rowHeight;
                    string status = task.completed ? "완료" : task.accepted ? "진행 중" : "수락 가능";
                    ui.Text(5, y + 3, 525, 24, ForestQuestProgress.Titles[i] + " · " + status, ui.Label(17, ui.White));
                    ui.Text(5, y + 28, 525, 19, game.quests.Description(id), ui.Label(12, ui.White));
                    ui.Text(5, y + 48, 364, 23, "목표 · " + game.quests.Hint(id), ui.Label(12, ui.Muted));
                    ui.Text(377, y + 48, 148, 23, "보상 · " + game.quests.Reward(id), ui.Label(12, ui.Gold));
                    ui.Panel(new Rect(5, y + 77, 520, 1), ui.Edge);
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
            ui.Text(200, 82, 560, 44, "마을 빚 장부", ui.Title);
            ui.Text(200, 145, 560, 128, (game.wallet.BaselineKnown ? "시작 빚" : "기록 기준 빚") +
                "  $" + game.wallet.LedgerBaseline.ToString("N0") + "\n누적 상환  $" + game.wallet.TotalRepaid.ToString("N0") +
                "\n남은 빚  $" + game.Debt.ToString("N0") + "\n보유금  $" + game.Money.ToString("N0"), ui.Label(22, ui.White));
            if (game.Debt > 0)
            {
                int payable = Mathf.Min(game.Money, game.Debt);
                ui.Text(200, 292, 560, 70, "상점에서 번 돈으로 이 장부에서 빚을 갚을 수 있어요.", ui.Body);
                if (ui.Button(490, 416, 270, 40, "상환하기 · $" + payable.ToString("N0"), payable > 0 && progress.CanRepayAtLedger, true))
                    game.Repay(payable);
            }
            else
            {
                ui.Text(200, 285, 560, 80, progress.EndingASeen ? "당신은 이 마을의 이웃입니다. 탐험과 생활을 이어가세요." :
                    "빚을 모두 갚았습니다. 정착을 선택해 봄빛 마을의 이웃으로 남을 수 있어요.", ui.Body);
                if (!progress.EndingASeen && ui.Button(490, 416, 270, 40, "정착하기", true, true)) progress.Settle();
            }
            if (ui.Button(200, 416, 270, 40, "장부 닫기")) game.Resume();
        }
    }
}
