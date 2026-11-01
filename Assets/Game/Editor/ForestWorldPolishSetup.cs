using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestWorldPolishSetup
{
    const string Crops="Assets/Props/Farming/CartoonFarmCrops";
    const string House="Assets/Environment/Buildings/BlacksmithHouse";
    static void Folder(string path)
    {if(AssetDatabase.IsValidFolder(path))return;int slash=path.LastIndexOf('/');Folder(path.Substring(0,slash));AssetDatabase.CreateFolder(path.Substring(0,slash),path.Substring(slash+1));}
    static string Move(string from,string to)
    {
        if(!AssetDatabase.IsValidFolder(from))return "Already grouped";
        Folder(to.Substring(0,to.LastIndexOf('/')));var guids=AssetDatabase.FindAssets("",new[]{from});
        string error=AssetDatabase.MoveAsset(from,to);if(error.Length>0)throw new InvalidOperationException(error);
        int kept=guids.Count(g=>!string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(g)));
        if(kept!=guids.Length)throw new InvalidOperationException("Imported GUID missing");return kept+" GUIDs retained";
    }
    public static string Organize()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit mode required");
        return "Farm: "+Move("Assets/Cartoon_Farm_Crops",Crops)+"; House: "+Move("Assets/Holy Assets Games/3D The Blacksmith's House",House);
    }
    static void Materials(string root)
    {
        foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{root}))
        {
            var mat=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));if(mat.shader.name.Contains("Universal"))continue;
            var texture=mat.HasProperty("_MainTex")?mat.GetTexture("_MainTex"):null;var color=mat.HasProperty("_Color")?mat.GetColor("_Color"):Color.white;
            var normal=mat.HasProperty("_BumpMap")?mat.GetTexture("_BumpMap"):null;var ao=mat.HasProperty("_OcclusionMap")?mat.GetTexture("_OcclusionMap"):null;
            mat.shader=Shader.Find("Universal Render Pipeline/Lit");mat.shaderKeywords=new string[0];mat.SetTexture("_BaseMap",texture);mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Smoothness",.12f);mat.SetFloat("_Metallic",0);mat.SetFloat("_Cull",2);
            if(normal!=null){mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");}
            if(ao!=null){mat.SetTexture("_OcclusionMap",ao);mat.SetFloat("_OcclusionStrength",.7f);mat.EnableKeyword("_OCCLUSIONMAP");}
            EditorUtility.SetDirty(mat);
        }
        foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{root}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);if(!(path.Contains("_AO_")||path.Contains("_Metallic_")||path.Contains("_Roughness_")))continue;
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer!=null&&importer.sRGBTexture){importer.sRGBTexture=false;importer.SaveAndReimport();}
        }
    }
    static Material Mat(string name,Color color)
    {
        var path="Assets/Game/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat!=null)return mat;
        mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.15f);AssetDatabase.CreateAsset(mat,path);return mat;
    }
    static GameObject Box(string name,Transform parent,Vector3 position,Vector3 scale,Material mat,bool solid=false)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.transform.localScale=scale;obj.GetComponent<Renderer>().sharedMaterial=mat;
        if(!solid)UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());return obj;
    }
    static GameObject Prefab(string path,Transform parent,Vector3 position,float scale)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab==null)throw new InvalidOperationException(path);
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab);obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.transform.localScale*=scale;return obj;
    }
    static void RemoveColliders(GameObject obj)
    {foreach(var collider in obj.GetComponentsInChildren<Collider>(true))collider.enabled=false;}
    static Vector3 Ground(Terrain t,Vector3 p){p.y=t.SampleHeight(p)+t.transform.position.y;return p;}
    static void Fence(Transform parent,Vector3 a,Vector3 b,Material wood)
    {
        float length=Vector3.Distance(a,b);int count=Mathf.CeilToInt(length/2.7f);
        for(int i=0;i<=count;i++)Box("Fence Post",parent,Vector3.Lerp(a,b,(float)i/count)+Vector3.up*.45f,new Vector3(.12f,.9f,.12f),wood);
        for(int i=0;i<count;i++)for(int rail=0;rail<2;rail++)
        {
            var p=Vector3.Lerp(a,b,(i+.5f)/count)+Vector3.up*(.3f+rail*.32f);var obj=Box("Fence Rail",parent,p,new Vector3(.08f,.1f,length/count),wood);obj.transform.localRotation=Quaternion.LookRotation(b-a);
        }
    }
    public static string Apply()
    {
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();var scene=game.gameObject.scene;
        if(EditorApplication.isPlaying||scene.isDirty)throw new InvalidOperationException("Saved edit mode scene required");
        if(GameObject.Find("Home and World Details")!=null)return "Already applied";
        Organize();Materials(Crops);Materials(House);
        var terrain=Terrain.activeTerrain;var data=terrain.terrainData;int r=data.heightmapResolution;var heights=data.GetHeights(0,0,r,r);
        for(int z=0;z<r;z++)for(int x=0;x<r;x++)
        {
            var p=new Vector2(x*180f/(r-1),z*180f/(r-1));
            // Extend the home clearing into the covered porch and frame distant edges with low hills.
            float homeDistance=Mathf.Max(Mathf.Abs(p.x-75)-9,Mathf.Abs(p.y-69)-9);
            float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,4,homeDistance));float h=heights[z,x]*data.size.y;h=Mathf.Lerp(h,1,blend);
            float edge=Mathf.Min(Mathf.Min(p.x,180-p.x),Mathf.Min(p.y,180-p.y));float hill=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,15,edge));
            h+=hill*(3+Mathf.PerlinNoise(p.x*.05f,p.y*.05f)*5);heights[z,x]=h/data.size.y;
        }
        data.SetHeights(0,0,heights);
        int ar=data.alphamapResolution;var alpha=data.GetAlphamaps(0,0,ar,ar);
        for(int z=0;z<ar;z++)for(int x=0;x<ar;x++)
        {
            float wx=(x+.5f)*180/ar,wz=(z+.5f)*180/ar;float d=Mathf.Max(Mathf.Abs(wx-75)-8,Mathf.Abs(wz-69)-8);
            if(d<2){float w=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,2,d));alpha[z,x,1]=Mathf.Max(alpha[z,x,1],w);alpha[z,x,0]=1-alpha[z,x,1];alpha[z,x,2]=0;}
        }
        data.SetAlphamaps(0,0,alpha);data.SetBaseMapDirty();foreach(var texture in data.alphamapTextures)EditorUtility.SetDirty(texture);
        int dr=data.detailResolution;for(int layer=0;layer<data.detailPrototypes.Length;layer++)
        {var grass=data.GetDetailLayer(0,0,dr,dr,layer);for(int z=0;z<dr;z++)for(int x=0;x<dr;x++)if(Mathf.Abs((x+.5f)*180/dr-75)<11&&Mathf.Abs((z+.5f)*180/dr-69)<11)grass[z,x]=0;data.SetDetailLayer(0,0,layer,grass);}
        var root=new GameObject("Home and World Details");var wood=Mat("WeatheredFence",new Color(.37f,.23f,.12f));var stone=Mat("StoneFooting",new Color(.43f,.46f,.44f));
        var home=Prefab(House+"/Prefab/Smithy.prefab",root.transform,new Vector3(75,1.01f,66),.7f);home.name="Player Home";
        foreach(var mesh in home.GetComponentsInChildren<MeshFilter>()){var shape=mesh.gameObject.AddComponent<MeshCollider>();shape.sharedMesh=mesh.sharedMesh;}
        // The imported house has a closed main door. Spawn under its open work porch.
        game.player.ResetPosition(new Vector3(77.4f,1.10f,69.1f),Quaternion.identity);
        game.pickup.transform.position=new Vector3(77.4f,1.72f,71.2f);
        Box("Axe Stand",root.transform,new Vector3(77.4f,1.32f,71.2f),new Vector3(.45f,.6f,.45f),wood,true);
        for(int i=0;i<4;i++)Box("Porch Path Stone",root.transform,new Vector3(77.4f,1.04f,70.2f+i*1.2f),new Vector3(.9f,.08f,.75f),stone);
        Fence(root.transform,new Vector3(65,1,58),new Vector3(85,1,58),wood);
        Fence(root.transform,new Vector3(65,1,58),new Vector3(65,1,75),wood);
        var pilePath=Crops+"/Prefabs/Standard/Dirt_Pile.prefab";
        foreach(var soil in game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Soil))
        {
            soil.visual.SetActive(false);var pile=Prefab(pilePath,soil.transform,Vector3.zero,.7f);RemoveColliders(pile);soil.visual=pile;
            var pileBounds=pile.GetComponentInChildren<Renderer>().bounds;pile.transform.localScale*=2f/Mathf.Max(pileBounds.size.x,pileBounds.size.z);
            // Decorative plants appear only when hoe cultivation is complete.
            var names=new[]{"Carrot_Plant","Corn_Plant","Pumpkin_Plant","Tomato_Plant"};int index=Array.IndexOf(game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Soil).ToArray(),soil);
            for(int z=0;z<3;z++)for(int x=0;x<3;x++)RemoveColliders(Prefab(Crops+"/Prefabs/Standard/"+names[index%4]+".prefab",soil.finishedVisual.transform,new Vector3(-.6f+x*.6f,.14f,-.6f+z*.6f),.48f));
        }
        var farm=game.zones[2].transform.position;var cropDisplay=new GameObject("Farm Crop Display");cropDisplay.transform.SetParent(root.transform);cropDisplay.transform.position=farm+new Vector3(-8,0,5);
        for(int i=0;i<6;i++){var names=new[]{"Carrot_Plant","Corn_Plant","Pumpkin_Plant","Tomato_Plant","Turnip_Plant","Eggplant_Plant"};for(int row=0;row<3;row++)RemoveColliders(Prefab(Crops+"/Prefabs/Standard/"+names[i]+".prefab",cropDisplay.transform,new Vector3(i%2*2,0,i/2*2+row*.45f),.55f));}
        var fruit=new[]{"Carrot_Fruit","Corn_Fruit","Pumpkin_Fruit","Tomato_Fruit","Turnip_Fruit","Eggplant_Fruit"};
        var table=Prefab("Assets/Samples/HumanCrafting/Human Crafting Animations/Prefabs/Scenario/Human_Table.prefab",root.transform,farm+new Vector3(7,0,3),1);
        RemoveColliders(table);for(int i=0;i<6;i++)RemoveColliders(Prefab(Crops+"/Prefabs/Standard/"+fruit[i]+".prefab",root.transform,farm+new Vector3(6.4f+i*.23f,.85f,3),.6f));
        foreach(int zoneIndex in new[]{2,3,4})
        {
            var p=game.zones[zoneIndex].transform.position;Fence(root.transform,p+new Vector3(-12,0,-6),p+new Vector3(-12,0,16),wood);
            Fence(root.transform,p+new Vector3(-12,0,16),p+new Vector3(12,0,16),wood);
        }
        var jobs=game.trees.ToList();var template=jobs.First(x=>x.kind==ForestWorkTree.WorkKind.Tree);var random=new System.Random(103);int added=0;
        for(int attempt=0;attempt<1500&&added<65;attempt++)
        {
            var p=new Vector2(8+(float)random.NextDouble()*162,10+(float)random.NextDouble()*158);
            if(ForestLandscapeLayout.IsAccessArea(p)||Mathf.Abs(p.x-75)<13&&Mathf.Abs(p.y-69)<14)continue;
            if(jobs.Any(j=>Vector2.Distance(p,new Vector2(j.transform.position.x,j.transform.position.z))<4.6f))continue;
            var tree=UnityEngine.Object.Instantiate(template,root.transform);tree.name="Landscape Tree "+(++added);tree.game=game;tree.transform.position=Ground(terrain,new Vector3(p.x,0,p.y));tree.transform.rotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);jobs.Add(tree);
        }
        foreach(var tree in jobs.Where(x=>x.kind==ForestWorkTree.WorkKind.Tree))tree.transform.position=Ground(terrain,tree.transform.position);
        game.trees=jobs.ToArray();
        foreach(var body in game.player.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x=>x.gameObject.activeInHierarchy))
        {body.shadowCastingMode=ShadowCastingMode.ShadowsOnly;PrefabUtility.RecordPrefabInstancePropertyModifications(body);}
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=65;RenderSettings.fogEndDistance=220;RenderSettings.fogColor=new Color(.65f,.75f,.78f);
        if(RenderSettings.skybox!=null){var sky=UnityEngine.Object.Instantiate(RenderSettings.skybox);sky.name="Warm Forest Sky";if(sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",1.12f);if(sky.HasProperty("_SunSize"))sky.SetFloat("_SunSize",.035f);AssetDatabase.CreateAsset(sky,"Assets/Game/Materials/WarmForestSky.mat");RenderSettings.skybox=sky;}
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.62f,.72f,.83f);RenderSettings.ambientEquatorColor=new Color(.45f,.47f,.42f);RenderSettings.ambientGroundColor=new Color(.25f,.24f,.21f);
        foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(x=>x.type==LightType.Directional))
        {light.transform.rotation=Quaternion.Euler(42,-32,0);light.color=new Color(1,.93f,.82f);light.intensity=1.2f;light.shadowStrength=.72f;light.shadows=LightShadows.Soft;}
        var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;if(pipeline!=null){pipeline.shadowDistance=95;EditorUtility.SetDirty(pipeline);}
        Folder("Assets/Game/Rendering");var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Forest Color and Atmosphere";
        var tone=profile.Add<Tonemapping>();tone.mode.Override(TonemappingMode.Neutral);
        var color=profile.Add<ColorAdjustments>();color.postExposure.Override(.08f);color.contrast.Override(8);color.saturation.Override(3);
        var bloom=profile.Add<Bloom>();bloom.intensity.Override(.12f);bloom.threshold.Override(1.35f);
        var vignette=profile.Add<Vignette>();vignette.intensity.Override(.10f);vignette.smoothness.Override(.65f);
        AssetDatabase.CreateAsset(profile,"Assets/Game/Rendering/ForestAtmosphere.asset");foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
        var volume=root.AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=profile;
        var camera=game.tool.viewCamera.GetUniversalAdditionalCameraData();camera.renderPostProcessing=true;camera.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        PrefabUtility.RecordPrefabInstancePropertyModifications(game.player.transform);PrefabUtility.RecordPrefabInstancePropertyModifications(camera);
        ForestComponentSetup.ConfigureScene(scene);
        EditorUtility.SetDirty(data);terrain.Flush();EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        return "Home at porch; imported crops used; 65 landscape trees; URP materials, warm lighting, SMAA and subtle post effects";
    }
}
