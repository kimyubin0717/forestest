using UnityEngine;

/// <summary>보유 금액, 빚, 완료한 작업 수만 관리합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestWallet : MonoBehaviour
{
    [Header("시작 금액 — 숫자 입력")]
    [Min(0)] public int initialMoney;
    [Min(0)] public int initialDebt = 10000;
    public int Money { get; private set; }
    public int Debt { get; private set; }
    public int CompletedJobs { get; private set; }

    public void ResetBalance()
    {
        Money = Mathf.Max(0, initialMoney);
        Debt = Mathf.Max(0, initialDebt);
        CompletedJobs = 0;
    }

    public bool TrySpend(int price)
    {
        price = Mathf.Max(0, price);
        if (Money < price) return false;
        Money -= price;
        return true;
    }

    public void RecordCompletedJob() { CompletedJobs++; }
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
        return amount;
    }
}
