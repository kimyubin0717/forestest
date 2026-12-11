using UnityEngine;
using Product = ForestProductionCatalog.Product;

public sealed partial class ForestProduction
{
    public void DrawManagement(ForestGameUI ui)
    {
        ui.Card(new Rect(65,30,830,480));
        ui.Text(93,54,640,38,FarmPanel ? "농장 일지" : "숲 작업 일지",ui.Label(24,ui.White));
        if (ui.Button(800,55,65,30,"닫기")) game.Resume();
        if (FarmPanel) DrawFarm(ui);
        else DrawTimber(ui);
    }

    private void DrawTimber(ForestGameUI ui)
    {
        int price = game.shop.SalePrice(ForestResource.Wood);
        ui.Text(94,108,760,34,"통나무 " + WoodStock + "개 · 최근 1분 " + WoodPerMinute +
            "개 · 시세 기준 $" + ((long)WoodPerMinute * price).ToString("N0"),ui.Body);
        ui.Text(94,143,760,34,"바닥 " + state.groundWood + "/" + Catalog.groundCapacity +
            " · 수집통 " + state.binWood + "/" + (Value(Product.Collector)?.capacity ?? 0) +
            " · 저장고 " + state.storedWood + "/" + StorageSpace,ui.Small);
        ui.Text(94,183,760,34,"장비 · " + (Value(Product.Saw)?.name ?? "도끼") +
            "  /  상점에서 시설 구매 및 장비 강화",ui.Body);
        if (ui.Button(94,234,200,38,"가방에 담기",WoodStock > state.groundWood))
        {
            int n = game.resources.Add(ForestResource.Wood,state.storedWood+state.binWood);
            int storage = Mathf.Min(n,state.storedWood);
            state.storedWood -= storage;
            state.binWood -= n-storage;
            game.Notify(n > 0 ? "통나무 +" + n : "가방이 가득 찼습니다");
        }
        if (ui.Button(310,234,245,38,state.millEnabled ? "자동 벌목 · 켜짐" : "자동 벌목 · 꺼짐",Level(Product.Mill)>0))
            state.millEnabled = !state.millEnabled;
        if (ui.Button(570,234,250,38,state.timberSale ? "자동 판매 · 켜짐" : "자동 판매 · 꺼짐",Level(Product.TimberSale)>0))
        {
            state.timberSale = !state.timberSale;
            timberReadyAt = -1;
        }
        ui.Text(94,286,760,30,"수집기 " + (Level(Product.Collector)>0 ? "작동" : "미설치") + " · 운반 수레 " +
            (Level(Product.Cart)>0 ? "작동" : "미설치") + " · 자동 벌목 " +
            (Level(Product.Mill)==0 ? "미설치" : !state.millEnabled ? "꺼짐" : state.storedWood>=StorageSpace ? "저장 공간 대기" : "작동"),ui.Small);
        ui.Text(94,324,760,30,Level(Product.TimberSale)>0 ? "벌목 → 떨어진 통나무 → 수집기 → 바구니 → 판매" : "수집기를 갖추면 목재 출하 바구니를 살 수 있어요.",ui.Small);
        if (timberLastSale > 0)
            ui.Text(94,361,760,28,"최근 출하 수입  +$" + timberLastSale.ToString("N0"),ui.Label(16,ui.Gold));
    }

    private void DrawFarm(ForestGameUI ui)
    {
        long proceeds = 0;
        for (int i = 0; i < state.cropStore.Length; i++)
            if (state.cropStore[i] > 0) proceeds += (long)game.shop.SalePrice((ForestResource)i)*state.cropStore[i];
        ui.Text(94,103,744,32,"수확물 " + FarmStock + "/" + Catalog.farmCapacity + "개 · 최근 1분 " + FarmPerMinute +
            "개 · 저장 작물 $" + proceeds.ToString("N0"),ui.Body);
        ui.Text(94,140,744,32,"물뿌리개 · " + (Value(Product.Water)?.name ?? "기본 1×1") + "  /  드론 · " +
            (Value(Product.Drone)?.name ?? "미보유") + " " + FleetCount + "대",ui.Small);
        if (ui.Button(94,181,180,34,state.dronesEnabled ? "드론 · 작동" : "드론 · 정지",FleetCount>0))
        {
            state.dronesEnabled = !state.dronesEnabled;
            if (!state.dronesEnabled) CancelFleet(false);
        }
        if (ui.Button(282,181,180,34,state.zone == 0 ? "구역 · 전체" : "구역 · " + state.zone,FleetCount>0))
        {
            state.zone=(state.zone+1)%9;
            CancelFleet(false);
        }
        if (ui.Button(470,181,180,34,"작물 가방에 담기",FarmStock>0))
            for (int i=0;i<state.cropStore.Length;i++)
                state.cropStore[i]-=game.resources.Add((ForestResource)i,state.cropStore[i]);
        if (ui.Button(658,181,180,34,"가방 → 출하 바구니",CanLoadFarmBasket()))
            LoadFarmBasket();
        ModeButton(ui,94,1,"물주기",1);
        ModeButton(ui,282,2,"수확",2);
        if (ui.Button(658,226,180,34,state.farmSale ? "자동 판매 · 켜짐" : "자동 판매 · 꺼짐",Level(Product.FarmSale)>0))
        {
            state.farmSale = !state.farmSale;
            farmReadyAt = -1;
        }
        for (int i=0;i<FleetCount;i++)
        {
            var drone=fleet[i];
            string action=drone==null ? "대기" : drone.task switch
            {
                Task.Water => "물주기",
                Task.Harvest => "수확",
                Task.Return => "복귀",
                Task.Charge => drone.cargo > 0 ? "저장 공간 대기" : "보급",
                _ => "대기"
            };
            ui.Text(94,279+i*26,744,26,"드론 "+(i+1)+" · "+action+" · 물 "+(drone?.water ?? 0)+
                " · 배터리 "+Mathf.RoundToInt(100*(drone?.charge ?? 0)/Catalog.droneBattery)+"%",ui.Small);
        }
        FarmUpgrade(ui,94,Product.Drone,"드론 강화");
        FarmUpgrade(ui,342,Product.Fleet,"드론 추가");
        FarmUpgrade(ui,590,Product.FarmSale,"출하 시설");
        ui.Text(94,447,755,30,Level(Product.FarmSale)>0
            ? "수확 → 바구니 → 즉시 판매" + (farmLastSale > 0 ? " · 최근 수입 +$" + farmLastSale.ToString("N0") : "")
            : "빈 밭에 물주기 · 30초 후 성장 · 괭이로 수확",ui.Small);
    }

    private void FarmUpgrade(ForestGameUI ui,float x,Product product,string label)
    {
        var next=Next(product);
        if (next==null)
        {
            ui.Text(x,370,240,63,label+" · 완료",ui.Small);
            return;
        }
        string requirement=Requirement(product);
        string subtitle=requirement!=""?requirement:next.effect;
        if(ui.Button(x,366,234,33,label+" · $"+next.price.ToString("N0"),requirement==""&&game.Money>=next.price))
            BuyFromFarmStation(product);
        ui.Text(x,401,234,36,subtitle,ui.Label(10,ui.Muted));
    }

    private void ModeButton(ForestGameUI ui,float x,int bit,string label,int level)
    {
        if (ui.Button(x,226,180,34,label+((state.modes&bit)!=0 ? " · 켜짐" : " · 꺼짐"),Level(Product.Drone)>=level))
        {
            state.modes^=bit;
            CancelFleet(false);
        }
    }
}
