using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestShopUI : MonoBehaviour
{
    public ForestGameUI ui;
    private bool selling;
    private void Reset() { ui = GetComponentInParent<ForestGameUI>(); }
    private void Update() { if (ui != null && ui.game != null && ui.game.State != ForestGameSession.ScreenState.Shop) selling = false; }

    public void Render()
    {
        if (ui == null || ui.game == null || ui.game.shop == null) return;
        var game = ui.game;
        ui.Card(new Rect(55, 24, 850, 418));
        ui.Text(80, 37, 500, 18, "ROBIN'S WORKSHOP  /  수확을 나누는 도구점", ui.Small);
        ui.Text(80, 60, 700, 36, game.ActiveMerchant != null ? game.ActiveMerchant.merchantName : "도구 상점", ui.Label(25, ui.White));
        ui.Text(80, 98, 700, 25, "보유 $" + game.Money.ToString("N0") + "     /     남은 빚 $" + game.Debt.ToString("N0"), ui.Body);
        if (ui.Button(80, 132, 140, 31, selling ? "도구 구매" : "도구 구매 · 선택")) selling = false;
        if (ui.Button(229, 132, 140, 31, selling ? "자원 판매 · 선택" : "자원 판매")) selling = true;
        ui.Text(386, 132, 470, 31, "매일 자정 시세 갱신 · 거래 중 시간 정지", ui.Label(12, ui.Gold));
        if (selling)
        {
            ui.Text(80, 172, 550, 22, "자원           개당 판매가 / 시세      변동        보유", ui.Small);
            for (int i = 0; i <= (int)ForestResource.Soil; i++)
            {
                var resource = (ForestResource)i;
                int count = game.resources != null ? game.resources.Count(resource) : 0;
                int price = game.shop.SalePrice(resource);
                float y = 200 + i * 25;
                ui.ResourceIcon(new Rect(82, y + 3, 20, 20), resource);
                ui.Text(110, y, 92, 24, ForestResourceInventory.Name(resource), ui.Label(14, ui.White));
                ui.Text(202, y, 100, 24, "$" + price + (game.market != null ? " (" + game.market.Percentage(resource) + "%)" : ""), ui.Label(12, ui.Gold));
                ui.Text(303, y, 76, 24, game.market != null ? game.market.Trend(resource) : "─", ui.Label(12, ui.Muted));
                ui.Text(381, y, 53, 24, count + "개", ui.Label(12, ui.White));
                bool canSell = count > 0 && price > 0;
                if (ui.Button(438, y, 85, 23, "1개 판매", canSell)) game.shop.Sell(resource, 1);
                if (ui.Button(532, y, 89, 23, "전부 판매", canSell)) game.shop.Sell(resource, int.MaxValue);
            }
        }
        else
        {
            for (int i = 1; i <= 5; i++)
            {
                float y = 184 + (i - 1) * 43;
                ui.Text(80, y, 117, 34, game.toolNames[i], ui.Body);
                string description = i == 5 ? "벌목용 개량 도끼" : i == 1 ? "광산에서 돌 채집" : i == 2 ? "밭 경작 · 작물 수확" : i == 3 ? "목공 작업 · 목재 획득" : "굴착장에서 흙 채집";
                ui.Text(204, y, 270, 34, description, ui.Small);
                bool owned = game.HasTool(i);
                if (ui.Button(486, y, 135, 33, owned ? "구매 완료" : "$" + game.prices[i], !owned && game.Money >= game.prices[i])) game.BuyTool(i);
            }
            ui.Text(80, 407, 540, 20, "작업 → 아이템 줍기 → 자원 판매 → 도구 구매", ui.Label(12, ui.Gold));
        }
        ui.Panel(new Rect(655, 175, 222, 236), new Color(.13f, .20f, .16f));
        ui.Text(671, 187, 190, 31, "나의 목표 · 빚 상환", ui.Label(19, ui.Gold));
        if (ui.Button(671, 233, 190, 42, "$1,000 상환", game.Money > 0)) game.Repay(1000);
        if (ui.Button(671, 287, 190, 42, "가능한 금액 전부 상환", game.Money > 0)) game.Repay(int.MaxValue);
        ui.Text(671, 345, 190, 52, "작업 자체는 돈을 주지 않습니다.\n모은 자원을 판매해 수익을 얻으세요.", ui.Small);
        if (ui.Button(340, 454, 280, 38, "작업으로 돌아가기 · Esc")) game.Resume();
    }
}
