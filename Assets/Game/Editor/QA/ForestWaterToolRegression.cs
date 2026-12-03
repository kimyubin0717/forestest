using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class ForestWaterToolRegression
{
    public static string Status { get; private set; } = "idle";
    static Exception failure;
    public static void Start(){failure=null;Status="running";UnityEngine.Object.FindFirstObjectByType<ForestGameSession>().StartCoroutine(Run());}
    static bool Step(IEnumerator run){try{return run.MoveNext();}catch(Exception e){failure=e;return false;}}
    static IEnumerator Invoke(object target,string name){try{return (IEnumerator)target.GetType().GetMethod(name).Invoke(target,null);}catch(Exception e){failure=e;return Empty();}}
    static IEnumerator Empty(){yield break;}
    static IEnumerator Run()
    {
        var log=new List<string>();var type=Type.GetType("ForestToolInteractionTests, ForestQA.PlayMode",true);
        foreach(string name in new[]{"ManualToolsDispatchMouseStrokesToCorrectWorkAndRewardOnce","SolidWallBlocksManualToolFromWorkingTargetBehindIt","PoweredDrillsRequireUnblockedTipTierButtonAndCooldown","GroundFarmRequiresPickaxePreparationThenHoe"})
        {
            var fixture=Activator.CreateInstance(type);var setup=Invoke(fixture,"Setup");while(Step(setup))yield return setup.Current;
            if(failure==null){var run=Invoke(fixture,name);while(Step(run))yield return run.Current;}
            var cleanup=Invoke(fixture,"Cleanup");while(Step(cleanup))yield return cleanup.Current;
            log.Add((failure==null?"PASS ":"FAIL ")+name);if(failure!=null)break;
        }
        Status=failure==null?"PASS":failure.ToString();log.Add(Status);File.WriteAllLines(ForestWaterVerification.Folder+"/tools.txt",log);
    }
}
