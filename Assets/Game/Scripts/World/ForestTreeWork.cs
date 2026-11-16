using UnityEngine;

/// <summary>벌목할 나무에 붙입니다. 껍질 충돌 범위를 넘는 타격 확대 효과를 사용하지 않습니다.</summary>
public sealed class ForestTreeWork : ForestWorkBehaviour
{
    [Header("나무 · 벌목 규칙")]
    public string workName = "나무 작업";
    [Tooltip("완료한 나무가 지정한 게임 날짜 뒤 다시 자랍니다. 플레이어 근처에서는 재생을 기다립니다.")]
    public bool regrow = true;
    [Range(1,30)] public int regrowDays=3;
    public int RegrowOnDay { get; private set; }
    public void MarkCut()
    {var work=GetComponent<ForestWorkTree>();if(work.game!=null&&work.game.clock!=null)RegrowOnDay=(int)System.Math.Min(int.MaxValue,(long)work.game.clock.Day+regrowDays);}
    public void RestoreRegrow(int day,float oldSeconds)
    {
        var work=GetComponent<ForestWorkTree>();
        RegrowOnDay=day;
        if(day==0&&work.Completed&&work.game!=null&&work.game.clock!=null)
            RegrowOnDay=(int)System.Math.Min(int.MaxValue,(long)work.game.clock.Day+Mathf.Max(1,Mathf.CeilToInt(oldSeconds/Mathf.Max(30,work.game.clock.secondsPerDay))));
    }
    public override void OnReset(ForestWorkTree work){RegrowOnDay=0;}
    private void Update()
    {
        var work=GetComponent<ForestWorkTree>();
        if(!regrow||!work.Completed||work.game==null||!work.game.IsPlaying||work.game.clock==null||RegrowOnDay<=0||work.game.clock.Day<RegrowOnDay||!base.CanRenew(work))return;
        if(work.game.player!=null&&Vector3.Distance(work.game.player.transform.position,transform.position)<3)return;
        work.ResetWork();
    }

    public override ForestWorkTree.WorkKind Kind => ForestWorkTree.WorkKind.Tree;
    public override string ToolHint => "1 도끼 / 개량 도끼";
    public override string GetDisplayName(ForestWorkTree target) => workName;

    public override bool CanUseTool(ForestGameSession game)
    {
        return HasSelectedTool(game, 0) || HasSelectedTool(game, 5);
    }

    public override bool CanRenew(ForestWorkTree target) => regrow && (target.game==null||target.game.clock==null) && base.CanRenew(target);

    public override void UpdateHitVisual(ForestWorkTree target, Vector3 originalScale, float remainingFlash)
    {
        // 크기 효과는 보이는 껍질과 고정 Collider의 표면을 다르게 만들므로 사용하지 않습니다.
    }
}
