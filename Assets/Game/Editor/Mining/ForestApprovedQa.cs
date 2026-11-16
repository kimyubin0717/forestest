using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public sealed class ForestApprovedQa : ICallbacks
{
    private static string Output=>SessionState.GetBool("ForestEveningQA",false)?"Verification/EveningFixes":"Verification/ApprovedResume";
    private static TestRunnerApi api;private static int frames;
    static ForestApprovedQa()
    {
        string stage=SessionState.GetString("ApprovedQaStage","");if(stage!="")Register();
        if(stage=="wait-play"||stage=="finish"){frames=0;EditorApplication.update+=Advance;}
    }
    public static void Run()
    {
        try
        {
            Directory.CreateDirectory(Output);EditorSceneManager.OpenScene("Assets/Scenes/Gameplay/ForestPlayground.unity");
            File.WriteAllText(Output+"/applied.txt","Main continuous mine applied before QA");
            CaptureMine();Register();SessionState.SetString("ApprovedQaStage","edit");StartTests(TestMode.EditMode);
        }
        catch(Exception ex){File.WriteAllText(Output+"/fatal.txt",ex.ToString());Debug.LogException(ex);EditorApplication.Exit(20);}
    }
    public static void RunEvening()
    {
        SessionState.SetBool("ForestEveningQA",true);Directory.CreateDirectory(Output);Register();
        SessionState.SetString("ApprovedQaStage","edit");StartTests(TestMode.EditMode);
    }
    public static void RunFocused()
    {
        Directory.CreateDirectory(Output);Register();SessionState.SetString("ApprovedQaStage","focused");
        api.Execute(new ExecutionSettings(new Filter{testMode=TestMode.PlayMode,assemblyNames=new[]{"ForestQA.PlayMode"},testNames=new[]{"ForestQaPlayModeTests","ForestVoxelPlayTests"}}));
    }
    private static void Register(){if(api!=null)return;api=ScriptableObject.CreateInstance<TestRunnerApi>();api.RegisterCallbacks(new ForestApprovedQa());}
    private static void StartTests(TestMode mode)=>api.Execute(new ExecutionSettings(new Filter{testMode=mode,assemblyNames=new[]{mode==TestMode.EditMode?"ForestQA.EditMode":"ForestQA.PlayMode"}}));
    private static void CaptureMine(string filename="main-mine-entrance",Vector3? position=null,Vector3? target=null)
    {
        var mine=UnityEngine.Object.FindObjectsByType<ForestSlopedMine>(FindObjectsSortMode.None).Single();var go=new GameObject("Temporary QA camera");SceneManager.MoveGameObjectToScene(go,mine.gameObject.scene);var camera=go.AddComponent<Camera>();
        var texture=new RenderTexture(1024,768,24);var old=RenderTexture.active;
        try
        {
            camera.targetTexture=texture;camera.nearClipPlane=.03f;camera.farClipPlane=250;camera.fieldOfView=75;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.18f,.22f,.26f);
            camera.transform.position=position??(mine.entrance.position-mine.entrance.forward*3+Vector3.up*1.55f);camera.transform.LookAt(target??(mine.entrance.position+mine.entrance.forward*4+Vector3.up*1.5f));
            camera.Render();RenderTexture.active=texture;var png=new Texture2D(1024,768,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,1024,768),0,0);png.Apply();File.WriteAllBytes(Output+"/"+filename+".png",png.EncodeToPNG());UnityEngine.Object.DestroyImmediate(png);
        }
        finally{RenderTexture.active=old;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(go);}
    }
    private static void CaptureLocalCarve()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Gameplay/ForestPlayground.unity");
        var mine=UnityEngine.Object.FindFirstObjectByType<ForestSlopedMine>();var world=mine.continuousTerrain.terrain;
        world.loadDistance=1000;world.Initialize();Physics.SyncTransforms();
        var eye=mine.entrance.position-mine.entrance.forward*1.5f+Vector3.up*1.5f;
        var target=mine.entrance.position+mine.entrance.forward*4+Vector3.up*.8f;
        var ray=new Ray(eye,(target-eye).normalized);float distance=float.PositiveInfinity;RaycastHit nearest=default;
        foreach(var chunk in world.GetComponentsInChildren<ForestVoxelChunk>())if(chunk.GetComponent<Collider>().Raycast(ray,out var hit,15)&&hit.distance<distance){nearest=hit;distance=hit.distance;}
        if(float.IsInfinity(distance))throw new Exception("No continuous earth hit for visual QA");
        CaptureMine("local-before",eye,nearest.point);
        world.Carve(nearest.point-nearest.normal*.25f,.85f);CaptureMine("local-after",eye,nearest.point);
        File.WriteAllText(Output+"/local-carve.txt","Single local 0.85m brush. Dirty chunks rebuilt; scene changes discarded after capture. Hit="+nearest.point);
    }
    public void RunStarted(ITestAdaptor test){}
    public void TestStarted(ITestAdaptor test){}
    public void TestFinished(ITestResultAdaptor result){}
    public void RunFinished(ITestResultAdaptor result)
    {
        string stage=SessionState.GetString("ApprovedQaStage","");if(stage=="")return;
        Directory.CreateDirectory(Output);TestRunnerApi.SaveResultToFile(result,Output+"/"+stage+"-results.xml");File.WriteAllText(Output+"/"+stage+"-summary.txt",result.ResultState+" passed="+result.PassCount+" failed="+result.FailCount);
        SessionState.SetString("ApprovedQaStage",stage=="edit"?"wait-play":"finish");frames=0;EditorApplication.update-=Advance;EditorApplication.update+=Advance;
    }
    private static void Advance()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        var method=typeof(TestRunnerApi).GetMethod("IsRunActive",BindingFlags.Static|BindingFlags.NonPublic);if((bool)method.Invoke(null,null))return;
        if(++frames<12)return;EditorApplication.update-=Advance;
        string stage=SessionState.GetString("ApprovedQaStage","");
        if(stage=="wait-play"){SessionState.SetString("ApprovedQaStage","play");StartTests(TestMode.PlayMode);}
        else
        {
            SessionState.SetString("ApprovedQaStage","");
            if(SessionState.GetBool("ForestEveningQA",false)){File.WriteAllText(Output+"/finished.txt","Evening editor and play checks finished; editor left open.");SessionState.SetBool("ForestEveningQA",false);return;}
            CaptureLocalCarve();File.WriteAllText(Output+"/finished.txt","Editor and PlayMode QA finished");EditorApplication.Exit(0);
        }
    }
}
