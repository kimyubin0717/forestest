#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ForestUiInputTests
{
    private static Type T(string name)=>Type.GetType(name+", Assembly-CSharp",true);
    private static void Set(object o,string field,object value)=>o.GetType().GetField(field,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(o,value);
    private static object Call(object o,string method,params object[] args)=>o.GetType().GetMethod(method).Invoke(o,args);
    [UnityTest]public IEnumerator ThreeNumberKeysSelectMappedUpgradeAndIgnoreOldExtraSlots()
    {
        var scene=SceneManager.CreateScene("Forest UI keys "+Guid.NewGuid().ToString("N"));var root=new GameObject("UI keys marker");SceneManager.MoveGameObjectToScene(root,scene);
        var previous=Keyboard.current;var keyboard=InputSystem.AddDevice<Keyboard>("UI virtual keyboard");
        try
        {
            var game=root.AddComponent(T("ForestGameSession"));((Behaviour)game).enabled=false;
            Set(game,"<State>k__BackingField",Enum.Parse(T("ForestGameSession+ScreenState"),"Playing"));
            var inventory=root.AddComponent(T("ForestPlayerInventory"));Set(game,"inventory",inventory);
            var models=new GameObject[8];for(int i=0;i<8;i++){models[i]=new GameObject("model "+i);SceneManager.MoveGameObjectToScene(models[i],scene);models[i].transform.SetParent(root.transform);}
            Set(inventory,"toolModels",models);foreach(int id in new[]{0,2,1,6})Call(inventory,"GrantTool",id);
            var input=root.AddComponent(T("ForestPlayerInput"));Set(input,"game",game);
            var keys=new[]{Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4};var expected=new[]{0,6,2,2};
            for(int i=0;i<keys.Length;i++)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys[i]));yield return null;yield return null;
                Assert.That(inventory.GetType().GetProperty("SelectedSlot").GetValue(inventory),Is.EqualTo(expected[i]));
            }
        }
        finally{InputSystem.RemoveDevice(keyboard);if(previous!=null)previous.MakeCurrent();UnityEngine.Object.DestroyImmediate(root);SceneManager.UnloadSceneAsync(scene);}
    }
}
#endif
