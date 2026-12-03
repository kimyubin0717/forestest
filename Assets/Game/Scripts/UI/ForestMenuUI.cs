using UnityEngine;
using System.Linq;

[DisallowMultipleComponent]
public sealed class ForestMenuUI : MonoBehaviour
{
    public ForestGameUI ui;
    private bool confirmRestart, confirmLoad, confirmQuit, questTab,lifeTab, showSettings;
    private Vector2 taskScroll;
    private string[] worldLabels;private bool[] worldOccupied;
    private ForestGameSession.ScreenState previousState;
    private ForestNpc previousNpc;
    private void Reset() { ui = GetComponentInParent<ForestGameUI>(); }
    private void Update()
    {
        if (ui == null || ui.game == null) return;
        if (previousState != ui.game.State || previousNpc != ui.game.ActiveNpc)
        { confirmRestart = false; confirmLoad = false; confirmQuit = false; questTab = false;lifeTab=false; showSettings = false; }
        previousState = ui.game.State; previousNpc = ui.game.ActiveNpc;
    }
    public void Render()
    {
        if (ui == null || ui.game == null) return;
        if (ForestGameUI.Loading) GUI.enabled = false;   // nothing under the loading cover can be clicked
        try { RenderScreen(); } finally { GUI.enabled = true; }
    }
    private void RenderScreen()
    {
        if (confirmQuit) { QuitScreen(); return; }
        if (confirmRestart) { RestartScreen(); return; }
        if (confirmLoad) { LoadScreen(); return; }
        if (showSettings) { SettingsScreen(); return; }
        switch (ui.game.State)
        {
            case ForestGameSession.ScreenState.Narrative: ui.game.narrative.Render(ui); break;
            case ForestGameSession.ScreenState.Title: TitleScreen(); break;
            case ForestGameSession.ScreenState.Worlds: WorldScreen(); break;
            case ForestGameSession.ScreenState.Help: HelpScreen(); break;
            case ForestGameSession.ScreenState.Pause: PauseScreen(); break;
            case ForestGameSession.ScreenState.Success: SuccessScreen(); break;
            case ForestGameSession.ScreenState.Dialogue: DialogueScreen(); break;
            case ForestGameSession.ScreenState.Sleeping: SleepScreen(); break;
            case ForestGameSession.ScreenState.Record:
            case ForestGameSession.ScreenState.Journal:
            case ForestGameSession.ScreenState.Settlement: if (ui.expeditionPanel != null) ui.expeditionPanel.Render(); break;
        }
    }
    private void TitleScreen()
    {
        ui.Round(new Rect(65, 53, 284, 32), Color.Lerp(ui.Ink, ui.Wash, .45f));
        ui.Text(77, 53, 260, 32, "✦   SPRING CHAPTER   /   봄 축제 이야기", ui.Label(11, ui.Gold));
        var heading = ui.Label(54, ui.White); heading.fontStyle = FontStyle.Bold;
        ui.Text(65, 112, 465, 71, "숲에서 모으고,", heading);
        heading = ui.Label(54, ui.Gold); heading.fontStyle = FontStyle.Bold;
        ui.Text(65, 182, 470, 71, "마을에서 나누다.", heading);
        ui.Text(67, 269, 436, 31, "도구를 챙기고, 이웃을 만나보세요.", ui.Label(15, ui.Muted));
        bool hasSave = ui.game.checkpoint != null && ui.game.checkpoint.HasSave;
        ui.Text(67, 315, 445, 24, hasSave ? ui.game.checkpoint.Summary : "새로운 숲 생활을 시작하세요", ui.Label(11, ui.Muted));
        if (ui.Button(67, 356, 137, 48, "이야기 시작  ↗", true, true)){if(hasSave)confirmRestart=true;else ui.StartWithLoading(ui.game.BeginNewStory);}
        if (ui.Button(213, 356, 137, 48, "이어하기", hasSave)) ui.StartWithLoading(() => ui.game.checkpoint.Load());
        if (ui.Button(359, 356, 137, 48, "조작 안내")) ui.game.ShowHelp();
        // Spun in the shader, not with GUI.matrix: a rotated IMGUI quad snaps to pixels and the planet shook.
        float spin = ui.reduceMotion ? 0 : Time.unscaledTime * 9 % 360;
        ui.SpinIcon(new Rect(534, 64, 400, 400), "planet-" + ui.ThemeIndex, Color.white, spin);
        ui.SpinIcon(new Rect(534, 64, 400, 400), "planet-" + (ui.ThemeIndex + 1) % 4, new Color(1, 1, 1, ui.ThemeProgress), spin);
        FloatingLabel(new Rect(770, 88, 150, 67), 6, "EXPLORE", "숲 · 광산 · 농장");
        FloatingLabel(new Rect(549, 329, 142, 67), -7, "OUR VILLAGE", "이웃과 함께");
        ui.Icon(new Rect(565, 95, 34, 34), "sparkle", ui.Gold);
        ui.Icon(new Rect(912, 334, 21, 21), "sparkle", ui.Secondary);
        ui.Text(668, 417, 260, 20, "WOOD · STONE · HARVEST", ui.Label(9, ui.Muted, TextAnchor.MiddleCenter));
        if(ui.game.checkpoint!=null&&ui.Button(67,410,137,32,"월드 선택")){worldLabels=null;ui.game.ShowWorlds();}
        if(ui.Button(213,410,137,32,"설정"))showSettings=true;
        if(ui.Button(359,410,137,32,"게임 종료",!Application.isEditor))confirmQuit=true;
        ui.Panel(new Rect(65, 461, 45, 1), ui.Edge);
        ui.Text(120, 452, 620, 20, "CHOP THE WOOD. MINE THE STONE. GROW TOGETHER.", ui.Label(9, ui.Muted));
    }
    private void WorldScreen()
    {
        var checkpoint=ui.game.checkpoint;if(checkpoint==null){ui.game.ReturnToTitle();return;}
        if(worldLabels==null){worldLabels=new string[3];worldOccupied=new bool[3];for(int i=0;i<3;i++)worldLabels[i]=checkpoint.SlotSummary(i,out worldOccupied[i]);}
        ui.Card(new Rect(125,55,710,430));ui.Text(160,80,620,50,"나의 월드",ui.Title);
        for(int i=0;i<3;i++)
        {
            float y=155+i*80;ui.Text(160,y,470,60,worldLabels[i],ui.Small);
            if(ui.Button(650,y+8,145,40,checkpoint.WorldSlot==i?"선택됨":"선택",true,checkpoint.WorldSlot==i))checkpoint.SelectWorld(i);
        }
        if(ui.Button(160,420,635,40,"시작 화면으로"))ui.game.ReturnToTitle();
    }
    private void FloatingLabel(Rect rect, float angle, string caption, string title)
    {
        var matrix = GUI.matrix;
        GUI.matrix = matrix * Matrix4x4.TRS(rect.center, Quaternion.Euler(0, 0, angle), Vector3.one) * Matrix4x4.Translate(-rect.center);
        ui.Card(rect, new Color(ui.Ink.r, ui.Ink.g, ui.Ink.b, .88f), false);
        ui.Text(rect.x + 18, rect.y + 9, rect.width - 36, 18, caption, ui.Label(9, ui.Gold));
        ui.Text(rect.x + 18, rect.y + 30, rect.width - 36, 24, title, ui.Label(16, ui.Gold));
        GUI.matrix = matrix;
    }
    private void HelpScreen()
    {
        ui.Card(new Rect(100,48,760,444));
        ui.Text(132,70,650,24,"FIELD GUIDE  /  조작법",ui.Label(11,ui.Muted));
        ui.Text(132,106,650,48,"숲 생활 조작법",ui.Label(32,ui.White));
        ui.Text(132,167,330,28,"이동 · 메뉴",ui.Label(19,ui.Gold));
        ui.Text(132,207,330,195,"WASD 이동 · Shift 달리기\nSpace 점프 · 마우스 시점\nE 대화·줍기·문·승하차\n1~3 장비 선택 · I 가방\nJ 기록 · M 지도 열기/닫기\nEsc 휴식 메뉴\nHome 광산 안전 귀환\n화면 클릭 · 시점 조작 재개",ui.Label(14,ui.White));
        ui.Panel(new Rect(479,174,1,228),ui.Edge);
        ui.Text(507,167,310,28,"작업 · 대화 · 탈것",ui.Label(19,ui.Gold));
        ui.Text(507,207,310,195,"도끼·곡괭이: 마우스로 휘두르기\n곡괭이: 위로 준비, 아래로 찍기\n드릴: 좌클릭 누르고 채굴\n맨손: 좌/우클릭 펀치\nX 선택한 탈것 호출·승하차\n굴착기: 좌/우클릭 반경 4m 굴착\n비밀의 방 발견 시 지진·전체 붕괴 · R/F·T/G·Q/Z 관절\n대화: E·Space·Enter 읽기/다음\n선택지: 좌우 방향키·Enter",ui.Label(13,ui.White));
        if(ui.Button(132,430,696,40,ui.game.HelpReturnsToPause?"휴식 메뉴로 · Esc":"시작 화면으로 · Esc"))ui.game.CloseHelp();
    }
    private void PauseScreen()
    {
        ui.Card(new Rect(251,34,458,472));
        ui.Text(285,57,390,23,"TAKE A BREATH  /  잠깐의 휴식",ui.Label(11,ui.Muted));
        ui.Text(285,95,390,49,"숲은 기다려 줍니다",ui.Label(31,ui.White));
        ui.Text(285,152,390,28,"완료한 작업 "+ui.game.CompletedJobs+"회",ui.Small);
        if(ui.Button(285,194,390,36,"계속하기 · Esc",true,true))ui.game.Resume();
        bool needsHelp=ui.game.quests!=null&&ui.game.quests.NeedsControlsHelp;
        if(ui.Button(285,236,390,36,needsHelp?"조작법 · 확인하기":"조작법",true,needsHelp))ui.game.ShowHelp();
        if(ui.Button(285,278,390,36,"설정"))showSettings=true;
        if(ui.Button(285,320,390,36,"저장 시점으로 돌아가기",ui.game.checkpoint!=null&&ui.game.checkpoint.HasSave))confirmLoad=true;
        if(ui.Button(285,362,390,36,"새로 시작하기"))confirmRestart=true;
        if(ui.Button(285,404,190,36,"시작 화면으로"))ui.game.ReturnToTitle();
        if(ui.Button(485,404,190,36,"게임 종료",!Application.isEditor))confirmQuit=true;
        ui.Text(285,448,390,40,ui.game.checkpoint!=null?ui.game.checkpoint.Summary:"새로운 숲 생활을 시작하세요",ui.Label(11,ui.Muted));
    }
    public bool RenderFilmSettings(){showSettings=true;SettingsScreen();return showSettings;}
    private void SettingsScreen()
    {
        ui.Card(new Rect(150, 24, 660, 492));
        ui.Text(190, 42, 580, 34, "설정 · 화면 · 소리 · 조작", ui.Label(25, ui.White));
        ForestAudioSettings.Music = VolumeRow(95, "배경 음악·환경음", "대화 중 자동으로 줄어듭니다", ForestAudioSettings.Music);
        ForestAudioSettings.Effects = VolumeRow(190, "효과음", "도구·채굴·상호작용", ForestAudioSettings.Effects);
        ui.Text(190, 310, 280, 25, "마우스 민감도", ui.Label(17, ui.White));
        float current = ForestAccessibility.Sensitivity(ui.game.view != null ? ui.game.view.mouseSensitivity : .12f);
        float sensitivity = GUI.HorizontalSlider(new Rect(190, 352, 280, 18), current, .04f, .3f);
        if (!Mathf.Approximately(current, sensitivity)) ForestAccessibility.SetSensitivity(sensitivity);
        if (ui.Button(190, 395, 280, 36, ui.reduceMotion ? "움직임 줄이기 · 켜짐" : "움직임 줄이기 · 꺼짐"))
        { ui.reduceMotion = !ui.reduceMotion; ForestAccessibility.ReducedMotion = ui.reduceMotion; }

        ui.Text(510, 95, 260, 25, "화면 모드", ui.Label(18, ui.White));
        bool fullscreen = ForestDisplaySettings.Fullscreen;
        if (ui.Button(510, 134, 125, 36, "창 모드", !Application.isEditor, !fullscreen)) ForestDisplaySettings.SetFullscreen(false);
        if (ui.Button(645, 134, 125, 36, "전체화면", !Application.isEditor, fullscreen)) ForestDisplaySettings.SetFullscreen(true);
        ui.Text(510, 181, 260, 40, Application.isEditor ? "화면 전환은 EXE에서 적용됩니다" : "선택한 화면 모드가 바로 적용됩니다", ui.Label(12, ui.Muted));
        ui.Text(510, 248, 260, 25, "대사 출력 속도", ui.Label(17, ui.White));
        string[] names = { "즉시 표시", "보통", "천천히" }; float[] speeds = { 0, 60, 35 };
        for (int i = 0; i < 3; i++) if (ui.Button(510 + i * 89, 286, 82, 32, names[i], true, Mathf.Approximately(ForestAccessibility.TextSpeed, speeds[i]))) ForestAccessibility.TextSpeed = speeds[i];
        ui.Text(510, 335, 260, 48, "화면·소리·조작 설정은\n다음 실행에도 유지됩니다", ui.Label(12, ui.Muted));
        if (ui.Button(190, 455, 580, 38, "돌아가기 · 설정 저장됨", true, true)) showSettings = false;
    }
    private float VolumeRow(float y, string label, string help, float value)
    {
        ui.Text(190, y, 200, 26, label, ui.Label(18, ui.White));
        ui.Text(190, y + 26, 280, 20, help, ui.Label(11, ui.Muted));
        ui.Text(390, y, 80, 26, Mathf.RoundToInt(value * 100) + "%", ui.Label(18, ui.Gold, TextAnchor.MiddleRight));
        if (ui.Button(190, y + 52, 34, 28, "−")) value -= .1f;
        var bar = new Rect(234, y + 60, 192, 12);
        ui.Round(bar, ui.Edge); ui.Round(new Rect(bar.x, bar.y, bar.width * value, bar.height), ui.Gold);
        value = GUI.HorizontalSlider(new Rect(bar.x, bar.y - 8, bar.width, bar.height + 16), value, 0f, 1f, GUIStyle.none, GUIStyle.none);
        if (ui.Button(436, y + 52, 34, 28, "+")) value += .1f;
        return Mathf.Clamp01(Mathf.Round(value * 100f) / 100f);
    }
    private void QuitScreen()
    {
        ui.Card(new Rect(236, 115, 488, 310));
        ui.Text(270, 147, 420, 45, "게임을 종료할까요?", ui.Label(27, ui.White));
        ui.Text(270, 213, 420, 86, "저장 이후의 진행은 저장되지 않습니다.\n저장이 필요하면 취소 후 저장해주세요.", ui.Body);
        if (ui.Button(270, 337, 195, 48, "취소 · 돌아가기")) confirmQuit = false;
        if (ui.Button(480, 337, 210, 48, "게임 종료", !Application.isEditor, true)) Application.Quit();
    }
    private void RestartScreen()
    {
        ui.Card(new Rect(236, 99, 488, 340));
        ui.Text(270, 124, 420, 24, "A FRESH START  /  다시 시작", ui.Label(14, ui.Gold));
        ui.Text(270, 166, 420, 48, "새 하루를 시작할까요?", ui.Label(29, ui.White));
        ui.Text(270, 229, 420, 81, "도구·자원·작업 진행을 초기화합니다.", ui.Body);
        if (ui.Button(270, 347, 195, 48, "취소 · 돌아가기")) confirmRestart = false;
        if (ui.Button(480, 347, 210, 48, "초기화하고 시작", true, true)) { confirmRestart = false; ui.StartWithLoading(ui.game.BeginNewStory); }
    }
    private void LoadScreen()
    {
        ui.Card(new Rect(236, 115, 488, 310));
        ui.Text(270, 147, 420, 45, "저장 시점으로 돌아갈까요?", ui.Label(27, ui.White));
        ui.Text(270, 213, 420, 86, "저장 이후의 진행은 사라집니다.\n저장한 진행을 불러옵니다.\n" + ui.game.checkpoint.Summary, ui.Body);
        if (ui.Button(270, 337, 195, 48, "취소")) confirmLoad = false;
        if (ui.Button(480, 337, 210, 48, "불러오기", true, true)) { confirmLoad = false; ui.StartWithLoading(() => ui.game.checkpoint.Load()); }
    }
    private void SuccessScreen()
    {
        if(ui.game.narrative!=null&&ui.game.narrative.Active){ui.game.narrative.Render(ui);return;}
        ui.Card(new Rect(180, 80, 600, 380), Color.Lerp(ui.Ink, ui.Wash, .25f), false);
        ui.Icon(new Rect(461, 116, 38, 50), "sparkle", ui.Gold);
        ui.Text(220, 178, 520, 24, ui.game.expedition != null && ui.game.expedition.ActiveEnding == "B" ? "ENDING B · BEYOND THE GIVEN PURPOSE" : "ENDING A · A NEW NEIGHBOR", ui.Label(11, ui.Gold, TextAnchor.MiddleCenter));
        var title = ui.Label(32, ui.White, TextAnchor.MiddleCenter);
        title.font = ui.Serif; title.fontStyle = FontStyle.Bold;
        ui.Text(220, 220, 520, 54, (ui.game.expedition != null && ui.game.expedition.ActiveEnding == "B" ? "주어진 목적 너머로" : "이 마을의 이웃"), title);
        ui.Text(220, 292, 520, 56, "FOREST  ·  이야기와 탐험\n플레이해 주셔서 감사합니다.", ui.Label(17, ui.Muted, TextAnchor.MiddleCenter));
        if (ui.Button(220, 383, 253, 45, "계속 살아가기", true, true)) ui.game.Resume();
        if (ui.Button(487, 383, 253, 45, "시작 화면으로")) ui.game.ReturnToTitle();
    }
    private void SleepScreen()
    {
        float offset = ui.reduceMotion ? 0 : Mathf.Sin(ui.ScreenAge * Mathf.PI * 2 / 3) * 7;
        // 따뜻한 등불빛 달과 크림색 글씨: 숲속 집의 밤
        ui.Text(461, 183 + offset, 38, 50, "☾", ui.Label(38, new Color(1f, .86f, .60f), TextAnchor.MiddleCenter));
        ui.Text(340, 258, 280, 40, "잠자는 중" + new string('.', Mathf.FloorToInt(ui.ScreenAge) % 6), ui.Label(24, new Color(.96f, .93f, .86f), TextAnchor.MiddleCenter));
        ui.Text(280, 308, 400, 38, "다음 날 아침을 준비합니다", ui.Label(24, new Color(.96f, .93f, .86f), TextAnchor.MiddleCenter));
    }
    private void ConversationHeading(ForestNpc npc, float y, string speaker = null)
    {
        ui.Text(48, y, 575, 30, string.IsNullOrEmpty(speaker)?npc.displayName:speaker, ui.Label(22, ui.Gold));
        ui.Round(new Rect(734, y, 178, 30), ui.Neutral);
        if(ui.game.quests!=null&&ui.Button(636,y,96,30,"생활 과제",true,lifeTab)){lifeTab=true;questTab=false;}
        if (ui.Button(738, y, 80, 30, "대화", true, !questTab&&!lifeTab)){questTab = false;lifeTab=false;}
        if (ui.Button(824, y, 84, 30, "축제", true, questTab)){questTab = true;lifeTab=false;}
    }
    private void DialogueScreen()
    {
        var game = ui.game; var npc = game.ActiveNpc;
        if (npc == null) return;
        if(lifeTab){LifeTasks(npc);return;}
        if (questTab) { QuestScreen(npc); return; }
        string[] lines=game.DialogueLines;
        int count=lines!=null?lines.Length:0,line=Mathf.Clamp(game.DialogueLine,0,Mathf.Max(0,count-1));
        string speaker;string content=ForestDialogueReader.Content(count>0?lines[line]:"숲에서 잠시 쉬어 가세요.",out speaker);
        ui.Card(new Rect(24,DialogueTop,912,524-DialogueTop));
        ConversationHeading(npc,DialogueTop+12,speaker=="플레이어"?"나":speaker);
        ui.ReadDialogue("npc:"+npc.GetInstanceID()+":"+line+":"+game.DiscussingRecord,content,new Rect(48,DialogueTop+53,864,64));
        bool next=ui.reader.NextKey();
        if(ui.Button(48,476,76,34,"이전",line>0))game.PreviousDialogue();
        ui.Text(134,476,82,34,(line+1)+" / "+Mathf.Max(1,count),ui.Label(12,ui.Muted));
        var merchant=npc.GetComponent<ForestMerchant>();
        if(ui.Button(226,476,168,34,merchant!=null?"판매·상환":"생활 과제"))
        {if(merchant!=null){game.Resume();game.OpenShop();}else{lifeTab=true;questTab=false;}}
        if(game.expedition!=null&&game.expedition.EndingBSeen&&!game.DiscussingRecord&&ForestVillageStory.RecordDiscussion(npc,game).Length>0&&ui.Button(406,476,218,34,"마지막 기록 이야기"))game.DiscussRecord();
        if(ui.Button(634,476,150,34,!ui.reader.Complete?"모두 보기":line+1<count?"다음 →":"대화 마침",true,true))next=true;
        if(next&&ui.reader.Advance()){if(line+1<count)game.NextDialogue();else game.Resume();}
        if(ui.Button(794,476,118,34,"닫기 · Esc"))game.Resume();
    }
    public const float DialogueTop = 352;
    private void LifeTasks(ForestNpc npc)
    {
        var progress=ui.game.quests;ui.Card(new Rect(24,DialogueTop,912,524-DialogueTop));ConversationHeading(npc,DialogueTop+12);
        var ids=ForestQuestProgress.Ids.Where(id=>!progress.Hidden(id)&&ForestVillageStory.AssignedTo(id,npc)).ToArray();
        const float row=52;
        taskScroll=GUI.BeginScrollView(new Rect(48,DialogueTop+50,864,512-(DialogueTop+50)),taskScroll,new Rect(0,0,840,ids.Length*row));
        for(int i=0;i<ids.Length;i++)
        {
            string id=ids[i];var task=progress.Get(id);float y=i*row;
            ui.Text(0,y,550,24,ForestQuestProgress.Titles[System.Array.IndexOf(ForestQuestProgress.Ids,id)]+(task.completed?" · 완료":task.accepted?" · 진행 중":""),ui.Label(16,ui.White));
            ui.Text(0,y+24,560,22,progress.Hint(id),ui.Label(11,ui.Muted));
            if(ui.Button(580,y+8,150,32,task.completed?"완료":!task.accepted?"수락":"완료 확인",!task.completed&&(!task.accepted||progress.CanComplete(id)),true))progress.Act(id);
            if(task.accepted&&!task.completed&&ui.Button(740,y+8,70,32,"거절"))progress.Cancel(id);
        }
        GUI.EndScrollView();
    }
    private void QuestScreen(ForestNpc npc)
    {
        var story = ui.game.story;
        var chapter = story != null ? story.Current : null;
        ui.Card(new Rect(24, DialogueTop, 912, 524 - DialogueTop)); ConversationHeading(npc, DialogueTop + 12);
        bool current = chapter != null && chapter.resident == npc;
        ui.Text(48, DialogueTop + 46, 520, 28, current ? chapter.title : story != null && story.Complete ? "봄 축제 준비 완료" : "주민의 부탁", ui.Label(20, ui.White));
        ui.Text(48, DialogueTop + 76, 864, 44, story != null ? story.Dialogue(npc) : "오늘은 새로운 부탁이 없어요.", ui.Label(14, ui.Muted));
        if (current)
        {
            // 납품 정보는 제목 줄 오른쪽에 붙여 창 높이를 늘리지 않는다.
            var row = new Rect(580, DialogueTop + 44, 332, 30);
            ui.Round(row, Color.Lerp(ui.Ink, ui.Wash, .55f));
            ui.ResourceIcon(new Rect(row.x + 10, row.y + 4, 22, 22), chapter.item);
            ui.Text(row.x + 40, row.y, 130, 30, ForestResourceInventory.Name(chapter.item), ui.Label(13, ui.White));
            ui.Text(row.x + 170, row.y, 80, 30, ui.game.resources.Count(chapter.item) + " / " + chapter.amount, ui.Label(13, ui.Gold));
            ui.Text(row.x + 250, row.y, 72, 30, story.Accepted ? "진행 중" : "수락 전", ui.Label(11, ui.Muted, TextAnchor.MiddleRight));
            if (!story.Accepted)
            {
                if (ui.Button(48, 476, 426, 34, "수락", story.CanAct(npc), true)) story.Act(npc);
                if (ui.Button(486, 476, 426, 34, "거절")) questTab = false;
            }
            else
            {
                if (ui.Button(48, 476, 426, 34, "아이템 전달", story.CanAct(npc) && story.Ready, true))
                {
                    int step = story.Step;
                    if (story.Act(npc) && story.Step > step) { if (ui.hud != null) ui.hud.ShowQuestComplete(); if(ui.game.State==ForestGameSession.ScreenState.Dialogue)ui.game.Resume(); }
                }
                if (ui.Button(486, 476, 426, 34, "대화로 돌아가기")) questTab = false;
            }
        }
        else if (ui.Button(48, 476, 864, 34, "대화로 돌아가기")) questTab = false;
    }
}
