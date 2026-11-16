using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ForestMapInputTests
{
    private static Type T(string n)=>Type.GetType(n+", Assembly-CSharp",true);
    [UnityTest]public IEnumerator MOpensAndClosesMapAndMenuClosesIt()
    {
        var scene=SceneManager.CreateScene("Map input check "+Guid.NewGuid().ToString("N"));var root=new GameObject("Map input harness");SceneManager.MoveGameObjectToScene(root,scene);
        var previous=Keyboard.current;var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        try
        {
            var game=(Behaviour)root.AddComponent(T("ForestGameSession"));game.enabled=false;
            var ui=(Behaviour)root.AddComponent(T("ForestGameUI"));ui.enabled=false;
            var overlay=root.GetComponent(T("ForestVillageOverlay"));Assert.That(overlay,Is.Not.Null);
            game.GetType().GetProperty("State").SetValue(game,Enum.Parse(T("ForestGameSession+ScreenState"),"Playing"));
            var update=overlay.GetType().GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic);var opened=overlay.GetType().GetProperty("MapOpen");
            void Frame(params Key[] keys){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));InputSystem.Update();update.Invoke(overlay,null);}
            Frame(Key.M);Assert.That(opened.GetValue(overlay),Is.True);Frame();Frame(Key.M);Assert.That(opened.GetValue(overlay),Is.False);
            Frame();Frame(Key.M);Assert.That(opened.GetValue(overlay),Is.True);
            game.GetType().GetProperty("State").SetValue(game,Enum.Parse(T("ForestGameSession+ScreenState"),"Dialogue"));Frame();Assert.That(opened.GetValue(overlay),Is.False);yield return null;
        }
        finally{InputSystem.RemoveDevice(keyboard);if(previous!=null)previous.MakeCurrent();UnityEngine.Object.Destroy(root);SceneManager.UnloadSceneAsync(scene);}
    }
}
