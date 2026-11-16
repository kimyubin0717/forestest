using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestMedievalDistrictsSetup
{
    const string Source="C:/Users/pkt10/Documents/Codex3D/Models/MedievalDistricts20261103";
    const string Folder="Assets/Game/World/MedievalDistricts";
    static readonly Vector3[] Centers={new Vector3(90,1,90),new Vector3(215,8,235),new Vector3(-70,1,-50),new Vector3(90,1,-65),new Vector3(235,3,-25)};
    static readonly Vector2[][] Routes={
        new[]{new Vector2(-75,78),new Vector2(0,78),new Vector2(90,78)},
        new[]{new Vector2(-75,78),new Vector2(-75,6),new Vector2(-75,-50)},
        new[]{new Vector2(-75,-10),new Vector2(-20,-66),new Vector2(90,-65),new Vector2(165,-45),new Vector2(235,-25)},
        new[]{new Vector2(90,78),new Vector2(125,130),new Vector2(135,175),new Vector2(150,195),new Vector2(215,215),new Vector2(215,241)},
        new[]{new Vector2(-75,148),new Vector2(-35,180),new Vector2(80,190),new Vector2(150,195)}
    };
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static void DirectoryAsset(string path){if(AssetDatabase.IsValidFolder(path))return;int s=path.LastIndexOf('/');DirectoryAsset(path.Substring(0,s));AssetDatabase.CreateFolder(path.Substring(0,s),path.Substring(s+1));}
    static float Segment(Vector2 p,Vector2 a,Vector2 b,out float t){var delta=b-a;t=Mathf.Clamp01(Vector2.Dot(p-a,delta)/delta.sqrMagnitude);return Vector2.Distance(p,a+delta*t);}
    static float NodeHeight(Vector2 p){if(p.x>=200&&p.y>180)return 8;if(p.x>=220&&p.y<50)return 3;if(p.y>150)return p.y<185?3:5;return 1;}
    static bool OnRoad(Vector2 p,float width){foreach(var route in Routes)for(int i=1;i<route.Length;i++){float t;if(Segment(p,route[i-1],route[i],out t)<width)return true;}return false;}
    static string TextureFor(string name){if(name.Contains("Grass")||name=="Meadow")return "leafy_grass";if(name.StartsWith("Roof"))return "roof_tiles";if(name.StartsWith("Wall"))return "white_rough_plaster";if(name.StartsWith("Timber"))return "medieval_wood";if(name.StartsWith("Stone")||name.StartsWith("Rock"))return "medieval_blocks_02";if(name.StartsWith("Road")||name=="Soil")return "brown_mud_leaves_01";return null;}
    static Dictionary<string,Material> ImportMaterials()
    {
        DirectoryAsset(Folder);DirectoryAsset(Folder+"/Materials");DirectoryAsset(Folder+"/Textures");
        foreach(string file in Directory.GetFiles(Source+"/Textures","*.jpg",SearchOption.AllDirectories))
        {
            string destination=Folder+"/Textures/"+Path.GetFileName(file);File.Copy(file,destination,true);
            AssetDatabase.ImportAsset(destination,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(destination);importer.wrapMode=TextureWrapMode.Repeat;importer.anisoLevel=8;importer.maxTextureSize=2048;
            if(file.Contains("_nor_gl")){importer.textureType=TextureImporterType.NormalMap;importer.sRGBTexture=false;}
            if(file.Contains("_rough")){importer.sRGBTexture=false;importer.isReadable=true;}
            importer.SaveAndReimport();
        }
        var result=new Dictionary<string,Material>();
        foreach(string asset in Directory.GetFiles("Assets/Game/World/MapVillage600/Materials","*.mat"))
        {
            var original=AssetDatabase.LoadAssetAtPath<Material>(asset);var material=new Material(original);material.name=original.name;
            string shortName=material.name.Substring(3),texture=TextureFor(shortName);
            if(texture!=null)
            {
                var diffuse=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/"+texture+"_diff.jpg");
                var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/"+texture+"_nor_gl.jpg");
                Require(diffuse!=null&&normal!=null,"Missing PBR maps: "+texture);
                material.SetTexture("_BaseMap",diffuse);material.SetTexture("_BumpMap",normal);material.SetFloat("_BumpScale",.55f);material.EnableKeyword("_NORMALMAP");
                Color tint=Color.Lerp(Color.white,original.GetColor("_BaseColor"),.25f);material.SetColor("_BaseColor",tint);
                if(shortName.Contains("Grass"))material.SetColor("_BaseColor",Color.white);
                var rough=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/"+texture+"_rough.jpg");
                string packedPath=Folder+"/Textures/"+texture+"_smoothness.png";
                if(!File.Exists(packedPath))
                {
                    var pixels=rough.GetPixels32();for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(0,0,0,(byte)(255-pixels[i].r));
                    var packed=new Texture2D(rough.width,rough.height,TextureFormat.RGBA32,false,true);packed.SetPixels32(pixels);packed.Apply();File.WriteAllBytes(packedPath,packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);AssetDatabase.ImportAsset(packedPath);
                    var packedImporter=(TextureImporter)AssetImporter.GetAtPath(packedPath);packedImporter.sRGBTexture=false;packedImporter.SaveAndReimport();
                }
                material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(packedPath));material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Smoothness",.65f);
            }
            if(shortName.Contains("Grass")||shortName=="Meadow"||shortName.StartsWith("Roof"))material.SetFloat("_Cull",0);
            if(shortName=="WindowGlow"){material.SetColor("_BaseColor",new Color(.33f,.26f,.16f));material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(.65f,.28f,.055f)*.35f);}
            string path=Folder+"/Materials/"+material.name+".mat";AssetDatabase.CreateAsset(material,path);result.Add(material.name,material);
        }
        var cobble=new Material(result["MV_Stone"]);cobble.name="MD_Cobblestone";cobble.SetColor("_BaseColor",Color.white);cobble.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/cobblestone_floor_01_diff.jpg"));cobble.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/cobblestone_floor_01_nor_gl.jpg"));AssetDatabase.CreateAsset(cobble,Folder+"/Materials/MD_Cobblestone.mat");result.Add(cobble.name,cobble);
        foreach(string file in new[]{"MedievalWorldDistricts","MedievalWorkKit"})
        {
            string path="Assets/Generated/Blender/"+file+".fbx";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            foreach(var pair in result)if(pair.Key.StartsWith("MV_"))importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),pair.Key),pair.Value);
            importer.SaveAndReimport();
        }
        return result;
    }
    static GameObject Kit(string name,Transform parent,Vector3 position,Dictionary<string,MeshFilter> kit)
    {
        var source=kit["KIT_"+name];var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.position=position;obj.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;obj.AddComponent<MeshRenderer>().sharedMaterials=source.GetComponent<MeshRenderer>().sharedMaterials;return obj;
    }
    static void GradeLegacyGround(Terrain terrain)
    {
        var data=UnityEngine.Object.Instantiate(terrain.terrainData);data.name="Medieval Forest Ground";AssetDatabase.CreateAsset(data,Folder+"/ForestGround.asset");
        int res=data.heightmapResolution;var heights=data.GetHeights(0,0,res,res);
        for(int iz=0;iz<res;iz++)for(int ix=0;ix<res;ix++)
        {
            var p=new Vector2(ix*data.size.x/(res-1),iz*data.size.z/(res-1));float h=heights[iz,ix]*data.size.y;
            foreach(var route in Routes)for(int i=1;i<route.Length;i++){float t;float d=Segment(p,route[i-1],route[i],out t);if(d<10){float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.8f,10,d));h=Mathf.Lerp(h,Mathf.Lerp(NodeHeight(route[i-1]),NodeHeight(route[i]),t),blend);}}
            heights[iz,ix]=h/data.size.y;
        }
        data.SetHeights(0,0,heights);int hr=data.holesResolution;var holes=new bool[hr,hr];for(int z=0;z<hr;z++)for(int x=0;x<hr;x++)holes[z,x]=true;data.SetHoles(0,0,holes);
        string[] names={"leafy_grass","brown_mud_leaves_01","medieval_blocks_02"};var layers=new TerrainLayer[3];
        for(int i=0;i<3;i++){layers[i]=new TerrainLayer();layers[i].diffuseTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/"+names[i]+"_diff.jpg");layers[i].normalMapTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/"+names[i]+"_nor_gl.jpg");layers[i].tileSize=Vector2.one*2;layers[i].normalScale=.45f;AssetDatabase.CreateAsset(layers[i],Folder+"/"+names[i]+".terrainlayer");}data.terrainLayers=layers;
        int ar=data.alphamapResolution;var alpha=new float[ar,ar,3];for(int z=0;z<ar;z++)for(int x=0;x<ar;x++){var p=new Vector2((x+.5f)*180/ar,(z+.5f)*180/ar);float nearest=99;foreach(var route in Routes)for(int i=1;i<route.Length;i++){float t;nearest=Mathf.Min(nearest,Segment(p,route[i-1],route[i],out t));}float road=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.4f,4,nearest));alpha[z,x,0]=1-road;alpha[z,x,1]=road;}data.SetAlphamaps(0,0,alpha);
        terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;terrain.Flush();
    }
    static GameObject Box(string name,Transform parent,Vector3 position,Vector3 scale,Material material)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(parent);obj.transform.position=position;obj.transform.localScale=scale;obj.GetComponent<MeshRenderer>().sharedMaterial=material;return obj;
    }
    static void Sign(Transform parent,ForestGameSession game,Vector3 position,string title,params ForestWorkZone[] zones)
    {
        for(int attempt=0;attempt<12&&OnRoad(new Vector2(position.x,position.z),4.8f);attempt++)position+=Vector3.back*2;
        if(position.x>=0&&position.x<=180&&position.z>=0&&position.z<=180)position.y=Terrain.activeTerrain.SampleHeight(position)+Terrain.activeTerrain.transform.position.y;
        var root=new GameObject(title);root.transform.SetParent(parent);root.transform.position=position;
        var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Materials/MV_Timber.mat");Box("Sign post",root.transform,position+Vector3.up*1.4f,new Vector3(.18f,2.8f,.18f),material);
        var sign=root.AddComponent<ForestDirectionSign>();sign.game=game;sign.readingTitle=title;sign.textMaterialTemplate=ForestDirectionSignSetup.TextMaterial();sign.routes=new ForestDirectionSign.Route[zones.Length];sign.labels=new TextMesh[zones.Length];
        for(int i=0;i<zones.Length;i++)
        {
            var zone=zones[i];sign.routes[i]=new ForestDirectionSign.Route{destination=zone.displayName,purpose=zone.toolHint,destinationPosition=zone.transform.position,nextWaypoint=zone.transform.position,routeDistance=Vector3.Distance(position,zone.transform.position),color=zone.color};
            var obj=new GameObject("District label "+i);obj.transform.SetParent(root.transform,false);obj.transform.localPosition=new Vector3(0,2.7f-i*.48f,-.16f);var text=obj.AddComponent<TextMesh>();text.text=zone.displayName;text.characterSize=.055f;text.fontSize=72;text.anchor=TextAnchor.MiddleCenter;sign.labels[i]=text;
        }
        EditorUtility.SetDirty(sign);
    }
    [MenuItem("Forest/Medieval Districts/Apply Village and Tool Districts")]
    public static string Apply()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();Require(!Application.isPlaying&&scene.path=="Assets/Scenes/Gameplay/ForestPlayground.unity","Open gameplay scene in edit mode");Require(GameObject.Find("Medieval World and Districts")==null,"Districts are already applied");
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();Require(game!=null&&game.trees.Length==272,"Expected the original 272 connected work objects");
        EditorSceneManager.SaveScene(scene);File.Copy(scene.path,Source+"/ForestPlayground.before-districts.unity",false);
        if(File.Exists(game.checkpoint.SavePath))File.Copy(game.checkpoint.SavePath,Source+"/checkpoint-before-districts.json",true);
        if(File.Exists(game.checkpoint.SavePath+".bak"))File.Copy(game.checkpoint.SavePath+".bak",Source+"/checkpoint-before-districts.bak.json",true);
        var materials=ImportMaterials();
        var world=new GameObject("Medieval World and Districts");Undo.RegisterCreatedObjectUndo(world,"Build medieval districts");
        var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Blender/MedievalWorldDistricts.fbx"));model.transform.SetParent(world.transform,false);
        foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
        {
            filter.gameObject.isStatic=true;if(filter.name.StartsWith("COL_")){var collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;}
            if(filter.name=="COL_CobbledSquare"){var renderer=filter.GetComponent<MeshRenderer>();renderer.sharedMaterials=renderer.sharedMaterials.Select(x=>materials["MD_Cobblestone"]).ToArray();}
        }
        PrefabUtility.SaveAsPrefabAssetAndConnect(world,Folder+"/MedievalWorld.prefab",InteractionMode.AutomatedAction);
        var layout=new GameObject("District Gameplay Layout");
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Blender/MedievalWorkKit.fbx").GetComponentsInChildren<MeshFilter>(true).ToDictionary(x=>x.name);
        var terrain=Terrain.activeTerrain;GradeLegacyGround(terrain);
        var forestry=GameObject.Find("Interactive Forest").transform;var random=new System.Random(174);var placed=new List<Vector2>();
        foreach(var tree in game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Tree))
        {
            tree.transform.SetParent(forestry,true);Vector2 p=Vector2.zero;bool found=false;
            for(int attempt=0;attempt<5000;attempt++){p=new Vector2(12+(float)random.NextDouble()*156,12+(float)random.NextDouble()*156);if(!OnRoad(p,7)&&placed.All(q=>Vector2.Distance(p,q)>5)){found=true;break;}}
            Require(found,"Not enough open forest planting space");placed.Add(p);tree.transform.position=new Vector3(p.x,terrain.SampleHeight(new Vector3(p.x,0,p.y))+terrain.transform.position.y,p.y);
        }
        foreach(string name in new[]{"Home and World Details","Organized Landscape Layout","Readable Junction Signs","Map and Village 600m"}){var old=GameObject.Find(name);if(old!=null)Undo.DestroyObjectImmediate(old);}
        var pit=game.zones[1].transform.Find("Mining Pit");if(pit!=null)Undo.DestroyObjectImmediate(pit.gameObject);
        var oldFoundation=GameObject.Find("Prepared House Foundation");if(oldFoundation!=null)Undo.DestroyObjectImmediate(oldFoundation);
        string[] hints={"1 도끼 · 6 개량 도끼 / 나무 줄기에 접촉","5 삽으로 입구 정리 → 2 곡괭이로 광석 채굴","5 삽으로 밭 준비 → 3 괭이로 경작·수확","5 삽으로 기초 정리 → 4 망치로 건축","5 삽 / 흙더미와 굴착 작업"};
        for(int i=0;i<5;i++){game.zones[i].transform.position=Centers[i];game.zones[i].radius=i==0?112:i==2?65:48;game.zones[i].toolHint=hints[i];EditorUtility.SetDirty(game.zones[i]);}
        return Finish();
    }
    public static string Finish()
    {
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();var scene=game.gameObject.scene;
        var world=GameObject.Find("Medieval World and Districts");var layout=GameObject.Find("District Gameplay Layout");var terrain=Terrain.activeTerrain;
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Blender/MedievalWorkKit.fbx").GetComponentsInChildren<MeshFilter>(true).ToDictionary(x=>x.name);
        var ores=game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Ore).ToArray();var benches=game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Carpentry).ToArray();
        var buildPreparation=game.trees.FirstOrDefault(x=>x.preparationOnly&&x.name.Contains("Workshop"));
        var minePreparation=game.trees.FirstOrDefault(x=>x.preparationOnly&&x!=buildPreparation);
        Require(minePreparation!=null&&buildPreparation!=null,"Preparation references missing");
        for(int i=0;i<ores.Length;i++){ores[i].transform.position=new Vector3(211+i%3*4,8,252+i/3*12);ores[i].prerequisite=minePreparation;}
        minePreparation.transform.position=new Vector3(215,8,240);minePreparation.transform.localScale=Vector3.one*2;minePreparation.preparationName="광산 입구 흙 정리";
        var blocker=Kit("MineBlocker",layout.transform,new Vector3(215,8,244),kit);var blockerCollider=blocker.AddComponent<BoxCollider>();blockerCollider.center=Vector3.up*1.8f;blockerCollider.size=new Vector3(10,3.6f,1.2f);var cover=minePreparation.GetComponent<ForestPreparationCover>();if(cover==null)cover=minePreparation.gameObject.AddComponent<ForestPreparationCover>();cover.preparation=minePreparation;cover.cover=blocker;
        int soil=0,crop=0;foreach(var work in game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Soil))
        {
            if(work.GetComponent<ForestCropWork>()!=null){work.transform.position=new Vector3(-58+crop%12*3,1,-80+crop/12*5.5f);crop++;}
            else{work.transform.position=new Vector3(-113+soil%2*25,1,-72+soil/2*34);work.transform.localScale=Vector3.one*3;soil++;}
        }
        RepairFields();
        var cropDisplay=game.zones[2].transform.Find("Farm Crop Display");if(cropDisplay!=null)cropDisplay.gameObject.SetActive(cropDisplay.GetComponentsInChildren<ForestWorkTree>(true).Length>0);
        buildPreparation.transform.position=new Vector3(90,1,-82);buildPreparation.transform.localScale=Vector3.one*2.5f;buildPreparation.preparationName="건축장 기초 평탄화";
        var foundation=Kit("Foundation",layout.transform,new Vector3(90,1,-65),kit);foundation.AddComponent<MeshCollider>().sharedMesh=foundation.GetComponent<MeshFilter>().sharedMesh;foundation.SetActive(false);
        for(int i=0;i<benches.Length;i++)
        {
            var work=benches[i];work.transform.position=new Vector3(82+i%2*16,1.17f,-70+i/2*13);work.prerequisite=buildPreparation;
            if(work.visual!=null)work.visual.SetActive(false);work.visual=Kit("ScaffoldTarget",work.transform,work.transform.position,kit);
            work.finishedVisual=Kit("FinishedWall",work.transform,work.transform.position,kit);work.finishedVisual.AddComponent<MeshCollider>().sharedMesh=work.finishedVisual.GetComponent<MeshFilter>().sharedMesh;work.finishedVisual.SetActive(false);
            var box=work.workCollider as BoxCollider;Require(box!=null,"Construction target needs box collider");box.center=Vector3.up*.9f;box.size=new Vector3(2.2f,1.8f,.4f);work.requiredHits=20;
        }
        buildPreparation.unlockObjects=new[]{foundation}.Concat(benches.Select(x=>x.gameObject)).ToArray();
        int mound=0;foreach(var work in game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Digging&&!x.preparationOnly)){work.transform.position=new Vector3(222+mound%2*24,3,-44+mound/2*32);work.transform.localScale=new Vector3(2.5f,1.4f,2.5f);mound++;}
        var village=new GameObject("마을 · 주거와 거래");village.transform.SetParent(layout.transform);village.transform.position=new Vector3(-75,1,78);var villageZone=village.AddComponent<ForestWorkZone>();villageZone.displayName="마을";villageZone.toolHint="E · 잡화점 거래 / 마을회관 대화·저장";villageZone.radius=72;villageZone.color=new Color(.85f,.73f,.52f);game.zones=game.zones.Concat(new[]{villageZone}).ToArray();
        var merchant=UnityEngine.Object.FindFirstObjectByType<ForestMerchant>();merchant.transform.position=new Vector3(-43,1,93);merchant.merchantName="잡화점 · 도구와 수확물 거래";
        var npcs=UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None);Require(npcs.Length==2,"Expected two existing checkpoint NPCs");
        for(int i=0;i<npcs.Length;i++){var npc=npcs[i];npc.transform.position=i==0?new Vector3(-79,1,98):new Vector3(205,8,226);npc.respawnPoint.position=i==0?new Vector3(-79,1.1f,95):new Vector3(205,8.1f,223);npc.respawnPoint.rotation=Quaternion.LookRotation(npc.transform.position-npc.respawnPoint.position);npc.lines=new[]{i==0?"마을에 오신 것을 환영해요. 잡화점에서 도구를 사고 수확물을 팔 수 있어요.":"삽으로 입구의 흙을 정리한 뒤 광산으로 들어가 곡괭이로 광석을 캐세요.","농경지는 남쪽, 건축장은 남동쪽, 광산은 북동쪽입니다. 길목 표지판에서 도구와 방향을 확인하세요.","이곳에서 진행을 저장할 수 있어요. 구역이 바뀌었으니 새 체크포인트를 저장하세요."};}
        for(int i=0;i<5;i++){var pos=Centers[i]+new Vector3(-8,0,-12);if(i==0)pos.y=terrain.SampleHeight(pos)+terrain.transform.position.y;Sign(layout.transform,game,pos,game.zones[i].displayName+" 안내",game.zones[i],villageZone);}
        Sign(layout.transform,game,new Vector3(-65,1,64),"마을과 작업 구역",game.zones[0],game.zones[1],game.zones[2]);Sign(layout.transform,game,new Vector3(-64,1,4),"남쪽 작업 구역",game.zones[2],game.zones[3],game.zones[4]);
        for(int i=0;i<4;i++){var obj=new GameObject("Mine lantern "+i);obj.transform.SetParent(layout.transform);obj.transform.position=new Vector3(210.8f,10.5f,246+i*9);var light=obj.AddComponent<Light>();light.type=LightType.Point;light.range=13;light.color=new Color(1,.64f,.3f);light.intensity=1.8f;light.shadows=LightShadows.None;}
        game.player.ResetPosition(new Vector3(-75,1.12f,62),Quaternion.identity);game.pickup.transform.position=new Vector3(-73.5f,1.55f,65.5f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(game.player.transform);PrefabUtility.RecordPrefabInstancePropertyModifications(game.pickup.transform);
        foreach(var work in game.trees){work.enabled=true;work.gameObject.SetActive(true);EditorUtility.SetDirty(work);EditorUtility.SetDirty(work.transform);}
        minePreparation.GetComponent<ForestPreparationCover>().enabled=true;minePreparation.ResetWork();buildPreparation.ResetWork();
        EditorUtility.SetDirty(game);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=world;SceneView.lastActiveSceneView?.Frame(new Bounds(new Vector3(-75,5,78),new Vector3(150,50,150)),false);
        return "Applied medieval village, old village removed, 6 districts; 180 trees, 6 ores, 4 staged plots, 72 crops, 4 construction targets, 4 excavation mounds; 272 work references retained. "+ForestComponentSetup.ValidateScene(scene);
    }
    public static void RepairFields()
    {
        Require(!Application.isPlaying,"Repair fields in edit mode");
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
        foreach(var work in game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Soil&&x.GetComponent<ForestCropWork>()==null))
        {
            work.needsShovelPreparation=true;work.preparationOnly=false;work.preparationName="밭 파내기·평탄화";
            if(work.preparedVisual==null)
            {
                var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name="Prepared Field Surface";obj.transform.SetParent(work.transform,false);obj.transform.localPosition=Vector3.up*.08f;obj.transform.localScale=new Vector3(2,.16f,2);obj.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Materials/MV_Soil.mat");Undo.DestroyObjectImmediate(obj.GetComponent<Collider>());work.preparedVisual=obj;
            }
            work.ResetWork();EditorUtility.SetDirty(work);
        }
    }
}
