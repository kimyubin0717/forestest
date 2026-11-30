var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if(UnityEngine.Application.isPlaying||scene.path!="Assets/Scenes/Gameplay/ForestPlayground.unity")throw new System.Exception("Open forest gameplay in Edit mode.");
if(UnityEngine.GameObject.Find("Seasonal Farm Layout")!=null)throw new System.Exception("Farm layout already exists; edit that part instead of duplicating it.");
var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();var crops=new System.Collections.Generic.List<ForestWorkTree>();foreach(var w in game.trees)if(w.GetComponent<ForestCropWork>()!=null)crops.Add(w);
if(crops.Count!=72)throw new System.Exception("Expected 72 original harvest targets.");
var ids=Newtonsoft.Json.JsonConvert.DeserializeObject<string[]>(System.IO.File.ReadAllText("C:/Users/pkt10/Documents/Codex3D/Models/Crops/original-work-ids.json"));
for(int i=0;i<ids.Length;i++)if(ids[i]!=ForestCheckpoint.StableId(game.trees[i].transform))throw new System.Exception("Work identity changed before placement.");
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
var backup="C:/Users/pkt10/Documents/Codex3D/Models/Crops/Backups";System.IO.Directory.CreateDirectory(backup);System.IO.File.Copy(scene.path,backup+"/ForestPlayground.before-seasonal-farm.unity",false);
System.Action<string> folder=null;folder=path=>{if(UnityEditor.AssetDatabase.IsValidFolder(path))return;int cut=path.LastIndexOf('/');folder(path.Substring(0,cut));UnityEditor.AssetDatabase.CreateFolder(path.Substring(0,cut),path.Substring(cut+1));};
string target="Assets/Game/World/SeasonalFarm";folder(target+"/Materials");folder(target+"/Prefabs");folder(target+"/Terrain");
var shader=UnityEngine.Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new System.Exception("URP shader missing.");
var materials=new System.Collections.Generic.Dictionary<string,UnityEngine.Material>();var prefabs=new System.Collections.Generic.Dictionary<string,UnityEngine.GameObject>();
string[] keys={"Potato","Strawberry","Corn","Tomato","Wheat","Carrot","Cabbage"};
ForestResource[] items={ForestResource.Potato,ForestResource.Strawberry,ForestResource.Corn,ForestResource.Tomato,ForestResource.Wheat,ForestResource.Carrot,ForestResource.Cabbage};
ForestCropSeason[] seasons={ForestCropSeason.Spring,ForestCropSeason.Spring,ForestCropSeason.Summer|ForestCropSeason.Autumn,ForestCropSeason.Summer,ForestCropSeason.Summer|ForestCropSeason.Autumn,ForestCropSeason.Spring|ForestCropSeason.Autumn,ForestCropSeason.Autumn|ForestCropSeason.Winter};
for(int k=0;k<keys.Length;k++){
 string key=keys[k],path="Assets/Generated/Blender/FC_"+key+".fbx";UnityEditor.AssetDatabase.ImportAsset(path,UnityEditor.ImportAssetOptions.ForceSynchronousImport);
 var importer=UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.ModelImporter;importer.importAnimation=false;importer.materialImportMode=UnityEditor.ModelImporterMaterialImportMode.ImportStandard;importer.SaveAndReimport();
 var model=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
 foreach(var r in model.GetComponentsInChildren<UnityEngine.Renderer>(true))foreach(var original in r.sharedMaterials){
  if(original==null||materials.ContainsKey(original.name))continue;
  var mat=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(target+"/Materials/"+original.name+".mat");
  if(mat==null){mat=new UnityEngine.Material(shader);mat.name=original.name;mat.color=original.color;mat.SetFloat("_Smoothness",.12f);mat.SetFloat("_Cull",0);mat.enableInstancing=true;UnityEditor.AssetDatabase.CreateAsset(mat,target+"/Materials/"+mat.name+".mat");}materials.Add(original.name,mat);
 }
 foreach(var pair in materials)importer.AddRemap(new UnityEditor.AssetImporter.SourceAssetIdentifier(typeof(UnityEngine.Material),pair.Key),pair.Value);importer.SaveAndReimport();model=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
 var patch=new UnityEngine.GameObject(key+"_Patch");
 try{
  var plant=patch.AddComponent<ForestCropPlant>();plant.item=items[k];plant.harvestSeasons=seasons[k];
  for(int row=0;row<5;row++)for(int column=0;column<5;column++){
   var visual=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(model);visual.name=key+" "+row+" "+column;visual.transform.SetParent(patch.transform,false);
   visual.transform.localPosition=new UnityEngine.Vector3((column-2)*1.25f,key=="Carrot"?.16f:0,(row-2)*1.25f);
   visual.transform.localRotation=UnityEngine.Quaternion.Euler(0,180,0)*visual.transform.localRotation;visual.transform.localScale*=key=="Corn"||key=="Wheat"?1.45f:1.8f;
  }
  foreach(var tr in patch.GetComponentsInChildren<UnityEngine.Transform>(true))tr.gameObject.isStatic=true;
  prefabs.Add(key,UnityEditor.PrefabUtility.SaveAsPrefabAsset(patch,target+"/Prefabs/"+key+".prefab"));
 }finally{UnityEngine.Object.DestroyImmediate(patch);}
}
// Flatten only the four terrain chunks touched by the moved farm, with a soft transition at its perimeter.
foreach(string chunk in new[]{"COL_SpringTerrain_3_2","COL_SpringTerrain_3_3","COL_SpringTerrain_4_2","COL_SpringTerrain_4_3"}){
 var obj=UnityEngine.GameObject.Find(chunk);var filter=obj.GetComponent<UnityEngine.MeshFilter>();var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);mesh.name="Farm_"+chunk;
 var vertices=mesh.vertices;
 for(int i=0;i<vertices.Length;i++){
  var p=filter.transform.TransformPoint(vertices[i]);float dx=UnityEngine.Mathf.Max(68-p.x,p.x-142,0),dz=UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(p.z)-64,0);float weight=1-UnityEngine.Mathf.Clamp01(UnityEngine.Mathf.Sqrt(dx*dx+dz*dz)/12);
  p.y=UnityEngine.Mathf.Lerp(p.y,1,weight);vertices[i]=filter.transform.InverseTransformPoint(p);
 }
 mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();UnityEditor.AssetDatabase.CreateAsset(mesh,target+"/Terrain/"+mesh.name+".asset");
 UnityEditor.Undo.RecordObject(filter,"Move farm ground");filter.sharedMesh=mesh;var collider=obj.GetComponent<UnityEngine.MeshCollider>();UnityEditor.Undo.RecordObject(collider,"Move farm ground collision");collider.sharedMesh=mesh;UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(filter);UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
}
var fence=UnityEngine.GameObject.Find("COL_FarmFence");var fenceFilter=fence.GetComponent<UnityEngine.MeshFilter>();var fenceMesh=UnityEngine.Object.Instantiate(fenceFilter.sharedMesh);var oldBounds=fence.GetComponent<UnityEngine.Renderer>().bounds;var fenceVertices=fenceMesh.vertices;
for(int i=0;i<fenceVertices.Length;i++){var p=fence.transform.TransformPoint(fenceVertices[i]);p.x=105+(p.x-oldBounds.center.x)*(74/oldBounds.size.x);p.z=(p.z-oldBounds.center.z)*(128/oldBounds.size.z);fenceVertices[i]=fence.transform.InverseTransformPoint(p);}
fenceMesh.vertices=fenceVertices;fenceMesh.RecalculateNormals();fenceMesh.RecalculateBounds();fenceMesh.name="NearVillageFarmFence";UnityEditor.AssetDatabase.CreateAsset(fenceMesh,target+"/NearVillageFarmFence.asset");fenceFilter.sharedMesh=fenceMesh;fence.GetComponent<UnityEngine.MeshCollider>().sharedMesh=fenceMesh;UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(fenceFilter);UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(fence.GetComponent<UnityEngine.MeshCollider>());
var world=UnityEngine.GameObject.Find("Spring Village and Three Districts");foreach(var r in world.GetComponentsInChildren<UnityEngine.Renderer>(true))if(r.name=="VIS_EastFarmBeds"){UnityEditor.Undo.RecordObject(r,"Replace old farm beds");r.enabled=false;UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
var zone=crops[0].transform.parent;UnityEditor.Undo.RecordObject(zone,"Move farm closer");zone.position=new UnityEngine.Vector3(105,1,0);
var soil=new UnityEngine.Material(shader);soil.name="FarmSoil";soil.color=new UnityEngine.Color(.24f,.115f,.045f);soil.SetFloat("_Smoothness",.04f);soil.enableInstancing=true;UnityEditor.AssetDatabase.CreateAsset(soil,target+"/Materials/FarmSoil.mat");
var wood=new UnityEngine.Material(shader);wood.name="FarmSignWood";wood.color=new UnityEngine.Color(.28f,.15f,.055f);UnityEditor.AssetDatabase.CreateAsset(wood,target+"/Materials/FarmSignWood.mat");
var root=new UnityEngine.GameObject("Seasonal Farm Layout");UnityEditor.Undo.RegisterCreatedObjectUndo(root,"Larger seasonal farm");
var font=UnityEngine.Resources.Load<UnityEngine.Font>("Fonts/NanumGothic-Regular");font.RequestCharactersInTexture("감자 딸기 옥수수 토마토 밀 당근 양배추 봄 여름 가을 겨울",64);
string[] plotKeys={"Potato","Strawberry","Corn","Tomato","Wheat","Carrot","Cabbage","Cabbage"};
var report=new System.Text.StringBuilder();
for(int plot=0;plot<8;plot++){
 string key=plotKeys[plot];float x=plot%2==0?86:124,z=-45+(plot/2)*30;
 var cell=new UnityEngine.GameObject("Plot "+plot.ToString("00")+" - "+key);cell.transform.SetParent(root.transform,false);cell.transform.position=new UnityEngine.Vector3(x,1,z);
 var ground=UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);ground.name="28m x 24m cultivated soil";ground.transform.SetParent(cell.transform,false);ground.transform.localPosition=new UnityEngine.Vector3(0,.005f,0);ground.transform.localScale=new UnityEngine.Vector3(28,.07f,24);ground.GetComponent<UnityEngine.Renderer>().sharedMaterial=soil;ground.GetComponent<UnityEngine.Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;UnityEngine.Object.DestroyImmediate(ground.GetComponent<UnityEngine.Collider>());ground.isStatic=true;
 for(int n=0;n<9;n++){
  var work=crops[plot*9+n];UnityEditor.Undo.RecordObject(work.transform,"Organize crop plots");work.transform.position=new UnityEngine.Vector3(x+(n%3-1)*8.5f,1.045f,z+(n/3-1)*7);work.transform.rotation=UnityEngine.Quaternion.identity;work.transform.localScale=UnityEngine.Vector3.one;
  var previous=work.visual;var visual=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefabs[key]);visual.name="Seasonal crop - "+key;visual.transform.SetParent(work.transform,false);work.visual=visual;
  if(previous!=null)UnityEngine.Object.DestroyImmediate(previous);
  if(work.preparedVisual!=null){UnityEngine.Object.DestroyImmediate(work.preparedVisual);work.preparedVisual=null;}if(work.finishedVisual!=null){UnityEngine.Object.DestroyImmediate(work.finishedVisual);work.finishedVisual=null;}
  work.needsShovelPreparation=false;work.preparationOnly=false;work.prerequisite=null;work.requiredHits=3;work.reward=0;work.unlockObjects=new UnityEngine.GameObject[0];
  var behaviour=work.GetComponent<ForestCropWork>();behaviour.plant=visual.GetComponent<ForestCropPlant>();work.behaviour=behaviour;
  var yield=work.GetComponent<ForestResourceYield>();yield.item=behaviour.plant.item;yield.amount=3;yield.directToInventory=true;yield.dropPrefab=null;
  var box=work.workCollider as UnityEngine.BoxCollider;if(box==null)throw new System.Exception("Expected existing box collider.");box.center=new UnityEngine.Vector3(0,.65f,0);box.size=new UnityEngine.Vector3(6,.9f,6);box.isTrigger=false;
  UnityEditor.EditorUtility.SetDirty(work);UnityEditor.EditorUtility.SetDirty(behaviour);UnityEditor.EditorUtility.SetDirty(yield);UnityEditor.EditorUtility.SetDirty(box);UnityEditor.EditorUtility.SetDirty(work.transform);
 }
 var data=prefabs[key].GetComponent<ForestCropPlant>();var sign=new UnityEngine.GameObject("Crop and harvest season sign");sign.transform.SetParent(cell.transform,false);sign.transform.localPosition=new UnityEngine.Vector3(-15.3f,0,0);
 var board=UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);board.name="Wood sign";board.transform.SetParent(sign.transform,false);board.transform.localPosition=new UnityEngine.Vector3(0,2.1f,0);board.transform.localScale=new UnityEngine.Vector3(.14f,1.5f,5.8f);board.GetComponent<UnityEngine.Renderer>().sharedMaterial=wood;UnityEngine.Object.DestroyImmediate(board.GetComponent<UnityEngine.Collider>());
 var post=UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);post.name="Sign post";post.transform.SetParent(sign.transform,false);post.transform.localPosition=new UnityEngine.Vector3(0,1,0);post.transform.localScale=new UnityEngine.Vector3(.18f,2,.18f);post.GetComponent<UnityEngine.Renderer>().sharedMaterial=wood;UnityEngine.Object.DestroyImmediate(post.GetComponent<UnityEngine.Collider>());
 var label=new UnityEngine.GameObject("Label");label.transform.SetParent(sign.transform,false);label.transform.localPosition=new UnityEngine.Vector3(-.085f,2.1f,0);label.transform.localRotation=UnityEngine.Quaternion.Euler(0,90,0);var text=label.AddComponent<UnityEngine.TextMesh>();text.font=font;text.fontSize=64;text.characterSize=.18f;text.anchor=UnityEngine.TextAnchor.MiddleCenter;text.alignment=UnityEngine.TextAlignment.Center;text.text=ForestResourceInventory.Name(data.item)+"\n"+data.SeasonLabel;text.color=new UnityEngine.Color(1,.94f,.73f);label.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial=font.material;
 report.AppendLine("Plot "+plot+": "+key+" / "+data.SeasonLabel+" / 9 patches / 28 x 24m / center "+x+","+z);
}
var prices=new int[ForestMarket.ItemCount];for(int i=0;i<prices.Length;i++)prices[i]=i<game.shop.sellPrices.Length?game.shop.sellPrices[i]:(i==(int)ForestResource.Strawberry?30:i==(int)ForestResource.Cabbage?25:20);game.shop.sellPrices=prices;UnityEditor.EditorUtility.SetDirty(game.shop);
for(int i=0;i<ids.Length;i++)if(ids[i]!=ForestCheckpoint.StableId(game.trees[i].transform))throw new System.Exception("Work identities changed during farm placement.");
UnityEngine.Physics.SyncTransforms();UnityEditor.AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
System.IO.File.WriteAllText("C:/Users/pkt10/Documents/Codex3D/Models/Crops/farm-layout.txt",report.ToString());
System.IO.File.WriteAllText(target+"/README.md",report+"\n수정: 작물 모델과 수확 계절은 Prefabs, 밭 표시는 씬 Seasonal Farm Layout입니다. 기존 72개 수확 대상은 저장 ID 보존을 위해 동쪽 농장 아래의 기존 이름과 순서를 유지했습니다.\n봄: 감자·당근·딸기 / 여름: 밀·옥수수·토마토 / 가을: 밀·옥수수·당근·양배추 / 겨울: 양배추.\n비제철 작물은 숨기고 수확을 거부합니다. 수확물은 가방으로 들어가고, 공간이 부족하면 수확하지 않습니다.\n");UnityEditor.AssetDatabase.ImportAsset(target+"/README.md");UnityEditor.Selection.activeGameObject=root;
return report+"Farm moved from center X150 to X105. All 272 original work IDs retained. Scene saved.";
