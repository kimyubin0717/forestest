using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class ForestTradingVerification
{
    public static string Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Run in edit mode.");
        var original = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var cursor = Cursor.lockState; bool visible = Cursor.visible;
        var passed = new List<string>();
        Action<bool, string> check = (ok, name) => { if (!ok) throw new Exception(name); passed.Add(name); };
        try
        {
            var anchor = new GameObject("__TradingVerification");
            var fixture = typeof(ForestComponentVerification).GetMethod("CreateRig", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { anchor });
            var game = (ForestGameSession)fixture.GetType().GetField("game").GetValue(fixture);
            var bag = game.player.gameObject.AddComponent<ForestResourceInventory>(); game.resources = bag;
            game.StartGame(); game.GrantTool(0);
            var tree = new GameObject("Income tree"); tree.transform.position = game.player.transform.position + Vector3.left * 10;
            var work = tree.AddComponent<ForestWorkTree>(); work.game = game; work.requiredHits = 1; work.reward = 9000;
            work.behaviour = tree.AddComponent<ForestTreeWork>(); work.kind = ForestWorkTree.WorkKind.Tree;
            work.visual = new GameObject("Wood visual"); work.visual.transform.SetParent(tree.transform);
            work.workCollider = tree.AddComponent<BoxCollider>();
            var yield = tree.AddComponent<ForestResourceYield>(); yield.item = ForestResource.Wood; yield.amount = 3;
            check(work.TryHit(1) && work.Completed && game.Money == 0 && game.CompletedJobs == 1, "Work counts completion without giving money");
            var drop = UnityEngine.Object.FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None).Single(d => d.game == game);
            check(drop.TryCollect() == 3 && bag.Count(ForestResource.Wood) == 3 && game.Money == 0, "Collecting items does not give money");
            check(game.shop.Sell(ForestResource.Wood, 1) == 0 && bag.Count(ForestResource.Wood) == 3, "Remote sale blocked outside shop");
            var merchantObject = new GameObject("Trading merchant");
            merchantObject.transform.position = game.tool.viewCamera.transform.position + game.tool.viewCamera.transform.forward * 1.8f;
            var merchant = merchantObject.AddComponent<ForestMerchant>(); merchantObject.AddComponent<BoxCollider>().size = Vector3.one * .3f;
            Physics.SyncTransforms(); game.OpenShop();
            check(game.State == ForestGameSession.ScreenState.Shop, "Nearby focused merchant opens shop");
            // 2026-12-01 목재 판매가 10배(ForestShop 배율). 고정값 대신 실제 판매가로 확인한다.
            int wood = game.shop.SalePrice(ForestResource.Wood);
            check(wood > 0 && game.shop.Sell(ForestResource.Wood, 1) == wood && bag.Count(ForestResource.Wood) == 2 && game.Money == wood, "Single item sale removes one item and credits exact price");
            check(game.shop.Sell(ForestResource.Wood, int.MaxValue) == wood * 2 && bag.Count(ForestResource.Wood) == 0 && game.Money == wood * 3, "Sell all clamps to available quantity");
            check(game.shop.Sell(ForestResource.Wood, 1) == 0 && game.Money == wood * 3, "Repeated sale cannot duplicate money");
            bag.Add(ForestResource.Wood, 6); game.shop.Sell(ForestResource.Wood, int.MaxValue);
            check(game.Money == wood * 9 && game.BuyTool(3) && game.HasTool(3) && game.Money == wood * 9 - game.prices[3], "Gather-sell-buy progression works from zero money"); // 곡괭이는 기본 지급이라 망치로 구매 확인
            check(game.CompletedJobs == 1, "Sales and purchases do not increase completed jobs");
            bag.Add(ForestResource.Stone, 70);
            check(game.shop.Sell(ForestResource.Stone, 65) == 65 * game.shop.SalePrice(ForestResource.Stone) && bag.Count(ForestResource.Stone) == 5, "Selling across multiple stacks preserves remainder");
            check(game.shop.Sell(ForestResource.Stone, 0) == 0 && game.shop.Sell(ForestResource.Stone, -1) == 0 && bag.Count(ForestResource.Stone) == 5, "Zero and negative requests rejected");
            check(game.shop.Sell((ForestResource)(-1), 1) == 0 && game.shop.Sell((ForestResource)999, 1) == 0, "Invalid resource IDs rejected");
            int cash = game.Money;
            merchant.transform.position += Vector3.right * 10; Physics.SyncTransforms();
            check(game.shop.Sell(ForestResource.Stone, 1) == 0 && game.Money == cash && bag.Count(ForestResource.Stone) == 5, "Walking away blocks sales without losing items");
            merchant.transform.position -= Vector3.right * 10; Physics.SyncTransforms();
            int price = game.shop.sellPrices[1]; game.shop.sellPrices[1] = -1;
            check(game.shop.Sell(ForestResource.Stone, 1) == 0 && bag.Count(ForestResource.Stone) == 5, "Negative configured price cannot consume items");
            game.shop.sellPrices[1] = price;
            check(!bag.Remove(ForestResource.Stone, 6) && bag.Count(ForestResource.Stone) == 5, "Insufficient removal is atomic");
            check(!game.wallet.CreditSale(-1) && game.Money == cash, "Negative money credit rejected");
            game.wallet.CreditSale(int.MaxValue - game.Money);
            check(game.shop.Sell(ForestResource.Stone, 1) == 0 && game.Money == int.MaxValue && bag.Count(ForestResource.Stone) == 5, "Overflow sale rejected before removing inventory");
            check(!game.wallet.CreditSale(1) && game.Money == int.MaxValue, "Wallet overflow rejected");
            game.trees = new[] { work }; game.StartGame();
            check(game.Money == game.initialMoney && bag.Count(ForestResource.Stone) == 0 && !game.HasTool(3), "Restart resets sales money, bag and tools");
            return "{\"success\":true,\"passedCount\":" + passed.Count + ",\"checks\":[" + string.Join(",", passed.Select(s => "\"" + s + "\"")) + "]}";
        }
        catch (Exception e) { return "{\"success\":false,\"error\":\"" + e.ToString().Replace("\\", "/").Replace("\"", "'").Replace("\n", " ").Replace("\r", "") + "\"}"; }
        finally { SceneManager.SetActiveScene(original); EditorSceneManager.CloseScene(scene, true); Cursor.lockState = cursor; Cursor.visible = visible; }
    }
}
