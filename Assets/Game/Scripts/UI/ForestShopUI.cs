using UnityEngine;
using Product = ForestProductionCatalog.Product;

[DisallowMultipleComponent]
public sealed class ForestShopUI : MonoBehaviour
{
    private enum Tab { Trade, Vehicles, Timber, Farm, Mine }
    // Reading order in the transparent 4 × 4 shop atlas.
    private enum Art
    {
        Bicycle, Excavator, Saw, Collector, Cart, Store, Mill, TimberSale,
        Water, Hoe, Drone, Fleet, FarmSale, Trade, Axe, Drill
    }

    private static readonly (Tab Id, string Label, Art Icon)[] Tabs =
    {
        (Tab.Trade, "물품 판매", Art.Trade), (Tab.Vehicles, "탈것 구매", Art.Bicycle),
        (Tab.Timber, "벌목", Art.Axe), (Tab.Farm, "농장", Art.Water), (Tab.Mine, "광산", Art.Drill)
    };

    private static readonly int[] TimberTools = { 5 };
    private static readonly int[] FarmTools = { 2, ForestPlayerInventory.WateringCan };
    private static readonly int[] MineTools = { 1, 6, 7 };
    private static readonly (Product Id, Art Icon)[] TimberProducts =
    {
        (Product.Saw, Art.Saw), (Product.Collector, Art.Collector), (Product.TimberSale, Art.TimberSale),
        (Product.Store, Art.Store), (Product.Cart, Art.Cart), (Product.Mill, Art.Mill)
    };
    private static readonly (Product Id, Art Icon)[] FarmProducts =
    {
        (Product.Water, Art.Water), (Product.Harvest, Art.Hoe), (Product.FarmSale, Art.FarmSale),
        (Product.Drone, Art.Drone), (Product.Fleet, Art.Fleet)
    };

    private static readonly Rect Viewport = new Rect(98, 210, 764, 250);
    private const float RowHeight = 63;
    public ForestGameUI ui;
    private Tab tab;
    private Vector2 scroll;
    private Texture2D atlas;

    private void Reset() { ui = GetComponentInParent<ForestGameUI>(); }
    private void Awake() { atlas = Resources.Load<Texture2D>("UI/FieldJournal/ShopEquipment"); }
    private void Update()
    {
        if (ui != null && ui.game != null && ui.game.State != ForestGameSession.ScreenState.Shop)
        {
            tab = Tab.Trade;
            scroll = Vector2.zero;
        }
    }

    public void Render()
    {
        if (ui == null || ui.game == null || ui.game.shop == null) return;
        var game = ui.game;
        ui.Card(new Rect(65, 30, 830, 480));
        ui.Text(98, 50, 620, 40, "상점", ui.Heading(28, ui.White));
        if (ui.Button(790, 54, 72, 33, "닫기"))
        {
            game.Resume();
            return;
        }

        ui.Text(99, 104, 260, 30, "보유 $" + game.Money.ToString("N0"), ui.Label(16, ui.Gold));
        ui.Text(378, 104, 460, 30, "물품 판매 · 장비 및 시설 구매", ui.Label(16, ui.White));

        for (int i = 0; i < Tabs.Length; i++)
        {
            var entry = Tabs[i];
            float x = 98 + i * 154;
            if (ui.Button(x, 149, 148, 45, entry.Label, primary: tab == entry.Id, leadingInset: 42f) && tab != entry.Id)
            {
                tab = entry.Id;
                scroll = Vector2.zero;
            }
            Picture(new Rect(x + 8, 152, 40, 39), entry.Icon);
        }

        ui.Card(new Rect(88, 199, 784, 272), ui.Ink, false);
        switch (tab)
        {
            case Tab.Trade: DrawTrade(); break;
            case Tab.Vehicles: DrawVehicles(); break;
            case Tab.Timber: DrawEquipment(TimberTools, TimberProducts); break;
            case Tab.Farm: DrawEquipment(FarmTools, FarmProducts); break;
            case Tab.Mine: DrawEquipment(MineTools, null); break;
        }
        if (tab == Tab.Trade)
            ui.Text(98, 474, 764, 22, "작물 시세는 매일 변동 · 거래 중에는 시간이 멈춥니다", ui.Label(12, ui.Muted));
    }

    private void BeginRows(int count)
    {
        scroll = GUI.BeginScrollView(Viewport, scroll, new Rect(0, 0, 744, Mathf.Max(Viewport.height, count * RowHeight)));
    }

    private Rect IconClip => new Rect(scroll.x, scroll.y, Viewport.width - 18, Viewport.height);

    private Rect ItemWell(float y)
    {
        var well = new Rect(7, y + 5, 52, 52);
        ui.Slot(well, false);
        return new Rect(well.x + 3, well.y + 3, well.width - 6, well.height - 6);
    }

    private void Picture(Rect rect, Art art, Rect? clip = null)
    {
        int tile = (int)art;
        const float inset = .002f;
        var uv = new Rect((tile % 4) * .25f + inset, (3 - tile / 4) * .25f + inset, .25f - inset * 2, .25f - inset * 2);
        ui.ItemPicture(rect, atlas, uv, clip);
    }

