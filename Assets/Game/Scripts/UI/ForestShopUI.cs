using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestShopUI : MonoBehaviour
{
    public ForestGameUI ui;
    private Vector2 resourceScroll;
    private bool buying,seedsTab;
    private void Reset() { ui = GetComponentInParent<ForestGameUI>(); }
    private void Update() { if (ui != null && ui.game != null && ui.game.State != ForestGameSession.ScreenState.Shop) buying = false; }
    public void Render()
    {
        if (ui == null || ui.game == null || ui.game.shop == null) return;
        var game = ui.game;
        ui.Card(new Rect(65, 30, 830, 480));
        ui.Text(93, 52, 560, 40, buying ? "도구 상점" : "마을 거래소", ui.Label(24, ui.White));
        if (ui.Button(606,55,90,30,"씨앗")){seedsTab=!seedsTab;buying=false;}
        if (ui.Button(708, 55, 100, 30, buying ? "판매·상환" : "도구 구매")){buying = !buying;seedsTab=false;}
        if (ui.Button(820, 55, 47, 30, "닫기")) game.Resume();
        ui.Text(93, 104, 245, 30, "보유 $" + game.Money.ToString("N0"), ui.Label(15, ui.Gold));
        ui.Text(350, 104, 280, 30, "남은 대출 $" + game.Debt.ToString("N0"), ui.Label(15, ui.Gold));
        if (ui.Button(699, 104, 168, 30, "보유금으로 상환", game.Money > 0 && game.Debt > 0, true)) game.Repay(int.MaxValue);
        ui.Text(93, 144, 774, 24, "작물 시세는 매일 변동 · 거래 중 시간 정지", ui.Label(12, ui.Muted));
        if(seedsTab)DrawSeeds();
        else if (buying) DrawTools();
        else
        {
            resourceScroll = GUI.BeginScrollView(new Rect(93, 178, 774, 260), resourceScroll, new Rect(0, 0, 752, (ForestMarket.ItemCount - 1) * 56));
            int row = 0;
            for (int i = 0; i < ForestMarket.ItemCount; i++)
            {
                if ((ForestResource)i == ForestResource.Soil) continue;
                var item = (ForestResource)i;
                int count = game.resources != null ? game.resources.Count(item) : 0;
                int price = game.shop.SalePrice(item);
                float y = row++ * 56;
                ui.ResourceIcon(new Rect(0, y + 14, 24, 24), item);
                ui.Text(40, y + 3, 240, 28, ForestResourceInventory.Name(item), ui.Label(13, ui.White));
                ui.Text(40, y + 30, 240, 18, game.market != null ? game.market.Trend(item) : "", ui.Label(10, ui.Muted));
                ui.Text(319, y + 4, 100, 46, "$" + price.ToString("N0"), ui.Label(13, ui.Gold));
                ui.Text(429, y + 4, 45, 46, count + "개", ui.Label(13, ui.White));
                if (ui.Button(484, y + 12, 112, 30, "1개 판매", count > 0 && price > 0)) game.shop.Sell(item, 1);
                if (ui.Button(606, y + 12, 122, 30, "모두 판매", count > 0 && price > 0)) game.shop.Sell(item, int.MaxValue);
                ui.Panel(new Rect(0, y + 55, 746, 1), ui.Edge);
            }
            GUI.EndScrollView();
        }
        ui.Text(93, 454, 774, 24, "모은 자원을 판매하고 대출을 상환하세요.", ui.Label(11, ui.Muted));
    }
    private void DrawSeeds()
    {
        var game=ui.game;if(game.farm==null)return;
        resourceScroll=GUI.BeginScrollView(new Rect(93,178,774,260),resourceScroll,new Rect(0,0,752,10*49));int row=0;
        for(int i=0;i<ForestMarket.ItemCount;i++)if(ForestFarmProgress.IsCrop((ForestResource)i))
        {
            var item=(ForestResource)i;float y=row++*49;
            ui.Text(10,y,430,40,ForestResourceInventory.Name(item)+" 씨앗 · 보유 "+game.farm.SeedCount(item),ui.Body);
            if(ui.Button(580,y+3,150,33,"$10 · 1개 구매",game.Money>=10&&game.farm.SeedCount(item)<999,true))game.farm.BuySeed(item);
        }
        GUI.EndScrollView();
    }
    private void DrawTools()
    {
        var game = ui.game;
        int count = ForestPlayerInventory.SlotCount - 2;
        int vehicles = game.expedition != null ? game.expedition.vehicles.Length : 0;
        resourceScroll = GUI.BeginScrollView(new Rect(93, 178, 774, 260), resourceScroll, new Rect(0, 0, 752, (count + vehicles) * 49));
        for (int i = 1; i < ForestPlayerInventory.SlotCount; i++)
        {
            if(i==4)continue;
            float y = (i - 1 - (i>4?1:0)) * 49;
            if (ui.hotbar != null) ui.hotbar.ToolIcon(new Rect(3, y + 6, 28, 28), i, ui.Gold);
            ui.Text(50, y, 190, 40, game.toolNames[i], ui.Body);
            string description = game.inventory.UpgradeSummary(i);
            ui.Text(246, y, 350, 40, description, ui.Label(11,ui.Muted));
            bool owned = game.HasTool(i);
            if (ui.Button(606, y + 3, 128, 33, owned ? (game.SelectedSlot==i?"장착 중":"보유 중") : game.Money < game.prices[i] ? "$"+game.prices[i].ToString("N0")+" · 부족" : "$" + game.prices[i].ToString("N0"), !owned && game.inventory.HasModel(i) && game.Money >= game.prices[i], true)) game.BuyTool(i);
        }
        if (game.expedition != null) for (int i = 0; i < vehicles; i++)
        {
            var vehicle = game.expedition.vehicles[i]; float y = (count + i) * 49;
            ui.Text(50, y, 190, 40, vehicle.DisplayName, ui.Body);
            ui.Text(266, y, 270, 40, vehicle.kind == ForestVehicle.VehicleKind.Excavator ? "X 탑승 · 광산 좌클릭 자동 굴착" : "X 호출·탑승 · 달리기 ×1.7", ui.Small);
            if (ui.Button(606, y + 3, 128, 33, vehicle.Owned ? "보유 중" : "$" + vehicle.price.ToString("N0"), !vehicle.Owned && game.Money >= vehicle.price, true)) vehicle.Buy();
        }
        GUI.EndScrollView();
    }
}
