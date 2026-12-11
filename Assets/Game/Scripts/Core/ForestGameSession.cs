using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>화면 전환과 한 판의 시작/초기화를 조정합니다. 세부 작업은 연결한 컴포넌트에 위임합니다.</summary>
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public sealed class ForestGameSession : MonoBehaviour
{
    public enum ScreenState { Title, Help, Playing, Pause, Shop, Success, Inventory, Dialogue, Sleeping, Record, Journal, Settlement, Worlds, Narrative, Production }
    public ScreenState State { get; private set; } = ScreenState.Title;

    [Header("드래그 연결 — Hierarchy의 ForestPlayer")]
    [Tooltip("ForestPlayer의 ForestPlayerController")]
    public ForestPlayerController player;
    [Tooltip("같은 플레이어의 ForestFirstPersonView")]
    public ForestFirstPersonView view;
    [Tooltip("같은 플레이어의 ForestFirstPersonTool")]
    public ForestFirstPersonTool tool;
    [Tooltip("같은 플레이어의 ForestPlayerInventory")]
    public ForestPlayerInventory inventory;
    [Header("드래그 연결 — Game Systems의 지갑과 Tool Shop")]
    public ForestWallet wallet;
    public ForestShop shop;
    public ForestResourceInventory resources;
    [Header("숲 생활 시스템")]
    public ForestWorldClock clock;
    public ForestMarket market;
    public ForestCheckpoint checkpoint;
    public ForestStoryQuests story;
    public ForestExpedition expedition;
    public ForestFarmProgress farm;
    public ForestProduction production;
    public ForestQuestProgress quests;
    public ForestNarrative narrative;
    public Transform newGameSpawn;
    public ForestOpeningConversation opening;
    public bool DiscussingRecord { get; private set; }
    public string[] DialogueLines => dialogueLines;
    private string[] dialogueLines = new string[0];
    public void DiscussRecord(){if(State==ScreenState.Dialogue&&expedition!=null&&expedition.EndingBSeen&&ForestVillageStory.RecordDiscussion(ActiveNpc,this).Length>0){DiscussingRecord=true;DialogueLine=0;dialogueLines=ForestVillageStory.RecordDiscussion(ActiveNpc,this);}}
    public ForestNpc ActiveNpc { get; private set; }
    public int DialogueLine { get; private set; }
    public ForestMerchant ActiveMerchant { get; private set; }
    [Header("드래그 연결 — 월드의 도끼와 작업 대상")]
    [Tooltip("바닥 도끼의 ForestToolPickup. 손에 든 도끼 모델과 다릅니다.")]
    public ForestToolPickup pickup;
    [Tooltip("월드의 모든 ForestWorkTree. 연결 메뉴로 현재 씬을 수집할 수 있습니다.")]
    public ForestWorkTree[] trees = new ForestWorkTree[0];
    [Tooltip("다섯 작업 구역의 ForestWorkZone")]
    public ForestWorkZone[] zones = new ForestWorkZone[0];

    public int Money => wallet != null ? wallet.Money : 0;
    public int Debt => wallet != null ? wallet.Debt : 0;
    public int CompletedJobs => wallet != null ? wallet.CompletedJobs : 0;
    public int SelectedSlot => inventory != null ? inventory.SelectedSlot : 0;
    public bool CanChop => inventory != null && inventory.CanChop;
    public int Efficiency => inventory != null ? inventory.Efficiency : 1;
    public string Notice { get; private set; }
    public bool IsPlaying => State == ScreenState.Playing;
    public bool CanControl => IsPlaying && view != null && view.CursorCaptured && !ForestGameUI.Loading && !ForestContinuousMine.AnyBusy;

    private readonly System.Collections.Generic.Dictionary<Renderer,bool> readingRenderers = new System.Collections.Generic.Dictionary<Renderer,bool>();
    private Vector3 spawn;
    private Quaternion spawnRotation;
    private float noticeUntil;
    public bool NoticeImportant { get; private set; }

    // 기존 씬의 설정을 한 번 이전하기 위한 데이터. 실제 편집 위치는 Inventory/Wallet입니다.
    [SerializeField, HideInInspector, FormerlySerializedAs("toolModels")] private GameObject[] savedModels = new GameObject[8];
    [SerializeField, HideInInspector, FormerlySerializedAs("toolNames")] private string[] savedNames = { "도끼", "곡괭이", "괭이", "망치", "삽", "개량 도끼", "빈 칸", "빈 칸" };
    [SerializeField, HideInInspector, FormerlySerializedAs("prices")] private int[] savedPrices = { 0, 300, 300, 250, 250, 500, 0, 0 };
    [SerializeField, HideInInspector, FormerlySerializedAs("efficiencies")] private int[] savedEfficiencies = { 1, 1, 1, 1, 1, 2, 0, 0 };
    [SerializeField, HideInInspector, FormerlySerializedAs("initialMoney")] private int savedMoney;
    [SerializeField, HideInInspector, FormerlySerializedAs("initialDebt")] private int savedDebt = 1000000;
    [SerializeField, HideInInspector] private bool settingsTransferred;

    // 기존 생성 도구의 접근 경로를 유지합니다. 실제 데이터와 상태는 담당 컴포넌트가 소유합니다.
    public GameObject[] toolModels { get => inventory != null ? inventory.toolModels : savedModels; set { savedModels = value; if (inventory != null) inventory.toolModels = value; } }
    public string[] toolNames { get => inventory != null ? inventory.toolNames : savedNames; set { savedNames = value; if (inventory != null) inventory.toolNames = value; } }
    public int[] prices { get => inventory != null ? inventory.prices : savedPrices; set { savedPrices = value; if (inventory != null) inventory.prices = value; } }
    public int[] efficiencies { get => inventory != null ? inventory.efficiencies : savedEfficiencies; set { savedEfficiencies = value; if (inventory != null) inventory.efficiencies = value; } }
    public int initialMoney { get => wallet != null ? wallet.initialMoney : savedMoney; set { savedMoney = value; if (wallet != null) wallet.initialMoney = value; } }
    public int initialDebt { get => wallet != null ? wallet.initialDebt : savedDebt; set { savedDebt = value; if (wallet != null) wallet.initialDebt = value; } }

    /// <summary>기존 설정을 한 번만 이전합니다. 다시 실행해도 Inspector에서 바꾼 값을 유지합니다.</summary>
    public void TransferExistingSettings()
    {
        if (settingsTransferred || inventory == null || wallet == null) return;
        // 예전 씬의 손 도구가 있을 때만 이전합니다. 새 씬에서 수동 연결한 설정은 그대로 사용합니다.
        if (savedModels != null && System.Array.Exists(savedModels, model => model != null))
        {
            inventory.toolModels = savedModels;
            inventory.toolNames = savedNames;
            inventory.prices = savedPrices;
            inventory.efficiencies = savedEfficiencies;
            wallet.initialMoney = savedMoney;
            wallet.initialDebt = savedDebt;
        }
        settingsTransferred = true;
    }

    private void Start()
    {
        if (player == null || view == null || tool == null || inventory == null || wallet == null || shop == null)
        {
            Debug.LogError("Forest 연결 누락: Forest/Refactor/Connect Scene Components 메뉴 또는 연결 안내 문서를 확인하세요.", this);
            enabled = false;
            return;
        }
        EnsureProgress();
        spawn = player.transform.position;
        spawnRotation = player.transform.rotation;
        if (checkpoint != null) checkpoint.Refresh();
        ResetRun();
        SetScreen(ScreenState.Title);
    }

    private void Update()
    {
        if (Time.unscaledTime > noticeUntil) Notice = null;
        if (State == ScreenState.Dialogue && (ActiveNpc == null || !ActiveNpc.CanInteract(this))) Resume();
    }

    public void StartGame() { ResetRun(); SetScreen(ScreenState.Playing); }
    public void BeginNewStory(){StartGame();narrative.Show("아직 이름 없는 자리",ForestScenario.Text.prologue);opening?.Begin();}
    public void ShowNarrative(bool ending=false){SetScreen(ending?ScreenState.Success:ScreenState.Narrative);}
    public void Resume() { if(State==ScreenState.Dialogue&&DialogueLine<dialogueLines.Length)quests?.MarkDialogue(dialogueLines[DialogueLine]); SetScreen(ScreenState.Playing); }
    public void BeginSleep() { if (IsPlaying) SetScreen(ScreenState.Sleeping); }
    public void Pause() { SetScreen(ScreenState.Pause); }
    public void OpenProduction()
    {
        if (!CanControl || production == null) return;
        SetScreen(ScreenState.Production);
        ForestSounds.Play(ForestSoundId.UISelect, pitchJitter: 0f);
    }
    private ScreenState helpReturnState = ScreenState.Title;
    public bool HelpReturnsToPause => helpReturnState == ScreenState.Pause;
    public void ShowHelp()
    {
        if(State!=ScreenState.Title&&State!=ScreenState.Pause)return;
        helpReturnState=State;
        if(State==ScreenState.Pause)quests?.Record("controlsViewed");
        SetScreen(ScreenState.Help);
    }
    public void CloseHelp(){if(State==ScreenState.Help)SetScreen(helpReturnState);}
    public void OpenShop()
    {
        var merchant=ForestMerchant.Focused(this);
        if(IsPlaying&&merchant!=null)
        {
            ActiveMerchant=merchant;
            SetScreen(ScreenState.Shop);
            ForestSounds.Play(ForestSoundId.UISelect, pitchJitter: 0f);
        }
        else Notify("상인을 가까이서 바라보고 E를 누르세요");
    }
    public void OpenShopFromDialogue()
    {
        if (State != ScreenState.Dialogue || ActiveNpc == null) return;
        var merchant = ActiveNpc.GetComponent<ForestMerchant>();
        if (merchant == null || !merchant.CanTrade(this)) return;
        ActiveMerchant = merchant;
        SetScreen(ScreenState.Shop);
    }

    public void ToggleInventory()
    {
        if(State==ScreenState.Inventory)Resume();
        else if(IsPlaying&&resources!=null)SetScreen(ScreenState.Inventory);
    }
    public void ReturnToTitle() { SetScreen(ScreenState.Title); }
    public void ShowWorlds(){if(State==ScreenState.Title)SetScreen(ScreenState.Worlds);}
    public void ShowRecord()
    {
        ClearNotice();
        SetScreen(ScreenState.Record);
    }
    public void ShowSettlement() { SetScreen(ScreenState.Settlement); }
    public void ToggleJournal() { if (State == ScreenState.Journal) Resume(); else if (IsPlaying && expedition != null) SetScreen(ScreenState.Journal); }
    public void ShowSuccess() { SetScreen(ScreenState.Success); narrative?.Ending(); }
    public void OpenDialogue(ForestNpc npc)
    {
        if (!CanControl || npc == null || !npc.CanInteract(this)) return;
        if(npc.displayName.Contains("나루"))quests?.Record("leader");
        DiscussingRecord=false; ActiveNpc = npc; DialogueLine = 0;
        dialogueLines = quests != null ? quests.Unheard(npc.DialogueLines(this)) : npc.DialogueLines(this);
        if (dialogueLines.Length == 0)
            dialogueLines = new[] { quests != null && ForestQuestProgress.Ids.Any(id => quests.AvailableTo(id, npc))
                ? "생활 과제에서 부탁과 진행 상황을 확인할 수 있어요."
                : "오늘도 들러 주셨네요. 마을에서 천천히 쉬어 가세요." };
        SetScreen(ScreenState.Dialogue);
        ForestSounds.Play(ForestSoundId.UISelect, pitchJitter: 0f);
    }
    public void MarkCurrentDialogue(){if(State==ScreenState.Dialogue&&DialogueLine<dialogueLines.Length)quests?.MarkDialogue(dialogueLines[DialogueLine]);}
    public void PreviousDialogue(){if(State==ScreenState.Dialogue&&DialogueLine>0)DialogueLine--;}
    public void NextDialogue()
    {
        if (State != ScreenState.Dialogue || ActiveNpc == null) return;
        var lines=DialogueLines;
        if(DialogueLine<lines.Length)quests?.MarkDialogue(lines[DialogueLine]);
        if (lines != null && DialogueLine + 1 < lines.Length) DialogueLine++;
        else Resume();
    }

    private void SetScreen(ScreenState state)
    {
        if(state!=ScreenState.Narrative)opening?.End();
        bool reading=state==ScreenState.Dialogue||state==ScreenState.Narrative||state==ScreenState.Record;
        if(reading&&readingRenderers.Count==0&&tool!=null&&tool.viewCamera!=null)
            foreach(var renderer in tool.viewCamera.GetComponentsInChildren<Renderer>(true)){readingRenderers[renderer]=renderer.enabled;renderer.enabled=false;}
        if(!reading&&readingRenderers.Count>0){foreach(var pair in readingRenderers)if(pair.Key!=null)pair.Key.enabled=pair.Value;readingRenderers.Clear();}
        State = state;
        if(state!=ScreenState.Shop)ActiveMerchant=null;
        if(state!=ScreenState.Dialogue)ActiveNpc=null;
        if (view == null) return;
        if (IsPlaying) view.CaptureCursor();
        else view.ReleaseCursor();
    }

    public void EnsureProgress()
    {
        if(narrative==null)narrative=GetComponent<ForestNarrative>()??gameObject.AddComponent<ForestNarrative>();narrative.game=this;
        ForestScenario.Apply(this);
        if(farm==null)farm=GetComponent<ForestFarmProgress>()??gameObject.AddComponent<ForestFarmProgress>();farm.game=this;
        if(quests==null)quests=GetComponent<ForestQuestProgress>()??gameObject.AddComponent<ForestQuestProgress>();quests.game=this;
    }

    private void ResetRun()
    {
        EnsureProgress();narrative.Clear();DiscussingRecord=false;
        ForestMiningLight.Ensure(this);
        if(expedition!=null&&expedition.mine!=null)expedition.mine.continuousTerrain=ForestContinuousMine.Ensure(expedition.mine);
        foreach (var world in ForestVoxelWorld.For(this)) world.Initialize();
        if (expedition != null) expedition.ResetProgress();
        ForestResourcePickup.ClearFor(this);
        if(resources!=null)resources.Clear();
        wallet.ResetBalance();
        inventory.ResetInventory();
        if (story != null) story.ResetStory();
        else inventory.GrantTool(1);
        if (market != null) market.ResetMarket(unchecked(System.Environment.TickCount ^ System.Guid.NewGuid().GetHashCode()));
        if (clock != null) clock.ResetClock();
        ClearNotice();
        if (pickup != null) pickup.ResetPickup();
        if (trees != null)
            foreach (var target in trees) if (target != null) target.ResetWork();
        farm.ResetProgress();quests.ResetProgress();
        production?.Restore(null);
        player.ResetPosition(newGameSpawn!=null?newGameSpawn.position:spawn, newGameSpawn!=null?newGameSpawn.rotation:spawnRotation);
        view.pitch = 6f;
        view.ApplyLookDelta(Vector2.zero);
    }

    public bool HasTool(int slot) => inventory != null && inventory.HasTool(slot);
    public void GrantTool(int slot) { if (inventory != null) inventory.GrantTool(slot); }
    public bool CanWork(ForestWorkTree.WorkKind kind) => inventory != null && inventory.CanWork(kind);
    public bool BuyTool(int slot) => shop != null && shop.BuyTool(slot);
    public int Repay(int requested) => expedition != null ? expedition.RepayAtLedger(requested) : 0;

    public bool SelectSlot(int slot)
    {
        if (ForestVehicle.Mounted(this) != null) return false;
        if (inventory == null || slot < 0 || slot >= ForestPlayerInventory.SlotCount) return false;
        if (inventory.SelectSlot(slot)) return true;
        Notify(inventory.HasModel(slot) ? "상인에게서 도구를 구입하세요" : "비어 있는 칸입니다");
        return false;
    }

    public void CompleteJob(int reward, string jobName = "작업")
    {
        if (!IsPlaying || wallet == null) return;
        wallet.RecordCompletedJob();
    }

    private void ClearNotice()
    {
        Notice = null;
        NoticeImportant = false;
        noticeUntil = 0f;
    }

    public void Notify(string message)
    {
        if (Time.unscaledTime < noticeUntil && (NoticeImportant || Notice == message)) return;
        NoticeImportant = false;
        Notice = message;
        noticeUntil = Time.unscaledTime + 3f;
    }

    public void NotifyImportant(string message, float seconds = 4f)
    {
        if (Time.unscaledTime < noticeUntil && NoticeImportant && Notice == message) return;
        NoticeImportant = true;
        Notice = message;
        noticeUntil = Time.unscaledTime + seconds;
    }
}

