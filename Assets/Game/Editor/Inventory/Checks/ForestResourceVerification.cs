using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

public static class ForestResourceVerification
{
    public static string Run()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Use edit mode");
        var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        var cursor=Cursor.lockState;bool visible=Cursor.visible;Keyboard keyboard=null;var previousKeyboard=Keyboard.current;
        var passed=new List<string>();
        try
        {
            var anchor=new GameObject("__ResourceTests");
            var fixture=typeof(ForestComponentVerification).GetMethod("CreateRig",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{anchor});
            var game=(ForestGameSession)fixture.GetType().GetField("game").GetValue(fixture);
            game.resources=game.player.gameObject.AddComponent<ForestResourceInventory>();
            var input=game.player.gameObject.AddComponent<ForestPlayerInput>();input.game=game;
            game.StartGame();
            game.OpenShop();Check(game.IsPlaying,"상인 없이 원격 상점 열기 차단",passed);
            game.ToggleInventory();
            Check(game.State==ForestGameSession.ScreenState.Inventory&&!game.CanControl,"가방 열기와 시점/도구 잠금",passed);
            game.ToggleInventory();Check(game.IsPlaying,"가방 토글 닫기",passed);
            game.ToggleInventory();game.Resume();Check(game.IsPlaying,"가방에서 작업 재개",passed);
            var bag=game.resources;
            Check(bag.Add(ForestResource.Wood,66)==66&&bag.slots[0].count==64&&bag.slots[1].count==2,"64개 단위 자동 스택",passed);
            bag.Move(1,2);Check(bag.slots[1]==null&&bag.slots[2].count==2,"가방 칸 이동",passed);
            bag.Clear();bag.Add(ForestResource.Stone,36*64-1);
            var overflow=ForestResourcePickup.Spawn(game,ForestResource.Stone,3,game.player.transform.position);
            Check(overflow.TryCollect()==1&&overflow.amount==2,"가방 부분 수용 후 남은 드롭 보존",passed);
            Check(overflow.TryCollect()==0&&overflow.amount==2,"가방이 가득 차도 아이템 소실 없음",passed);
            bag.Clear();overflow.TryCollect();Check(bag.Count(ForestResource.Stone)==2,"남겨둔 드롭 다시 줍기",passed);bag.Clear();
            var targets=new List<ForestWorkTree>();
            Type[] behaviours={typeof(ForestTreeWork),typeof(ForestOreWork),typeof(ForestCarpentryWork),typeof(ForestDiggingWork),typeof(ForestCropWork)};
            int[] slots={0,1,3,1,2}; // 삽(4)은 곡괭이(1)로 통합됨: 땅 파기도 곡괭이
            for(int n=0;n<behaviours.Length;n++)
            {
                var target=Target(game,behaviours[n],targets);var yield=target.gameObject.AddComponent<ForestResourceYield>();
                yield.item=n==0?ForestResource.Wood:n==1?ForestResource.Stone:n==4?ForestResource.Carrot:ForestResource.Soil;yield.amount=3;
                game.GrantTool(slots[n]);int before=CountDrops(game);
                for(int h=1;h<20;h++)CheckHit(target.TryHit(h));
                Check(!target.Completed&&target.Progress==19&&CountDrops(game)==before,behaviours[n].Name+" 19회 미완료/드롭 없음",passed);
                Check(!target.TryHit(19)&&target.Progress==19,"같은 휘두르기 중복 차단 "+n,passed);
                Check(target.TryHit(20)&&target.Completed&&CountDrops(game)==before+1,behaviours[n].Name+" 20회 완료/드롭",passed);
                Check(!target.TryHit(21)&&CountDrops(game)==before+1,"완료 후 중복 드롭 없음 "+n,passed);
            }
            var farm=Target(game,typeof(ForestFarmWork),targets);farm.needsShovelPreparation=true;farm.preparedVisual=new GameObject("Prepared");farm.preparedVisual.transform.SetParent(farm.transform);farm.ResetWork();
            game.GrantTool(2);Check(!farm.TryHit(1),"곡괭이 준비 전 괭이 거부",passed);game.GrantTool(1);int money=game.Money;
            for(int h=1;h<=20;h++)CheckHit(farm.TryHit(h));Check(farm.Prepared&&!farm.Completed&&game.Money==money,"곡괭이 준비 20회/보상 없음",passed);
            game.GrantTool(2);for(int h=21;h<=40;h++)CheckHit(farm.TryHit(h));Check(farm.Completed,"준비 후 괭이 20회 경작",passed);
            var merchantObject=new GameObject("Test Merchant");merchantObject.transform.position=game.tool.viewCamera.transform.position+game.tool.viewCamera.transform.forward*1.8f;
            var merchant=merchantObject.AddComponent<ForestMerchant>();merchantObject.AddComponent<BoxCollider>().size=Vector3.one*.3f;Physics.SyncTransforms();
            game.OpenShop();Check(game.State==ForestGameSession.ScreenState.Shop&&game.ActiveMerchant==merchant,"바라보는 가까운 NPC만 상점 열기",passed);
            // Existing tools were granted by preceding work tests; use improved axe for this transaction.
            game.wallet.CreditSale(1000);int cash=game.Money;
            merchant.transform.position+=Vector3.right*10;Physics.SyncTransforms();Check(!game.BuyTool(5)&&game.Money==cash,"멀어진 NPC 구매 차단",passed);
            merchant.transform.position-=Vector3.right*10;Physics.SyncTransforms();Check(game.BuyTool(5)&&game.Money==cash-game.prices[5],"NPC에서 실제 구매/차감/도구 지급",passed);
            Check(!game.BuyTool(5),"중복 구매 차단",passed);game.Resume();
            game.trees=targets.ToArray();game.resources.Add(ForestResource.Wood,5);game.StartGame();
            Check(game.resources.Count(ForestResource.Wood)==0&&CountDrops(game)==0&&!farm.Prepared&&!farm.Completed,"재시작 시 가방/드롭/준비 상태 초기화",passed);
            return "{\"success\":true,\"passedCount\":"+passed.Count+",\"passed\":["+string.Join(",",passed.ConvertAll(x=>"\""+x+"\""))+" ]}";
        }
        catch(Exception e){return "{\"success\":false,\"error\":\""+e.ToString().Replace("\\","/").Replace("\"","'").Replace("\r","").Replace("\n"," ")+"\"}";}
        finally
        {
            if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(previousKeyboard!=null)previousKeyboard.MakeCurrent();
            SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);Cursor.lockState=cursor;Cursor.visible=visible;
        }
    }
    private static void TickInput(){typeof(InputSystem).GetMethod("Update",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(InputUpdateType)},null).Invoke(null,new object[]{InputUpdateType.Dynamic});}
    private static int CountDrops(ForestGameSession game){int n=0;foreach(var d in UnityEngine.Object.FindObjectsByType<ForestResourcePickup>(FindObjectsSortMode.None))if(d.game==game)n++;return n;}
    private static void Check(bool ok,string name,List<string> passed){if(!ok)throw new Exception(name);passed.Add(name);}
    private static void CheckHit(bool ok){if(!ok)throw new Exception("Expected valid work hit");}
    private static ForestWorkTree Target(ForestGameSession game,Type rules,List<ForestWorkTree> targets)
    {
        var obj=new GameObject(rules.Name);obj.transform.position=game.player.transform.position+Vector3.left*20+Vector3.forward*targets.Count*2;
        var target=obj.AddComponent<ForestWorkTree>();target.game=game;target.requiredHits=20;target.reward=0;target.workCollider=obj.AddComponent<BoxCollider>();
        target.behaviour=(ForestWorkBehaviour)obj.AddComponent(rules);target.kind=target.behaviour.Kind;
        target.visual=new GameObject("Visual");target.visual.transform.SetParent(obj.transform,false);targets.Add(target);return target;
    }
}
