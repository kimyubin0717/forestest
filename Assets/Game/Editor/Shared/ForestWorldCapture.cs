using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class ForestSeasonsMineSetup
{
    public static void Capture(string name,Vector3 position,Vector3 target)
    {
        var obj=new GameObject("Season mine capture camera");var camera=obj.AddComponent<Camera>();camera.transform.position=position;camera.transform.LookAt(target);camera.fieldOfView=65;camera.farClipPlane=800;
        var rt=new RenderTexture(1600,1000,24);var texture=new Texture2D(1600,1000,TextureFormat.RGB24,false);var previous=RenderTexture.active;
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1600,1000),0,0);texture.Apply();string folder=Source+(name.StartsWith("Season")?"/Seasons/Previews":"/Mining/Previews");Directory.CreateDirectory(folder);File.WriteAllBytes(folder+"/"+name+".png",texture.EncodeToPNG());}
        finally{RenderTexture.active=previous;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(obj);}
    }
}
