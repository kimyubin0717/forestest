using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class ForestEssentials50Builder
{
    const string Root = "Assets/Game/Art/ForestEssentials50";
    [Serializable] public class Pack { public Model[] models; public Surface[] materials; public int triangles; }
    [Serializable] public class Model { public int id, triangles; public string name, label, category, collision, hingePart, hingeAxis; public float[] size, hinge; }
    [Serializable] public class Surface { public string name; public float[] baseColor; public float metal, rough, emission; }
    static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    static Bounds BoundsOf(GameObject obj) { var rs=obj.GetComponentsInChildren<Renderer>(); Require(rs.Length>0,obj.name+" missing mesh"); var b=rs[0].bounds; foreach(var r in rs.Skip(1)) b.Encapsulate(r.bounds); return b; }
    static void Layer(GameObject obj) { foreach(var t in obj.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=31; }

    [MenuItem("Tools/Forest Essentials 50/Build and verify pack")]
    public static string Build()
    {
        Require(!EditorApplication.isPlaying,"Exit play mode first");
        var data=JsonUtility.FromJson<Pack>(File.ReadAllText(Root+"/manifest.json"));
        Require(data.models.Length==50 && data.models.Select(m=>m.name).Distinct().Count()==50,"Expected 50 unique models");
        var shader=Shader.Find("Universal Render Pipeline/Lit"); Require(shader!=null,"URP Lit unavailable");
        foreach(var folder in new[]{"Materials","Prefabs","Scenes"}) Directory.CreateDirectory(Root+"/"+folder);
        AssetDatabase.Refresh();
        var materials=new Dictionary<string,Material>();
        foreach(var s in data.materials)
        {
            string path=Root+"/Materials/"+s.name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null) { mat=new Material(shader); AssetDatabase.CreateAsset(mat,path); }
            mat.shader=shader; var c=new Color(s.baseColor[0],s.baseColor[1],s.baseColor[2],s.baseColor[3]);
            mat.SetColor("_BaseColor",c); mat.SetFloat("_Metallic",s.metal); mat.SetFloat("_Smoothness",1-s.rough); mat.SetFloat("_Cull",0); mat.enableInstancing=true;
            if(s.emission>0) {mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",c*s.emission);}
            EditorUtility.SetDirty(mat); materials.Add(s.name,mat);
        }
        var original=SceneManager.GetActiveScene(); bool originalDirty=original.isDirty;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        int triangleTotal=0;
        try
        {
            foreach(var m in data.models)
            {
                Require(System.Text.RegularExpressions.Regex.IsMatch(m.name,@"^FEP_\d{2}_[A-Za-z0-9]+$"),"Invalid model name");
                string fbx="Assets/Generated/Blender/"+m.name+".fbx";
                var importer=AssetImporter.GetAtPath(fbx) as ModelImporter; Require(importer!=null,"Missing "+fbx);
                importer.globalScale=1; importer.importAnimation=false; importer.generateSecondaryUV=true; importer.isReadable=true; importer.SaveAndReimport();
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(fbx); Require(source!=null,"FBX load failed");
                var root=new GameObject(m.name);
                try
                {
                    var model=(GameObject)PrefabUtility.InstantiatePrefab(source,scene); model.transform.SetParent(root.transform,false);
                    PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                    // The Blender bridge mirrors X; compensate once under an identity prefab root.
                    model.transform.localScale=new Vector3(-1,1,1);
                    foreach(var renderer in root.GetComponentsInChildren<Renderer>())
                    {
                        renderer.sharedMaterials=renderer.sharedMaterials.Select(mat=>{Require(mat!=null && materials.ContainsKey(mat.name),"Unmapped material in "+m.name);return materials[mat.name];}).ToArray();
                    }
                    int triangles=0;
                    foreach(var mf in root.GetComponentsInChildren<MeshFilter>())
                    {
                        Require(mf.sharedMesh!=null && mf.sharedMesh.uv.Length==mf.sharedMesh.vertexCount,"UV missing "+m.name);
                        triangles+=mf.sharedMesh.triangles.Length/3;
                        if(m.collision=="mesh") mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
                    }
                    Require(triangles==m.triangles,"Triangle mismatch "+m.name+": "+triangles+" != "+m.triangles); triangleTotal+=triangles;
                    if(m.hinge!=null && m.hinge.Length==3)
                    {
                        var part=root.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name.EndsWith("__"+m.hingePart));
                        var pivot=new GameObject(m.hingePart+"_Hinge_"+m.hingeAxis);pivot.transform.SetParent(root.transform,false);pivot.transform.localPosition=new Vector3(m.hinge[0],m.hinge[1],m.hinge[2]);part.transform.SetParent(pivot.transform,true);
                    }
                    var bounds=BoundsOf(root); Require(bounds.size.x>0 && bounds.size.y>0 && bounds.size.z>0,"Empty bounds "+m.name);
                    Require(Mathf.Abs(bounds.min.y)<.01f,"Not grounded "+m.name+": "+bounds.min.y);
                    Require(Vector3.Distance(bounds.size,new Vector3(m.size[0],m.size[1],m.size[2]))<.03f,"Scale mismatch "+m.name+" "+bounds.size);
                    if(m.collision=="box") {var box=root.AddComponent<BoxCollider>();box.center=bounds.center;box.size=bounds.size;}
                    PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/"+m.name+".prefab");
                }
                finally {UnityEngine.Object.DestroyImmediate(root);}
            }
            Require(triangleTotal==data.triangles,"Pack triangle total mismatch");
            var cameraObject=new GameObject("Pack overview camera");var camera=cameraObject.AddComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=19;camera.transform.position=new Vector3(24,34,-34);camera.transform.LookAt(new Vector3(0,.4f,0));camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.055f,.075f,.09f);camera.farClipPlane=150;
            var lightObject=new GameObject("Pack directional light");var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.5f;light.transform.rotation=Quaternion.Euler(48,-28,0);light.cullingMask=1<<31;light.shadows=LightShadows.Soft;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.50f,.56f,.62f);
            var stage=new Material(shader);stage.SetColor("_BaseColor",new Color(.10f,.15f,.15f));stage.SetFloat("_Smoothness",.05f);
            string stagePath=Root+"/Materials/DisplayStage.mat";var oldStage=AssetDatabase.LoadAssetAtPath<Material>(stagePath);
            if(oldStage==null) AssetDatabase.CreateAsset(stage,stagePath);else {UnityEngine.Object.DestroyImmediate(stage);stage=oldStage;}
            foreach(var m in data.models)
            {
                int i=m.id-1; var position=new Vector3((i%8-3.5f)*4.5f,.09f,(i/8-3)*4.1f);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+m.name+".prefab");var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);obj.transform.position=position;Layer(obj);
                var tile=GameObject.CreatePrimitive(PrimitiveType.Cube);tile.name="Display tile "+m.id;tile.transform.position=position+new Vector3(0,-.065f,0);tile.transform.localScale=new Vector3(4.34f,.05f,3.9f);tile.GetComponent<Renderer>().sharedMaterial=stage;UnityEngine.Object.DestroyImmediate(tile.GetComponent<Collider>());Layer(tile);
                var label=new GameObject("Label "+m.id);label.transform.position=position+new Vector3(0,.07f,-1.75f);label.transform.rotation=camera.transform.rotation;
                var text=label.AddComponent<TextMesh>();text.text=m.id.ToString("00")+"  "+m.name.Substring(7);text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.fontSize=64;text.characterSize=.055f;text.color=new Color(.84f,.91f,.84f);Layer(label);
            }
            string physics=VerifyPhysics(scene);
            EditorSceneManager.SaveScene(scene,Root+"/Scenes/ForestEssentials50.unity");
            AssetDatabase.SaveAssets();
            string report="50 prefabs; "+data.materials.Length+" model materials; "+triangleTotal+" triangles; UV, units, pivots, materials and grounding PASS. "+physics;
            File.WriteAllText(Root+"/Verification.txt",report);
            return report;
        }
        finally
        {
            SceneManager.SetActiveScene(original);EditorSceneManager.CloseScene(scene,true);
            Require(original.isDirty==originalDirty,"Original scene dirty state changed");
        }
    }

    static string VerifyPhysics(Scene scene)
    {
        var point=new Vector3(1000,100,1000);RaycastHit hit;
        foreach(string name in new[]{"FEP_02_OpenCrate","FEP_50_Footbridge","FEP_43_FenceGate"})
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+name+".prefab");var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);obj.transform.position=point;Layer(obj);Physics.SyncTransforms();
            try
            {
                if(name.Contains("OpenCrate")) {Require(Physics.Raycast(point+Vector3.up*3,Vector3.down,out hit,4,1<<31),"Crate collision missing");Require(hit.point.y-point.y<.25f,"Crate opening blocked");}
                else if(name.Contains("Footbridge")) {Require(Physics.Raycast(point+Vector3.up*3,Vector3.down,out hit,4,1<<31),"Bridge deck collision missing");Require(hit.point.y-point.y<.6f,"Bridge deck too high");}
                else
                {
                    var origin=point+new Vector3(0,.77f,-2);Require(Physics.Raycast(origin,Vector3.forward,out hit,4,1<<31),"Gate closed collision missing");
                    var hinge=obj.GetComponentsInChildren<Transform>().Single(t=>t.name=="GateLeaf_Hinge_Y");hinge.localRotation=Quaternion.Euler(0,85,0);Physics.SyncTransforms();Require(!Physics.Raycast(origin,Vector3.forward,4,1<<31),"Gate opening blocked");
                }
            }
            finally {UnityEngine.Object.DestroyImmediate(obj);Physics.SyncTransforms();}
        }
        return "Crate opening, bridge walk surface and gate hinge collision PASS.";
    }
}
