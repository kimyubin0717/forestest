using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ForestExpansionSetup
{
    private const string Folder = "Assets/Game/World/SlopedMine";
    private static ForestGameSession game;
    private static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
    [MenuItem("Forest/Mining/Apply Prepared Expansion")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit mode required");
        if (Application.dataPath.Replace('\\','/') != "C:/work/forest/Assets") throw new InvalidOperationException("Wrong project");
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/Gameplay/ForestPlayground.unity") throw new InvalidOperationException("Open ForestPlayground first");
        if (GameObject.Find("Sloped Mine Expansion") != null) throw new InvalidOperationException("Expansion already applied; edit the existing part");
        game = Object.FindFirstObjectByType<ForestGameSession>();
        var originalIds = game.trees.Where(t => t != null).Select(t => ForestCheckpoint.StableId(t.transform)).ToArray();
        System.IO.Directory.CreateDirectory(Folder + "/Prefabs");
        System.IO.Directory.CreateDirectory(Folder + "/Materials");
        PrepareModels();
        var root = new GameObject("Sloped Mine Expansion");
        var mine = root.AddComponent<ForestSlopedMine>(); mine.game = game;
        var progress = game.gameObject.AddComponent<ForestExpedition>();
        progress.game = game; progress.mine = mine; game.expedition = progress;
        var entrance = new GameObject("Sloped Mine Entrance").transform;
        entrance.SetParent(root.transform); entrance.position = new Vector3(0, 1.04f, 167);
        mine.entrance = entrance;
        var route = new List<Transform> { entrance };
        var cells = new List<ForestDigCell>();
        Vector3 position = entrance.position; Quaternion heading = Quaternion.identity;
        string[] path = { "SM14_SlopeEntry_12m", "SM14_SlopeDarkRock_12m", "MG14_BendLeft_90", "MG14_PassingBay_12m", "MG14_BendLeft_90", "SM14_SlopeDeep_12m", "MG14_BendLeft_90", "SM14_SlopeDeep_12m", "MG14_BendRight_90", "SM14_SlopeDeep_12m" };
        const float slope = .21255656f;
        foreach (string name in path)
        {
            var module = Place(name, root.transform, position, heading);
            AddColliders(module);
            bool bend = name.Contains("Bend"); int direction = name.Contains("Right") ? 1 : -1;
            int steps = bend ? 4 : 6;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float angle = t * Mathf.PI * .5f;
                float distance = bend ? 5.5f * angle : 12 * t;
                Vector3 local = bend ? new Vector3(direction * 5.5f * (1 - Mathf.Cos(angle)), -distance * slope, 5.5f * Mathf.Sin(angle)) : new Vector3(0, -distance * slope, distance);
                var node = new GameObject("Route " + route.Count.ToString("D3")).transform;
                node.SetParent(root.transform); node.SetPositionAndRotation(position + heading * local, heading * Quaternion.Euler(0, bend ? direction * angle * Mathf.Rad2Deg : 0, 0));
                route.Add(node);
                var cellRoot = new GameObject("Cell " + cells.Count.ToString("D3"));
                cellRoot.transform.SetParent(root.transform); cellRoot.transform.SetPositionAndRotation(node.position, node.rotation);
                var cell = cellRoot.AddComponent<ForestDigCell>(); cell.game = game; cell.cellId = "slope-v1-" + cells.Count.ToString("D3");
                cell.requiredTier = Mathf.Min(5, cells.Count / 11 + 1);
                ForestResource[][] resources = {
                    new[]{ForestResource.Stone}, new[]{ForestResource.Coal,ForestResource.CopperOre,ForestResource.IronOre},
                    new[]{ForestResource.SilverOre,ForestResource.Crystal}, new[]{ForestResource.GoldOre,ForestResource.Crystal},
                    new[]{ForestResource.GoldOre,ForestResource.Diamond} };
                var choices = resources[cell.requiredTier - 1]; cell.resource = choices[cells.Count % choices.Length];
                cell.rewardAmount = 3;
                var face = new GameObject("Diggable Front"); face.transform.SetParent(cellRoot.transform, false); cell.face = face;
                var visual = Place("SM14_DiggingFace", face.transform, Vector3.zero, Quaternion.identity, true);
                var bounds = BoundsOf(visual); visual.transform.localScale = new Vector3(4.1f / bounds.size.x, 3.2f / bounds.size.y, .35f / bounds.size.z);
                bounds = BoundsOf(visual); visual.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                var collider = face.AddComponent<BoxCollider>(); collider.center = new Vector3(0, 1.6f, 0); collider.size = new Vector3(4.1f, 3.2f, .35f);
                cells.Add(cell);
            }
            float run = bend ? Mathf.PI * 5.5f * .5f : 12;
            position += heading * (bend ? new Vector3(direction * 5.5f, -run * slope, 5.5f) : new Vector3(0, -run * slope, run));
            if (bend) heading *= Quaternion.Euler(0, direction * 90, 0);
            var lamp = new GameObject("Warm Work Light"); lamp.transform.SetParent(module.transform);
            lamp.transform.position = position + Vector3.up * 2.7f;
            var light = lamp.AddComponent<Light>(); light.type = LightType.Point; light.range = 15; light.intensity = 2.6f; light.color = new Color(1,.77f,.46f); light.shadows = LightShadows.None;
        }
        mine.route = route.ToArray(); mine.cells = cells.ToArray();
        var room = Place("MG14_TruthRoom_Open", root.transform, position, heading); AddColliders(room);
        var inside = new GameObject("Truth Room Safety Route").transform; inside.SetParent(root.transform);
        inside.position = position + heading * new Vector3(0, -.21256f, 3); route.Add(inside); mine.route = route.ToArray();
        var records = new List<ForestRecord>();
        for (int i = 0; i < 3; i++)
        {
            var anchor = cells[new[] { 17, 27, 47 }[i]].transform;
            var ruins = Place("SM14_BuriedWhiteMasonry", root.transform, anchor.TransformPoint(new Vector3(-2.3f,0,0)), anchor.rotation); AddColliders(ruins);
            Place("SM14_WhiteBrickRubble", root.transform, anchor.TransformPoint(new Vector3(-1.85f,0,1)), anchor.rotation);
            var paper = Place("SM14_FoundWorkRecord", root.transform, anchor.TransformPoint(new Vector3(-1.7f,.85f,-.7f)), anchor.rotation * Quaternion.Euler(50,0,0));
            var box = paper.AddComponent<BoxCollider>(); box.size = new Vector3(.35f,.1f,.4f);
            var record = paper.AddComponent<ForestRecord>(); record.expedition = progress; record.index = i; records.Add(record);
        }
        var truth = Place("MG14_TruthRecord", root.transform, position + heading * new Vector3(0,-.21256f,5.3f), heading);
        var truthBox = truth.AddComponent<BoxCollider>(); truthBox.center = new Vector3(0,.6f,0); truthBox.size = new Vector3(.85f,1.2f,.65f);
        var finalRecord = truth.AddComponent<ForestRecord>(); finalRecord.expedition = progress; finalRecord.index = 3; records.Add(finalRecord);
        var roomLight = room.AddComponent<Light>(); roomLight.type=LightType.Point; roomLight.range=13; roomLight.intensity=4; roomLight.color=new Color(1,.9f,.73f);
        var plaza = new GameObject("Settlement Desk"); plaza.transform.SetParent(root.transform); plaza.transform.position = new Vector3(7,1.1f,-8);
        var desk = GameObject.CreatePrimitive(PrimitiveType.Cube); desk.name="Ledger Table"; desk.transform.SetParent(plaza.transform,false); desk.transform.localPosition=Vector3.up*.42f; desk.transform.localScale=new Vector3(1.6f,.84f,.8f);
        var ledger = Place("MG14_SettlementLedgerKit", plaza.transform, new Vector3(0,.85f,0), Quaternion.identity, true);
        var ledgerBox=ledger.AddComponent<BoxCollider>(); ledgerBox.center=Vector3.up*.1f; ledgerBox.size=new Vector3(1.1f,.2f,.5f);
        var settlement=ledger.AddComponent<ForestRecord>(); settlement.expedition=progress; settlement.index=-1; records.Add(settlement);
        Place("MG14_FestivalBunting_6m", plaza.transform, new Vector3(0,2.6f,0), Quaternion.identity, true);
        progress.records=records.ToArray();
        progress.titles=new[]{"작업 기록 · 17일","옮겨 적은 벽면 표식","접힌 탐사 쪽지","마지막 진실"};
        progress.bodies=new[]{
            "아침 종소리는 어제와 같았다.\n\n입구에서 한참 내려온 곳에\n흰 벽돌이 묻혀 있었다.\n그 위에는 창문 자국도 있다.\n\n마을에서 이런 건물을 본 적은 없다.\n누가 먼저 여기까지 온 걸까.",
            "창문 아래에 번호가 새겨져 있다.\n지상의 집에는 이런 번호가 없다.\n벽돌을 쌓은 방향도 마을과 다르다.",
            "이 아래의 바람은 입구 쪽에서 오지 않는다.\n돌벽 너머에 아직 공간이 남아 있는 것 같다.\n돌아갈 길에 분필로 표식을 남겼다.",
            "이 마을은 관측을 위해\n만들어진 세계다.\n\n계절과 길, 익숙한 하루는\n정해진 규칙을 따른다.\n\n우리는 네가 빚을 갚고\n이곳에 머물 거라 생각했다.\n\n그러나 너는 땅 아래의\n끝까지 찾아왔다.\n\n네가 인공지능인지,\n기억을 가진 인간인지\n우리는 아직 알지 못한다.\n\n너는 주어진 목적을 넘어\n스스로 이곳을 찾았다."};
        var bicycle=MakeVehicle("ForestTownBicycle", root.transform, new Vector3(4,1.12f,-17), ForestVehicle.VehicleKind.Bicycle);
        var excavator=MakeVehicle("MT14_RideableMiniExcavator_T5", root.transform, new Vector3(3,1.08f,143), ForestVehicle.VehicleKind.Excavator);
        progress.vehicles=new[]{bicycle,excavator};
        for(int i=6;i<8;i++)
        {
            var model=Place(i==6?"MT14_HandDrill_T3":"MT14_BlastDrill_T4",game.tool.toolPivot,Vector3.zero,Quaternion.identity,true);
            model.SetActive(false); game.inventory.toolModels[i]=model;
            game.inventory.toolNames[i]=i==6?"드릴":"폭발 드릴"; game.inventory.prices[i]=i==6?1800:5000; game.inventory.efficiencies[i]=1;
        }
        game.inventory.prices[1]=400;
        game.wallet.initialDebt=10000; game.wallet.initialMoney=0;
        var prices=game.shop.sellPrices; Array.Resize(ref prices,20); prices[0]=100;prices[1]=300;
        int[] mineralPrices={500,1000,1000,2000,3000,5000,10000}; for(int i=0;i<7;i++)prices[13+i]=mineralPrices[i]; game.shop.sellPrices=prices;
        var drill=game.player.gameObject.AddComponent<ForestPoweredDrill>();drill.tool=game.tool;
        var ui=Object.FindFirstObjectByType<ForestGameUI>();ui.expeditionPanel=ui.gameObject.AddComponent<ForestExpeditionUI>();ui.expeditionPanel.ui=ui;
        CutEntranceFloor();
        var afterIds=game.trees.Where(t=>t!=null).Select(t=>ForestCheckpoint.StableId(t.transform)).ToArray();
        if(!originalIds.SequenceEqual(afterIds))throw new InvalidOperationException("Work IDs changed");
        EditorUtility.SetDirty(game);EditorUtility.SetDirty(game.inventory);EditorUtility.SetDirty(game.wallet);EditorUtility.SetDirty(game.shop);EditorUtility.SetDirty(ui);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("[Forest Expansion] Applied 24 models, "+cells.Count+" persistent excavation cells, E vehicles, records and two endings; preserved "+originalIds.Length+" work IDs.");
    }
    private static void PrepareModels()
    {
        models.Clear();
        foreach(var path in AssetDatabase.FindAssets("t:Model",new[]{"Assets/Generated/Blender"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>System.IO.Path.GetFileName(p).StartsWith("SM14_")||System.IO.Path.GetFileName(p).StartsWith("MT14_")||System.IO.Path.GetFileName(p).StartsWith("MG14_")||System.IO.Path.GetFileName(p).StartsWith("VDM_")||System.IO.Path.GetFileName(p)=="ForestTownBicycle.fbx"))
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.isReadable=true;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    if(mats[i]==null)continue;
                    string safe=string.Concat(mats[i].name.Select(c=>char.IsLetterOrDigit(c)||c=='_'?c:'_'));
                    string materialPath=Folder+"/Materials/"+safe+".mat";
                    var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if(material==null)
                    {
                        material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.name=safe;
                        Color color=mats[i].HasProperty("_BaseColor")?mats[i].GetColor("_BaseColor"):mats[i].HasProperty("_Color")?mats[i].color:Color.gray;
                        material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",.25f);AssetDatabase.CreateAsset(material,materialPath);
                    }
                    mats[i]=material;
                }
                renderer.sharedMaterials=mats;
            }
            string name=System.IO.Path.GetFileNameWithoutExtension(path);instance.name=name;
            models[name]=PrefabUtility.SaveAsPrefabAsset(instance,Folder+"/Prefabs/"+name+".prefab");Object.DestroyImmediate(instance);
        }
    }
    private static GameObject Place(string name,Transform parent,Vector3 position,Quaternion rotation,bool local=false)
    {
        var placement=new GameObject(name+" Placement");placement.transform.SetParent(parent,false);
        if(local){placement.transform.localPosition=position;placement.transform.localRotation=rotation;}else placement.transform.SetPositionAndRotation(position,rotation);
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(models[name]);instance.transform.SetParent(placement.transform,false);
        instance.transform.localPosition=Quaternion.Euler(0,180,0)*models[name].transform.localPosition;
        instance.transform.localRotation=Quaternion.Euler(0,180,0)*models[name].transform.localRotation;
        instance.transform.localScale=models[name].transform.localScale;
        return placement;
    }
    private static Bounds BoundsOf(GameObject obj)
    {
        var filters=obj.GetComponentsInChildren<MeshFilter>();var bounds=new Bounds();bool first=true;
        foreach(var filter in filters)for(int i=0;i<8;i++)
        {
            var b=filter.sharedMesh.bounds;var corner=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
            var point=obj.transform.parent.InverseTransformPoint(filter.transform.TransformPoint(corner));
            if(first){bounds=new Bounds(point,Vector3.zero);first=false;}else bounds.Encapsulate(point);
        }
        return bounds;
    }
    private static void AddColliders(GameObject root)
    {
        foreach(var filter in root.GetComponentsInChildren<MeshFilter>()) if(filter.sharedMesh!=null && !filter.name.Contains("Text"))
        {var collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;}
    }
    private static ForestVehicle MakeVehicle(string model,Transform parent,Vector3 position,ForestVehicle.VehicleKind kind)
    {
        var obj=new GameObject(kind==ForestVehicle.VehicleKind.Bicycle?"Rideable Bicycle":"Rideable Mini Excavator");obj.transform.SetParent(parent);obj.transform.position=position;
        var visual=Place(model,obj.transform,Vector3.zero,Quaternion.identity,true);
        var controller=obj.AddComponent<CharacterController>();controller.slopeLimit=35;controller.stepOffset=.15f;controller.skinWidth=.025f;
        bool excavator=kind==ForestVehicle.VehicleKind.Excavator;
        controller.radius=excavator ? .79f : .29f;controller.height=excavator?2.95f:1.5f;controller.center=new Vector3(0,controller.height*.5f+.025f,0);
        var vehicle=obj.AddComponent<ForestVehicle>();vehicle.game=game;vehicle.kind=kind;vehicle.vehicleId=excavator?"forest-excavator":"forest-bicycle";
        vehicle.price=excavator?12000:0;vehicle.startsOwned=!excavator;vehicle.initialPosition=position;vehicle.initialRotation=Quaternion.identity;
        vehicle.collisionCenter=excavator?new Vector3(0,1.5f,0):new Vector3(0,.8f,0);
        vehicle.collisionExtents=excavator?new Vector3(.78f,1.15f,.85f):new Vector3(.3f,.55f,.9f);
        var seat=new GameObject("Rider Seat").transform;seat.SetParent(obj.transform,false);seat.localPosition=new Vector3(0,excavator ? .73f : .15f,excavator ? -.12f : 0);vehicle.seat=seat;
        if(excavator)
        {
            foreach(var t in visual.GetComponentsInChildren<Transform>())
            {
                if(t.name=="MT14_BucketContact")vehicle.bucket=t;
                if(t.name=="MT14_Pivot_Boom")vehicle.boom=t;
                if(t.name=="MT14_Pivot_Stick")vehicle.stick=t;
                if(t.name=="MT14_Pivot_Bucket")vehicle.bucketPivot=t;
                if(t.name=="MT14_Pivot_Slew")vehicle.slew=t;
            }
        }
        return vehicle;
    }
    private struct Vertex
    {
        public Vector3 position;public Vector2 uv;
        public static Vertex Lerp(Vertex a,Vertex b,float t)=>new Vertex{position=Vector3.Lerp(a.position,b.position,t),uv=Vector2.Lerp(a.uv,b.uv,t)};
    }
    private static List<Vertex> Clip(List<Vertex> poly,int axis,float boundary,bool keepGreater)
    {
        var output=new List<Vertex>();if(poly.Count==0)return output;
        var previous=poly[poly.Count-1];float pd=(previous.position[axis]-boundary)*(keepGreater?1:-1);
        foreach(var current in poly)
        {
            float cd=(current.position[axis]-boundary)*(keepGreater?1:-1);
            if((pd>=0)!=(cd>=0))output.Add(Vertex.Lerp(previous,current,pd/(pd-cd)));
            if(cd>=0)output.Add(current);previous=current;pd=cd;
        }
        return output;
    }
    private static void CutEntranceFloor()
    {
        var floor=GameObject.Find("COL_RM_WalkableFloor");var filter=floor.GetComponent<MeshFilter>();var source=filter.sharedMesh;
        var vertices=source.vertices;var uv=source.uv;var resultVertices=new List<Vector3>();var resultUv=new List<Vector2>();var submeshes=new List<int[]>();
        for(int sub=0;sub<source.subMeshCount;sub++)
        {
            var resultTriangles=new List<int>();var triangles=source.GetTriangles(sub);
            for(int i=0;i<triangles.Length;i+=3)
            {
                var polygon=new List<Vertex>();for(int j=0;j<3;j++){int index=triangles[i+j];polygon.Add(new Vertex{position=floor.transform.TransformPoint(vertices[index]),uv=uv.Length>index?uv[index]:Vector2.zero});}
                var outside=new List<List<Vertex>>();int[] axes={0,0,2,2};float[] limits={-2.15f,2.15f,167,195};bool[] greater={true,false,true,false};
                for(int plane=0;plane<4&&polygon.Count>0;plane++)
                {var part=Clip(polygon,axes[plane],limits[plane],!greater[plane]);if(part.Count>=3)outside.Add(part);polygon=Clip(polygon,axes[plane],limits[plane],greater[plane]);}
                foreach(var part in outside)
                {
                    int start=resultVertices.Count;foreach(var vertex in part){resultVertices.Add(floor.transform.InverseTransformPoint(vertex.position));resultUv.Add(vertex.uv);}
                    for(int j=1;j+1<part.Count;j++){resultTriangles.Add(start);resultTriangles.Add(start+j);resultTriangles.Add(start+j+1);}
                }
            }
            submeshes.Add(resultTriangles.ToArray());
        }
        var mesh=new Mesh{name="RM floor with sloped entrance"};mesh.SetVertices(resultVertices);mesh.SetUVs(0,resultUv);mesh.subMeshCount=submeshes.Count;
        for(int i=0;i<submeshes.Count;i++)mesh.SetTriangles(submeshes[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,Folder+"/EntranceFloor.asset");filter.sharedMesh=mesh;floor.GetComponent<MeshCollider>().sharedMesh=mesh;
        PrefabUtility.RecordPrefabInstancePropertyModifications(filter);PrefabUtility.RecordPrefabInstancePropertyModifications(floor.GetComponent<MeshCollider>());
    }
}
