using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestMenuUI : MonoBehaviour
{
    public ForestGameUI ui;
    private bool confirmRestart;
    private bool confirmLoad;
    private ForestGameSession.ScreenState previousState;
    private void Reset() { ui = GetComponentInParent<ForestGameUI>(); }
    private void Update()
    {
        if (ui == null || ui.game == null || previousState == ui.game.State) return;
        confirmRestart = false; confirmLoad = false; previousState = ui.game.State;
    }

    public void Render()
    {
        if (ui == null || ui.game == null) return;
        if (previousState != ui.game.State) { confirmRestart = false; confirmLoad = false; }
        previousState = ui.game.State;
        if (confirmRestart) { RestartScreen(); return; }
        if (confirmLoad) { LoadScreen(); return; }
        switch (ui.game.State)
        {
            case ForestGameSession.ScreenState.Title: TitleScreen(); break;
            case ForestGameSession.ScreenState.Help: HelpScreen(); break;
            case ForestGameSession.ScreenState.Pause: PauseScreen(); break;
            case ForestGameSession.ScreenState.Success: SuccessScreen(); break;
            case ForestGameSession.ScreenState.Dialogue: DialogueScreen(); break;
        }
    }

    private void TitleScreen()
    {
        ui.Card(new Rect(58, 55, 844, 430));
        ui.Text(90, 81, 600, 26, "FOREST WORK   /   A LITTLE LIFE IN THE WOODS", ui.Small);
        ui.Text(90, 131, 480, 119, ui.game.story != null ? "봄을 함께 만드는\n작은 마을" : "숲에서 만드는\n나의 하루", ui.Label(47, ui.White));
        ui.Text(92, 269, 436, 61, ui.game.story != null ? "초록 들판 너머에서 만난 새로운 이웃들.\n세 일터의 수확물로 봄 축제를 준비하세요." : "손에 맞는 도구를 챙기고, 흙길을 따라 나가세요.\n작은 수확이 쌓여 당신의 숲이 됩니다.", ui.Body);
        bool hasSave = ui.game.checkpoint != null && ui.game.checkpoint.HasSave;
        ui.Text(92, 323, 445, 29, ui.game.checkpoint != null ? ui.game.checkpoint.Summary : "새로운 숲 생활을 시작하세요", ui.Small);
        if (ui.Button(92, 365, 138, 45, "새로 시작")) ui.game.StartGame();
        if (ui.Button(241, 365, 138, 45, "이어하기", hasSave)) ui.game.checkpoint.Load();
        if (ui.Button(390, 365, 138, 45, "조작 안내")) ui.game.ShowHelp();
        ui.Panel(new Rect(563, 125, 1, 290), ui.Edge);
        ui.Text(597, 137, 257, 27, "오늘도, 한 걸음씩", ui.Label(23, ui.Gold));
        ui.Text(597, 194, 257, 132, ui.game.story != null ? "01   광장의 주민에게 퀘스트 받기\n\n02   서쪽 숲 · 북쪽 광산 · 동쪽 농장\n\n03   아이템을 주워 주민에게 전달" : "01   마을 광장에서 도끼 챙기기\n\n02   표지판을 따라 일터 찾기\n\n03   수확물 판매로 도구 구매 · 빚 갚기", ui.Body);
        ui.Text(597, 354, 257, 23, "나의 목표", ui.Small);
        ui.Text(597, 382, 257, 34, ui.game.story != null ? "봄 축제 준비" : "$" + ui.game.initialDebt.ToString("N0") + " 상환", ui.Number);
        ui.Text(92, 446, 740, 21, "새 게임은 현재 진행을 초기화합니다. 이전 체크포인트는 다시 저장할 때까지 유지됩니다.", ui.Small);
    }

    private void HelpScreen()
    {
        ui.Card(new Rect(100, 48, 760, 444));
        ui.Text(132, 70, 650, 24, "FIELD GUIDE  /  숲 생활 안내서", ui.Small);
        ui.Text(132, 106, 650, 50, "도구 하나면 충분한 시작", ui.Label(32, ui.White));
        ui.Text(132, 181, 330, 215, "WASD 이동 · Shift 달리기 · Space 점프\nE 도구 획득 · 장착 / 주민 대화\n1~8 도구 선택 · I 자원 가방\n마우스 시선과 도구 움직이기\n도구가 부딪히면 시선도 멈춥니다\n숲지기와 대화하여 체크포인트 저장\nEsc 휴식 · 저장 시점으로 돌아가기", ui.Label(16, ui.White));
        ui.Panel(new Rect(479, 184, 1, 200), ui.Edge);
        ui.Text(507, 181, 310, 30, "작업의 순서", ui.Label(21, ui.Gold));
        ui.Text(507, 226, 310, 159, ui.game.story != null ? "1 도끼 · 서쪽 숲에서 목재\n2 곡괭이 · 북쪽 광산에서 돌\n3 괭이 · 동쪽 농장에서 채소\n\n주민에게 퀘스트를 수락한 뒤\n아이템을 전달하고 진행을 저장하세요" : "벌목은 도끼, 채광은 곡괭이로\n\n모든 작업 구역에 바로 들어갈 수 있어요\n\n수확물을 주워 상인에게 판매하세요\n\n판매한 돈으로 도구 구매 · 빚 상환", ui.Label(14, ui.White));
        if (ui.Button(132, 420, 696, 43, "시작 화면으로")) ui.game.ReturnToTitle();
    }

    private void PauseScreen()
    {
        ui.Card(new Rect(251, 51, 458, 433));
        ui.Text(285, 77, 390, 23, "TAKE A BREATH  /  잠깐의 휴식", ui.Small);
        ui.Text(285, 115, 390, 49, "숲은 기다려 줍니다", ui.Label(31, ui.White));
        ui.Text(285, 179, 390, 28, "완료한 작업 " + ui.game.CompletedJobs + "회   ·   보유 $" + ui.game.Money.ToString("N0"), ui.Small);
        if (ui.Button(285, 222, 390, 42, "계속하기 · Esc")) ui.game.Resume();
        if (ui.Button(285, 276, 390, 42, "저장 시점으로 돌아가기", ui.game.checkpoint != null && ui.game.checkpoint.HasSave)) confirmLoad = true;
        if (ui.Button(285, 330, 390, 42, "새로 시작하기")) confirmRestart = true;
        if (ui.Button(285, 384, 390, 42, "시작 화면으로")) ui.game.ReturnToTitle();
        ui.Text(285, 441, 390, 22, ui.game.checkpoint != null ? ui.game.checkpoint.Summary : "숲지기에게서 진행을 저장하세요", ui.Small);
    }

    private void RestartScreen()
    {
        ui.Card(new Rect(236, 99, 488, 340));
        ui.Text(270, 124, 420, 24, "A FRESH START  /  다시 시작", ui.Label(14, ui.Gold));
        ui.Text(270, 166, 420, 48, "새 하루를 시작할까요?", ui.Label(29, ui.White));
        ui.Text(270, 229, 420, 81, "돈과 빚, 획득한 도구와 자원,\n밭과 작업 진행이 처음 상태로 돌아갑니다.\n이 작업은 되돌릴 수 없습니다.", ui.Body);
        if (ui.Button(270, 347, 195, 48, "취소 · 돌아가기")) confirmRestart = false;
        if (ui.Button(480, 347, 210, 48, "초기화하고 시작")) { confirmRestart = false; ui.game.StartGame(); }
    }

    private void SuccessScreen()
    {
        ui.Card(new Rect(193, 79, 574, 383));
        ui.Text(229, 108, 502, 28, "A DAY WELL SPENT  /  당신이 해냈어요", ui.Label(15, ui.Gold));
        ui.Text(229, 164, 502, 58, "이제, 온전히 나의 숲", ui.Label(35, ui.White));
        ui.Text(229, 241, 502, 69, (ui.game.story != null ? "마을의 봄 축제 준비를 마쳤습니다!\n완료한 작업 " : "빚을 모두 갚았습니다.\n완료한 작업 ") + ui.game.CompletedJobs + "회  ·  남은 돈 $" + ui.game.Money.ToString("N0"), ui.Body);
        if (ui.Button(229, 351, 240, 53, ui.game.story != null ? "마을로 돌아가기" : "새 하루 시작하기")) { if (ui.game.story != null) ui.game.Resume(); else confirmRestart = true; }
        if (ui.Button(485, 351, 246, 53, "시작 화면으로")) ui.game.ReturnToTitle();
    }

    private void LoadScreen()
    {
        ui.Card(new Rect(236, 115, 488, 310));
        ui.Text(270, 147, 420, 45, "저장 시점으로 돌아갈까요?", ui.Label(27, ui.White));
        ui.Text(270, 213, 420, 86, "저장 이후의 진행은 사라집니다.\n위치 · 돈 · 도구 · 자원 · 날짜 · 시세를 복원합니다.\n" + ui.game.checkpoint.Summary, ui.Body);
        if (ui.Button(270, 337, 195, 48, "취소")) confirmLoad = false;
        if (ui.Button(480, 337, 210, 48, "불러오기")) { confirmLoad = false; ui.game.checkpoint.Load(); }
    }
    private void DialogueScreen()
    {
        var npc = ui.game.ActiveNpc;
        if (npc == null) return;
        ui.Card(new Rect(145, 227, 670, 260));
        ui.Text(175, 246, 610, 35, npc.displayName, ui.Label(25, ui.Gold));
        var story = ui.game.story;
        bool questResident = story != null && System.Array.Exists(story.chapters, c => c.resident == npc);
        string line = questResident ? story.Dialogue(npc) : npc.lines != null && npc.lines.Length > 0 ? npc.lines[Mathf.Clamp(ui.game.DialogueLine, 0, npc.lines.Length - 1)] : "숲에서 잠시 쉬어 가세요.";
        ui.Text(175, 294, 610, 80, line, ui.Body);
        if (ui.Button(175, 402, 190, 45, "진행 저장", npc.checkpoint && ui.game.checkpoint != null)) ui.game.checkpoint.Save(npc);
        if (questResident)
        {
            if (ui.Button(385, 402, 190, 45, story.Accepted ? "아이템 전달" : "퀘스트 수락", story.CanAct(npc) && (!story.Accepted || story.Ready))) story.Act(npc);
        }
        else if (ui.Button(385, 402, 190, 45, "다음 대화 · E")) ui.game.NextDialogue();
        if (ui.Button(595, 402, 190, 45, "대화 종료 · Esc")) ui.game.Resume();
        ui.Text(175, 457, 610, 20, "저장하면 이전 체크포인트를 갱신합니다.", ui.Small);
    }
}