    private void DrawTrade()
    {
        var game = ui.game;
        BeginRows(ForestMarket.ItemCount - 1);
        int row = 0;
        for (int i = 0; i < ForestMarket.ItemCount; i++)
        {
            var item = (ForestResource)i;
            if (item == ForestResource.Soil) continue;
            float y = row++ * RowHeight;
            int count = game.resources != null ? game.resources.Count(item) : 0;
            int price = game.shop.SalePrice(item);
            ui.ResourceIcon(ItemWell(y), item, IconClip);
            ui.Text(71, y + 4, 187, 30, ForestResourceInventory.Name(item), ui.Label(19, ui.White, TextAnchor.MiddleLeft, false));
            ui.Text(71, y + 32, 240, 20, game.market != null ? game.market.Trend(item) : "", ui.Label(11, ui.Muted));
            ui.Text(303, y + 6, 122, 48, "$" + price.ToString("N0"), ui.Label(15, ui.Gold, TextAnchor.MiddleRight, false));
            ui.Text(433, y + 6, 53, 48, count + "개", ui.Label(13, ui.White, TextAnchor.MiddleCenter, false));
            bool canSell = count > 0 && price > 0;
            if (ui.Button(491, y + 13, 110, 36, "1개 판매", canSell)) game.shop.Sell(item, 1);
            if (ui.Button(610, y + 13, 123, 36, "모두 판매", canSell)) game.shop.Sell(item, int.MaxValue);
            ui.Panel(new Rect(7, y + RowHeight - 1, 726, 1), ui.Edge);
        }
        GUI.EndScrollView();
    }

    private void DrawVehicles()
    {
        var game = ui.game;
        var vehicles = game.expedition?.vehicles;
        if (vehicles == null || vehicles.Length == 0)
        {
            ui.Text(112, 220, 736, 34, "구매할 수 있는 탈것이 없습니다", ui.Body);
            return;
        }
        BeginRows(vehicles.Length);
        int row = 0;
        foreach (var vehicle in vehicles)
        {
            if (vehicle == null) continue;
            float y = row++ * RowHeight;
            bool excavator = vehicle.kind == ForestVehicle.VehicleKind.Excavator;
            Picture(ItemWell(y), excavator ? Art.Excavator : Art.Bicycle, IconClip);
            string description = excavator ? "X 탑승 · 반경 4m · 방 발견 시 붕괴" : "X 호출·탑승 · 달리기 ×1.7";
            bool affordable = game.Money >= vehicle.price;
            string action = vehicle.Owned ? "보유 중" : PriceLabel(vehicle.price, affordable);
            if (Offer(y, vehicle.DisplayName, description, action, !vehicle.Owned && affordable)) vehicle.Buy();
        }
        GUI.EndScrollView();
    }

    private void DrawEquipment(int[] tools, (Product Id, Art Icon)[] products)
    {
        var game = ui.game;
        var production = game.production;
        int count = production != null && production.Ready && products != null ? products.Length : 0;
        BeginRows(tools.Length + count);
        int row = 0;
        foreach (int tool in tools)
        {
            float y = row++ * RowHeight;
            ui.hotbar?.ToolIcon(ItemWell(y), tool, ui.Gold, IconClip);
            bool owned = game.HasTool(tool);
            bool available = game.inventory.HasModel(tool);
            bool affordable = game.Money >= game.prices[tool];
            string action = owned ? (game.SelectedSlot == tool ? "장착 중" : "보유 중") :
                available ? PriceLabel(game.prices[tool], affordable) : "구매 불가";
            if (Offer(y, game.toolNames[tool], game.inventory.UpgradeSummary(tool), action, !owned && available && affordable))
                game.BuyTool(tool);
        }

        for (int i = 0; i < count; i++)
        {
            var entry = products[i];
            var next = production.Next(entry.Id);
            var current = production.Value(entry.Id);
            string requirement = production.Requirement(entry.Id);
            float y = row++ * RowHeight;
            Picture(ItemWell(y), entry.Icon, IconClip);
            bool affordable = next != null && game.Money >= next.price;
            string action = next == null ? "최고 단계" : requirement.Length > 0 ? requirement : PriceLabel(next.price, affordable);
            string name = next?.name ?? current?.name ?? production.Catalog.products[(int)entry.Id].name;
            string description = next?.effect ?? current?.effect ?? "";
            string ownership = current == null ? "" : "보유 · " + current.name;
            if (Offer(y, name, description, action, affordable && requirement.Length == 0, ownership))
                production.Buy(entry.Id);
        }
        GUI.EndScrollView();
    }

    private bool Offer(float y, string name, string description, string action, bool enabled, string ownership = "")
    {
        bool hasOwnership = ownership.Length > 0;
        ui.Text(71, y + (hasOwnership ? 3 : 8), 215, hasOwnership ? 29 : 47, name,
            ui.Label(19, ui.White, TextAnchor.MiddleLeft, false));
        if (hasOwnership)
            ui.Text(71, y + 32, 215, 23, ownership, ui.Label(11, ui.Muted, TextAnchor.MiddleLeft, false));
        ui.Text(292, y + 5, 258, 53, description, ui.Label(13, ui.Muted));
        ui.Panel(new Rect(7, y + RowHeight - 1, 726, 1), ui.Edge);
        return ui.Button(568, y + 12, 165, 39, action, enabled, true);
    }

    private static string PriceLabel(int price, bool affordable) => "$" + price.ToString("N0") + (affordable ? "" : " · 부족");
}
