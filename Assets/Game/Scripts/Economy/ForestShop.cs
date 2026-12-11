using UnityEngine;

/// <summary>도구 구매와 자원 판매 거래를 담당합니다.</summary>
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

    [Header("자원 판매가 · 기존 9종 다음 밀, 감자, 양배추, 딸기")]
    public int[] sellPrices = { 35, 25, 20, 25, 30, 20, 20, 25, 5, 20, 20, 25, 30 };

    [Min(0)] public float woodPriceMultiplier = 10f, cropPriceMultiplier = 10f, mineralPriceMultiplier = 1.5f;
    public int SalePrice(ForestResource item)
    {
        int index = (int)item;
        if (index < 0 || index >= ForestMarket.ItemCount) return 0;
        int basePrice = sellPrices != null && index < sellPrices.Length ? Mathf.Max(0, sellPrices[index]) : 0;
        foreach (var world in ForestVoxelWorld.For(game)) { int price = world.SalePrice(item); if (price >= 0) { basePrice = price; break; } }
        float multiplier = item == ForestResource.Wood ? woodPriceMultiplier : ForestFarmProgress.IsCrop(item) ? cropPriceMultiplier : index >= (int)ForestResource.Coal ? mineralPriceMultiplier : 1f;
        var production = game != null ? game.production : null;
        if (item == ForestResource.Wood && production != null && production.Ready)
            multiplier = production.Catalog.woodPriceMultiplier;
        if (production != null && production.Ready && index >= (int)ForestResource.Coal)
        {
            var scales = production.Catalog.oreSaleMultipliers;
            int ore = index - (int)ForestResource.Coal;
            if (scales != null && ore < scales.Length) multiplier *= Mathf.Max(0, scales[ore]);
        }
        basePrice = Mathf.RoundToInt(basePrice * multiplier);
        return index >= 13 ? basePrice : game != null && game.market != null ? game.market.Price(item, basePrice) : basePrice;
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
        wallet.RecordSale(item,(int)proceeds);if(item==ForestResource.Wood)game.quests?.Record("woodsale");
        game.Notify(ForestResourceInventory.Name(item) + " " + count + "개 판매 · +$" + proceeds.ToString("N0"));
        ForestSounds.Play(ForestSoundId.TradeComplete);
        return (int)proceeds;
    }

    public int SellProduction(ForestResource item, int amount)
    {
        if (game == null || wallet == null || !game.IsPlaying || amount <= 0 ||
            item != ForestResource.Wood && !ForestFarmProgress.IsCrop(item)) return 0;
        int price = SalePrice(item);
        if (price <= 0) return 0;
        int count = Mathf.Min(amount, (int.MaxValue-wallet.Money)/price);
        if (count <= 0 || !wallet.CreditSale(count*price)) return 0;
        wallet.RecordSale(item,count*price);
        if (item == ForestResource.Wood) game.quests?.Record("woodsale");
        return count;
    }

    public bool BuyTool(int slot)
    {
        if (game == null || inventory == null || wallet == null ||
            game.State != ForestGameSession.ScreenState.Shop || game.ActiveMerchant==null || !game.ActiveMerchant.CanTrade(game) || slot <= 0 ||
            slot == ForestPlayerInventory.Chainsaw || !inventory.HasModel(slot) || inventory.HasTool(slot)) return false;
        if (!wallet.TrySpend(inventory.prices[slot]))
        {
            game.Notify("돈이 부족합니다");
            return false;
        }
        inventory.GrantTool(slot);
        game.Notify(inventory.toolNames[slot] + " 장착 · " + inventory.UpgradeSummary(slot)); ForestSounds.Play(ForestSoundId.TradeComplete);
        return true;
    }

    public int Repay(int requested) => game != null ? game.Repay(requested) : 0;

    private void Update()
    {
        if(game!=null&&game.State==ForestGameSession.ScreenState.Shop&&(game.ActiveMerchant==null||!game.ActiveMerchant.CanTrade(game)))game.Resume();
    }
}
