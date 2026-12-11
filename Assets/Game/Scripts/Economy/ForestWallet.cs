using UnityEngine;

/// <summary>보유 금액, 빚, 완료한 작업 수만 관리합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestWallet : MonoBehaviour
{
    [Header("시작 금액 — 숫자 입력")]
    [Min(0)] public int initialMoney;
    [Min(0)] public int initialDebt = 1000000;
    public int Money { get; private set; }
    public int Debt { get; private set; }
    public int CompletedJobs { get; private set; }

    [System.Serializable] public sealed class History
    { public int baseline,repaid;public bool known;public int[] income=new int[3]; }
    public int LedgerBaseline { get; private set; }
    public int TotalRepaid { get; private set; }
    public bool BaselineKnown { get; private set; }
    private int[] income=new int[3];
    public long IncomeTotal => (long)income[0]+income[1]+income[2];
    public int IncomeKinds => (income[0]>0?1:0)+(income[1]>0?1:0)+(income[2]>0?1:0);
    public History CaptureHistory()=>new History{baseline=LedgerBaseline,repaid=TotalRepaid,known=BaselineKnown,income=(int[])income.Clone()};
    public static bool ValidHistory(History h)=>h==null||(h.baseline>=0&&h.repaid>=0&&h.income!=null&&h.income.Length==3&&System.Array.TrueForAll(h.income,n=>n>=0));
    public void RestoreHistory(History h)
    {if(!ValidHistory(h))throw new System.ArgumentException("Invalid debt history");LedgerBaseline=h==null?Debt:h.baseline;TotalRepaid=h==null?0:h.repaid;BaselineKnown=h!=null&&h.known;income=h==null?new int[3]:(int[])h.income.Clone();}
    public void RecordSale(ForestResource item,int amount)
    {if(amount<=0)return;int i=item==ForestResource.Wood?0:ForestFarmProgress.IsCrop(item)?1:2;income[i]=(int)System.Math.Min(int.MaxValue,(long)income[i]+amount);}

    public void ResetBalance()
    {
        Money = Mathf.Max(0, initialMoney);
        Debt = Mathf.Max(0, initialDebt);
        CompletedJobs = 0;LedgerBaseline=Debt;TotalRepaid=0;BaselineKnown=true;income=new int[3];
    }

    public bool TrySpend(int price)
    {
        price = Mathf.Max(0, price);
        if (Money < price) return false;
        Money -= price;
        return true;
    }

    public void RecordCompletedJob() { if (CompletedJobs < int.MaxValue) CompletedJobs++; }
    public void Restore(int money, int debt, int jobs)
    {
        Money = Mathf.Max(0, money); Debt = Mathf.Max(0, debt); CompletedJobs = Mathf.Max(0, jobs);
    }

    public bool CreditSale(int amount)
    {
        if (amount <= 0 || amount > int.MaxValue - Money) return false;
        Money += amount;
        return true;
    }

    public int Repay(int requested)
    {
        int amount = Mathf.Min(Mathf.Max(0, requested), Mathf.Min(Money, Debt));
        Money -= amount;
        Debt -= amount;
        TotalRepaid=(int)System.Math.Min(int.MaxValue,(long)TotalRepaid+amount);
        return amount;
    }
}
