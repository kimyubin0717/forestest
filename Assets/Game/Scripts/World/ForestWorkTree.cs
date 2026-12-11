using UnityEngine;

/// <summary>공통 진행도/보상 처리. 대상별 규칙은 같은 오브젝트의 ForestWorkBehaviour가 담당합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestWorkTree : MonoBehaviour
{
    public enum WorkKind { Tree, Ore, Soil, Carpentry, Digging }

    [Header("연결 · 이 작업 오브젝트")]
    [Tooltip("같은 오브젝트에 붙인 나무/광석/밭/목공/굴착 스크립트를 연결합니다. 같은 오브젝트에서는 자동으로 찾습니다.")]
    public ForestWorkBehaviour behaviour;
    [Tooltip("Hierarchy의 Game Systems에 붙은 ForestGameSession을 드래그합니다.")]
    public ForestGameSession game;
    [Tooltip("작업 전 표시할 모델 또는 모델 부모 오브젝트를 드래그합니다.")]
    public GameObject visual;
    [Tooltip("도구가 실제로 접촉해야 하는 Collider를 드래그합니다. 나무는 잎을 제외한 껍질 충돌체입니다.")]
    public Collider workCollider;

    [Header("작업 설정")]
    [Tooltip("기존 씬과 생성 도구의 호환용 분류입니다. 연결한 Behaviour와 같은 종류를 선택합니다.")]
    public WorkKind kind;
    [Min(1)] public int requiredHits = 20;
    [Min(0)] public int reward = 1000;
    [Min(0f)] public float renewDelay = 6f;

    [Header("곡괭이 준비 및 선행 작업 · 필요한 대상만 연결")]
    [Tooltip("새로 추가된 대상만 체크합니다. 이전 저장에 상태가 없어도 초기 상태로 불러옵니다.")]
    public bool optionalInOlderSaves;
    public bool needsShovelPreparation;
    [Tooltip("광산 입구나 집터처럼 곡괭이 준비만 하고 보상 없이 끝나는 대상에 체크합니다.")]
    public bool preparationOnly;
    public string preparationName = "땅 평탄화";
    [Tooltip("먼저 준비해야 하는 집터/광산 입구의 ForestWorkTree를 드래그합니다. 선행 작업이 없으면 비워 둡니다.")]
    public ForestWorkTree prerequisite;
    [Tooltip("곡괭이 준비가 끝나면 표시할 모델 부모를 드래그합니다. 없으면 비워 둡니다.")]
    public GameObject preparedVisual;
    [Tooltip("최종 작업이 끝나면 표시할 작물/완성 모델 부모를 드래그합니다. 없으면 비워 둡니다.")]
    public GameObject finishedVisual;
    [Tooltip("준비 완료 후 활성화할 계단/기초/후속 작업 오브젝트들을 넣습니다.")]
    public GameObject[] unlockObjects;

    public bool Prepared { get; private set; }
    public int Progress { get; private set; }
    public bool Completed { get; private set; }
    public float Fraction => Mathf.Clamp01((float)Progress / Mathf.Max(1, requiredHits));

    private int lastStroke = -1;
    private float renewTimer;
    private Vector3 baseScale;
    private float flash;

    private ForestWorkBehaviour Rules
    {
        get
        {
            if (behaviour == null) behaviour = GetComponent<ForestWorkBehaviour>();
            return behaviour;
        }
    }

    public bool CanUseSelectedTool
    {
        get
        {
            if (game == null || (prerequisite != null && !prerequisite.Prepared)) return false;
            if (needsShovelPreparation && !Prepared) return game.HasTool(1) && game.SelectedSlot == 1;
            return Rules != null ? Rules.CanUseTool(game) : game.CanWork(kind);
        }
    }

    public string DisplayName
    {
        get
        {
            if (needsShovelPreparation && !Prepared) return preparationName;
            if (preparationOnly) return preparationName + " 완료";
            return Rules != null ? Rules.GetDisplayName(this) : ForestWorkBehaviour.LegacyDisplayName(kind, Completed);
        }
    }

    public string RequiredTool
    {
        get
        {
            if (prerequisite != null && !prerequisite.Prepared) return "2 곡괭이 · 먼저 " + prerequisite.preparationName;
            if (needsShovelPreparation && !Prepared) return "2 곡괭이 · 파내고 평탄화";
            return Rules != null ? Rules.ToolHint : ForestWorkBehaviour.LegacyToolHint(kind);
        }
    }

    private void Awake()
    {
        if (visual != null) baseScale = visual.transform.localScale;
    }

    private void Reset()
    {
        behaviour = GetComponent<ForestWorkBehaviour>();
        workCollider = GetComponent<Collider>();
    }

    private void Update()
    {
        if (game == null || !game.IsPlaying) return;
        if (Completed)
        {
            bool canRenew = Rules != null ? Rules.CanRenew(this) : !needsShovelPreparation && prerequisite == null;
            if (!canRenew) return;
            renewTimer -= Time.deltaTime;
            if (renewTimer <= 0f) ResetWork();
            return;
        }

        if (visual == null || flash <= 0f) return;
        flash = Mathf.Max(0f, flash - Time.deltaTime);
        if (Rules != null) Rules.UpdateHitVisual(this, baseScale, flash);
        else if (kind != WorkKind.Tree && !needsShovelPreparation)
            ForestWorkBehaviour.PulseVisual(visual.transform, baseScale, flash);
    }

    public bool TryHit(int stroke)
    {
        if (game == null || !game.IsPlaying || !CanUseSelectedTool || Completed || stroke == lastStroke) return false;
        lastStroke = stroke;
        Progress = Mathf.Min(Mathf.Max(1, requiredHits), Progress + game.Efficiency);
        flash = .2f;
        if (Progress < Mathf.Max(1, requiredHits))
        {
            game.Notify("유효 타격 · " + Progress + " / " + requiredHits);
            return true;
        }

        if (needsShovelPreparation && !Prepared)
        {
            CompletePreparation();
            return true;
        }

        return FinishWork(true);
    }

    public bool TryProductionHarvest()
    {
        if (Completed || game == null || !game.IsPlaying || !(Rules is ForestCropWork crop) ||
            crop.plant == null || !crop.plant.CanProductionHarvest(game)) return false;
        return FinishWork(false);
    }

    private bool FinishWork(bool dropToWorld)
    {
        Progress = Mathf.Max(1, requiredHits);
        Completed = true;
        renewTimer = renewDelay;
        SetActive(visual, false);
        SetActive(preparedVisual, false);
        SetActive(finishedVisual, true);
        if (workCollider != null) workCollider.enabled = false;
        game.CompleteJob(reward, DisplayName);
        var yield=GetComponent<ForestResourceYield>();
        if(dropToWorld && yield!=null)yield.Drop(game);
        if(GetComponent<ForestTreeWork>()!=null){GetComponent<ForestTreeWork>().MarkCut();game.quests?.Record("woodwork");ForestSounds.Play(ForestSoundId.TreeFall,transform.position);}
        var crop=GetComponent<ForestCropPlant>();
        if(crop==null){var cropWork=GetComponent<ForestCropWork>();if(cropWork!=null)crop=cropWork.plant;}
        if(crop!=null)crop.Harvested();
        return true;
    }

    private void CompletePreparation()
    {
        Prepared = true;
        Progress = 0;
        SetActive(visual, false);
        SetActive(preparedVisual, true);
        SetUnlockObjects(true);
        if (Rules != null) Rules.OnPrepared(this);
        else if (!preparationOnly) ForestFarmWork.ResizeSoilCollider(this, true);

        if (preparationOnly)
        {
            Completed = true;
            if (workCollider != null) workCollider.enabled = false;
        }

        string nextStep = Rules != null ? Rules.GetPreparationNextStep(this) :
            preparationOnly ? "다음 작업을 시작할 수 있습니다" : "이제 3번 괭이로 농경지를 만드세요";
        game.Notify(preparationName + " 완료 · " + nextStep);
    }

    public void ResetWork()
    {
        Progress = 0;
        Completed = false;
        Prepared = false;
        lastStroke = -1;
        flash = 0f;
        renewTimer = 0f;
        SetActive(preparedVisual, false);
        SetActive(finishedVisual, false);
        SetUnlockObjects(false);
        if (Rules != null) Rules.OnReset(this);
        else if (needsShovelPreparation && !preparationOnly) ForestFarmWork.ResizeSoilCollider(this, false);

        if (visual != null)
        {
            visual.SetActive(true);
            if (baseScale != Vector3.zero) visual.transform.localScale = baseScale;
        }
        if (workCollider != null) workCollider.enabled = true;
    }

    private void SetUnlockObjects(bool active)
    {
        if (unlockObjects == null) return;
        foreach (var item in unlockObjects) SetActive(item, active);
    }

    public ForestCheckpoint.WorkState CaptureState(string id) => new ForestCheckpoint.WorkState {
        id = id, progress = Progress, prepared = Prepared, completed = Completed, renewRemaining = renewTimer,regrowDay=GetComponent<ForestTreeWork>()!=null?GetComponent<ForestTreeWork>().RegrowOnDay:0
    };
    public void RestoreState(ForestCheckpoint.WorkState state)
    {
        ResetWork();
        if (state.prepared && needsShovelPreparation) CompletePreparation();
        Prepared = state.prepared; Completed = state.completed;
        Progress = Mathf.Clamp(state.progress, 0, Mathf.Max(1, requiredHits));
        renewTimer = Mathf.Max(0f, state.renewRemaining); lastStroke = -1; flash = 0f;
        SetActive(visual, !Completed && !(needsShovelPreparation && Prepared));
        SetActive(preparedVisual, Prepared && !Completed);
        SetActive(finishedVisual, Completed && !preparationOnly);
        SetUnlockObjects(Prepared);
        if (workCollider != null) workCollider.enabled = !Completed;
        GetComponent<ForestTreeWork>()?.RestoreRegrow(state.regrowDay,state.renewRemaining);
    }

    private static void SetActive(GameObject item, bool active)
    {
        if (item != null) item.SetActive(active);
    }
}
