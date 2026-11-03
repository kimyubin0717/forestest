using UnityEngine;

/// <summary>도구 구매, 자원 판매와 빚 상환 거래를 담당합니다.</summary>
[DisallowMultipleComponent]
public sealed class ForestShop : MonoBehaviour
{
    [Header("드래그 연결 — 게임 진행, 플레이어 가방, 지갑")]
    [Tooltip("Game Systems의 ForestGameSession")]
    public ForestGameSession game;
    [Tooltip("ForestPlayer의 ForestPlayerInventory")]
    public ForestPlayerInventory inventory;
    [Tooltip("Game Systems의 ForestWallet")]
    public ForestWallet wallet;

    [Header("자원 판매가 · 목재, 돌, 당근, 옥수수, 호박, 토마토, 순무, 가지, 흙")]
    public int[] sellPrices = { 35, 25, 20, 25, 30, 20, 20, 25, 5 };

    public int SalePrice(ForestResource item)
    {
        int index = (int)item;
        if (sellPrices == null || index < 0 || index >= sellPrices.Length || index > (int)ForestResource.Soil) return 0;
        int basePrice = Mathf.Max(0, sellPrices[index]);
        return game != null && game.market != null ? game.market.Price(item, basePrice) : basePrice;
    }

    public int Sell(ForestResource item, int requested)
    {
        if (game == null || wallet == null || game.resources == null || requested <= 0 ||
            game.State != ForestGameSession.ScreenState.Shop || game.ActiveMerchant == null || !game.ActiveMerchant.CanTrade(game)) return 0;
        int price = SalePrice(item);
        int count = Mathf.Min(requested, game.resources.Count(item));
        if (price <= 0 || count <= 0) return 0;
        long proceeds = (long)price * count;
        if (proceeds > int.MaxValue - wallet.Money) { game.Notify("보유 금액 한도를 초과해 판매할 수 없습니다"); return 0; }
        // Check the full transaction before removing any inventory; Unity runs this synchronously.
        if (!game.resources.Remove(item, count)) return 0;
        wallet.CreditSale((int)proceeds);
        game.Notify(ForestResourceInventory.Name(item) + " " + count + "개 판매 · +$" + proceeds.ToString("N0"));
        return (int)proceeds;
    }

    public bool BuyTool(int slot)
    {
        if (game == null || inventory == null || wallet == null ||
            game.State != ForestGameSession.ScreenState.Shop || game.ActiveMerchant==null || !game.ActiveMerchant.CanTrade(game) || slot <= 0 ||
            !inventory.HasModel(slot) || inventory.HasTool(slot)) return false;
        if (!wallet.TrySpend(inventory.prices[slot]))
        {
            game.Notify("돈이 부족합니다");
            return false;
        }
        inventory.GrantTool(slot);
        game.Notify(inventory.toolNames[slot] + " 구매 완료");
        return true;
    }

    public int Repay(int requested)
    {
        if (game == null || wallet == null || game.State != ForestGameSession.ScreenState.Shop || game.ActiveMerchant==null || !game.ActiveMerchant.CanTrade(game) || requested <= 0)
            return 0;
        int amount = wallet.Repay(requested);
        if (amount == 0) game.Notify("상환할 돈이 없습니다");
        else
        {
            game.Notify("$" + amount.ToString("N0") + " 상환했습니다");
            if (wallet.Debt == 0) game.ShowSuccess();
        }
        return amount;
    }
    private void Update()
    {
        if(game!=null&&game.State==ForestGameSession.ScreenState.Shop&&(game.ActiveMerchant==null||!game.ActiveMerchant.CanTrade(game)))game.Resume();
    }
}
