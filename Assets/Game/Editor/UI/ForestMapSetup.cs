using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class ForestMapSetup
{
    [MenuItem("Forest/Map/Rebuild top view only")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play mode before rebuilding the map.");
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/Gameplay/ForestPlayground.unity");
        if(!scene.isLoaded)throw new InvalidOperationException("Open ForestPlayground before rebuilding the map.");
        CaptureMap(scene);
    }
    private static void CaptureMap(Scene scene)
    {
        const string folder="Assets/Game/Resources/Maps";Directory.CreateDirectory(folder);
        var bounds=ForestVillageOverlay.MapBounds;var obj=new GameObject("Temporary top-view map camera");SceneManager.MoveGameObjectToScene(obj,scene);
        var camera=obj.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=bounds.height*.5f;camera.aspect=1;
        camera.transform.position=new Vector3(bounds.center.x,300,bounds.center.y);camera.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
        camera.nearClipPlane=.1f;camera.farClipPlane=400;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.64f,.78f,.58f);
        bool asynchronousShaders=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
        bool fog=RenderSettings.fog;RenderSettings.fog=false;
        var hidden=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&(r.name=="Continuous grass horizon"||r.name=="VIS_FreshMeadowGrass"||r.name=="VIS_SpringWildflowers")).ToArray();
        foreach(var renderer in hidden)renderer.enabled=false;
        var lods=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);foreach(var lod in lods)lod.ForceLOD(0);
        var renderers=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        var originals=renderers.Select(r=>r.sharedMaterials).ToArray();var palette=new System.Collections.Generic.Dictionary<Material,Material>();
        for(int index=0;index<renderers.Length;index++)renderers[index].sharedMaterials=originals[index].Select(source=>
        {
            if(source==null)return null;
            if(palette.TryGetValue(source,out var flat))return flat;
            flat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));var color=source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):Color.gray;
            Color.RGBToHSV(color,out float hue,out float saturation,out float value);color=Color.HSVToRGB(hue,saturation*.45f,Mathf.Clamp(value*.7f,.15f,.65f));
            var name=source.name.ToLowerInvariant();
            if(name.Contains("grass")||name.Contains("meadow"))color=new Color(.39f,.53f,.29f);
            else if(name.Contains("leaf")||name.Contains("leaves")||name.Contains("treegreen")||name.Contains("treelight"))color=new Color(.15f,.31f,.12f);
            else if(name.Contains("lane")||name.Contains("path"))color=new Color(.61f,.48f,.30f);
            else if(name.Contains("soil")||name.Contains("earth"))color=new Color(.34f,.24f,.13f);
            flat.SetColor("_BaseColor",color);palette.Add(source,flat);return flat;
        }).ToArray();
        var sun=RenderSettings.sun;var lightObject=new GameObject("Temporary map daylight");var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.6f;light.transform.rotation=Quaternion.Euler(65,-30,0);RenderSettings.sun=light;
        var texture=new RenderTexture(1024,1024,24);var previous=RenderTexture.active;
        try
        {
            camera.targetTexture=texture;camera.Render();RenderTexture.active=texture;
            var pixels=new Texture2D(1024,1024,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1024,1024),0,0);pixels.Apply();
            File.WriteAllBytes(folder+"/VillageTopView.png",pixels.EncodeToPNG());UnityEngine.Object.DestroyImmediate(pixels);
        }
        finally{ShaderUtil.allowAsyncCompilation=asynchronousShaders;for(int index=0;index<renderers.Length;index++)if(renderers[index]!=null)renderers[index].sharedMaterials=originals[index];foreach(var flat in palette.Values)UnityEngine.Object.DestroyImmediate(flat);foreach(var renderer in hidden)if(renderer!=null)renderer.enabled=true;foreach(var lod in lods)if(lod!=null)lod.ForceLOD(-1);RenderSettings.sun=sun;UnityEngine.Object.DestroyImmediate(lightObject);RenderTexture.active=previous;RenderSettings.fog=fog;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(obj);}
        AssetDatabase.ImportAsset(folder+"/VillageTopView.png",ImportAssetOptions.ForceUpdate);
        var importer=(TextureImporter)AssetImporter.GetAtPath(folder+"/VillageTopView.png");importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
    }
}
