var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if(UnityEngine.Application.isPlaying||scene.path!="Assets/Scenes/Gameplay/ForestPlayground.unity")throw new System.Exception("Open the forest gameplay scene in Edit mode.");
if(UnityEngine.GameObject.Find("Village Decor")!=null)throw new System.Exception("Village Decor already exists. Edit that group instead of adding it twice.");
var oldRoots=scene.GetRootGameObjects();
int npcCount=UnityEngine.Object.FindObjectsByType<ForestNpc>(UnityEngine.FindObjectsSortMode.None).Length;
int workCount=UnityEngine.Object.FindObjectsByType<ForestWorkTree>(UnityEngine.FindObjectsSortMode.None).Length;
var terrain=new System.Collections.Generic.List<UnityEngine.Collider>();
foreach(var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Collider>(UnityEngine.FindObjectsSortMode.None))if(c.name.StartsWith("COL_SpringTerrain_"))terrain.Add(c);
if(terrain.Count!=36)throw new System.Exception("Expected the existing terrain colliders.");
System.Func<float,float,float> height=(x,z)=>{float best=float.NegativeInfinity;var ray=new UnityEngine.Ray(new UnityEngine.Vector3(x,120,z),UnityEngine.Vector3.down);foreach(var c in terrain){UnityEngine.RaycastHit hit;if(c.Raycast(ray,out hit,240)&&hit.point.y>best)best=hit.point.y;}if(float.IsInfinity(best))throw new System.Exception("No terrain at "+x+","+z);return best;};
System.Action<string> folder=null;folder=path=>{if(UnityEditor.AssetDatabase.IsValidFolder(path))return;int split=path.LastIndexOf('/');folder(path.Substring(0,split));UnityEditor.AssetDatabase.CreateFolder(path.Substring(0,split),path.Substring(split+1));};
string target="Assets/Game/World/VillageDecor";
folder(target+"/Materials");folder(target+"/Prefabs");
var shader=UnityEngine.Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new System.Exception("URP Lit missing.");
var materialMap=new System.Collections.Generic.Dictionary<string,UnityEngine.Material>();
string[] keys={"SmallFlowerbed","StreetLamp","Mailbox","SmallGarden","WoodFenceStraight","WoodFenceCorner"};
var prefabs=new System.Collections.Generic.Dictionary<string,UnityEngine.GameObject>();
foreach(string key in keys){
 string modelPath="Assets/Generated/Blender/VD_"+key+".fbx";
 var importer=UnityEditor.AssetImporter.GetAtPath(modelPath) as UnityEditor.ModelImporter;
 if(importer==null)throw new System.Exception("Missing imported model: "+key);
 importer.materialImportMode=UnityEditor.ModelImporterMaterialImportMode.ImportStandard;importer.importAnimation=false;importer.SaveAndReimport();
 var model=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(modelPath);
 foreach(var renderer in model.GetComponentsInChildren<UnityEngine.Renderer>(true))foreach(var original in renderer.sharedMaterials){
  if(original==null||materialMap.ContainsKey(original.name))continue;
  var mat=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(target+"/Materials/"+original.name+".mat");
  if(mat==null){mat=new UnityEngine.Material(shader);mat.name=original.name;mat.color=original.color;mat.SetFloat("_Smoothness",.12f);mat.SetFloat("_Cull",0);mat.enableInstancing=true;
   if(original.name=="Decor_LanternGlow"){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new UnityEngine.Color(1,.52f,.12f)*1.25f);}
   UnityEditor.AssetDatabase.CreateAsset(mat,target+"/Materials/"+original.name+".mat");
  }
  materialMap.Add(original.name,mat);
 }
 foreach(var pair in materialMap)importer.AddRemap(new UnityEditor.AssetImporter.SourceAssetIdentifier(typeof(UnityEngine.Material),pair.Key),pair.Value);
 importer.SaveAndReimport();model=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(modelPath);
 var wrapper=new UnityEngine.GameObject(key);
 try{
  var visual=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(model);visual.name="Model";visual.transform.SetParent(wrapper.transform,false);visual.transform.localRotation=UnityEngine.Quaternion.Euler(0,180,0)*visual.transform.localRotation;
  foreach(var tr in wrapper.GetComponentsInChildren<UnityEngine.Transform>(true))tr.gameObject.isStatic=true;
  if(key=="WoodFenceStraight"||key=="WoodFenceCorner"){
   var box=wrapper.AddComponent<UnityEngine.BoxCollider>();box.center=new UnityEngine.Vector3(.95f,.60f,0);box.size=new UnityEngine.Vector3(1.90f,1.20f,.14f);
   if(key=="WoodFenceCorner"){var side=wrapper.AddComponent<UnityEngine.BoxCollider>();side.center=new UnityEngine.Vector3(0,.60f,.95f);side.size=new UnityEngine.Vector3(.14f,1.20f,1.90f);}
  }else if(key=="StreetLamp"){
   var box=wrapper.AddComponent<UnityEngine.BoxCollider>();box.center=new UnityEngine.Vector3(0,1.39f,0);box.size=new UnityEngine.Vector3(.22f,2.78f,.22f);
   var lamp=new UnityEngine.GameObject("Warm lantern light");lamp.transform.SetParent(wrapper.transform,false);lamp.transform.localPosition=new UnityEngine.Vector3(.56f,2.10f,0);
   var light=lamp.AddComponent<UnityEngine.Light>();light.type=UnityEngine.LightType.Point;light.color=new UnityEngine.Color(1,.73f,.40f);light.range=6.5f;light.intensity=1.1f;light.shadows=UnityEngine.LightShadows.None;
  }else if(key=="Mailbox"){
   var box=wrapper.AddComponent<UnityEngine.BoxCollider>();box.center=new UnityEngine.Vector3(0,.57f,0);box.size=new UnityEngine.Vector3(.14f,1.14f,.14f);
   var top=wrapper.AddComponent<UnityEngine.BoxCollider>();top.center=new UnityEngine.Vector3(0,1.34f,0);top.size=new UnityEngine.Vector3(.54f,.45f,.68f);
  }else if(key=="SmallGarden"){
   var bushes=wrapper.AddComponent<UnityEngine.BoxCollider>();bushes.center=new UnityEngine.Vector3(0,.35f,.72f);bushes.size=new UnityEngine.Vector3(2.24f,.58f,.52f);
  }
  var prefab=UnityEditor.PrefabUtility.SaveAsPrefabAsset(wrapper,target+"/Prefabs/"+key+".prefab");if(prefab==null)throw new System.Exception("Prefab save failed "+key);prefabs.Add(key,prefab);
 }finally{UnityEngine.Object.DestroyImmediate(wrapper);}
}
string backup="C:/Users/pkt10/Documents/Codex3D/Models/VillageDecor/Backups";System.IO.Directory.CreateDirectory(backup);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
System.IO.File.Copy(scene.path,backup+"/ForestPlayground.before-decor.unity",false);
UnityEditor.Undo.IncrementCurrentGroup();int undo=UnityEditor.Undo.GetCurrentGroup();UnityEditor.Undo.SetCurrentGroupName("Place village decorations");
var root=new UnityEngine.GameObject("Village Decor");UnityEditor.Undo.RegisterCreatedObjectUndo(root,"Place village decorations");
var flowers=new UnityEngine.GameObject("Flowerbeds");flowers.transform.SetParent(root.transform,false);
var lamps=new UnityEngine.GameObject("Street Lamps");lamps.transform.SetParent(root.transform,false);
var mailboxes=new UnityEngine.GameObject("Mailboxes");mailboxes.transform.SetParent(root.transform,false);
var gardens=new UnityEngine.GameObject("Small Gardens");gardens.transform.SetParent(root.transform,false);
var fences=new UnityEngine.GameObject("Village Perimeter Fence");fences.transform.SetParent(root.transform,false);
var counts=new System.Collections.Generic.Dictionary<string,int>();
System.Func<string,string,UnityEngine.Transform,float,float,float,float,UnityEngine.GameObject> place=(key,name,parent,x,z,yaw,scale)=>{
 var obj=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefabs[key]);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.position=new UnityEngine.Vector3(x,height(x,z)+.015f,z);obj.transform.rotation=UnityEngine.Quaternion.Euler(0,yaw,0);obj.transform.localScale=UnityEngine.Vector3.one*scale;UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
 if(!counts.ContainsKey(key))counts[key]=0;counts[key]++;return obj;
};
foreach(float side in new[]{-1f,1f})foreach(float z in new[]{-44f,-15f,15f,44f}){
 place("Mailbox","House mailbox "+side+" "+z,mailboxes.transform,side*28.8f,z-4.5f,side<0?-90:90,1);
 place("SmallFlowerbed","House flowerbed "+side+" "+z,flowers.transform,side*28.5f,z+5.2f,side<0?-90:90,1.5f);
}
foreach(float x in new[]{-15f,16f}){
 place("Mailbox","South mailbox "+x,mailboxes.transform,x-4,-62,180,1);
 place("SmallFlowerbed","South flowerbed "+x,flowers.transform,x+5,-62,0,1.5f);
}
foreach(float x in new[]{-18f,19f,42f}){
 float z=x==42?65:66;place("Mailbox","North mailbox "+x,mailboxes.transform,x-4,z,0,1);
 place("SmallFlowerbed","North flowerbed "+x,flowers.transform,x+5,z,0,1.5f);
}
foreach(float side in new[]{-1f,1f}){
 foreach(float z in new[]{-66f,-47f,-29f,-11f,11f,29f,47f,66f})place("StreetLamp","Central lane lamp "+side+" "+z,lamps.transform,side*6.2f,z,side<0?0:180,1.15f);
 foreach(float z in new[]{-56f,-28f,28f,56f})place("StreetLamp","Side lane lamp "+side+" "+z,lamps.transform,side*25.8f,z,side<0?0:180,1.15f);
 foreach(float z in new[]{-41f,-19f,13f,41f})place("SmallGarden","Garden "+side+" "+z,gardens.transform,side*12,z,side<0?-90:90,1.8f);
}
float step=1.9f,west=-62.7f,east=62.7f,south=-91.2f,north=91.2f;
for(int i=1;i<65;i++){
 float x=west+i*step;if(System.Math.Abs(x+step/2)<7.6f)continue;
 place("WoodFenceStraight","South fence "+i,fences.transform,x,south,0,1);
 place("WoodFenceStraight","North fence "+i,fences.transform,x,north,0,1);
}
for(int i=1;i<95;i++){
 float z=south+i*step;if(System.Math.Abs(z+step/2)<7.6f)continue;
 place("WoodFenceStraight","West fence "+i,fences.transform,west,z,-90,1);
 place("WoodFenceStraight","East fence "+i,fences.transform,east,z,-90,1);
}
place("WoodFenceCorner","Southwest corner",fences.transform,west,south,0,1);
place("WoodFenceCorner","Southeast corner",fences.transform,east,south,-90,1);
place("WoodFenceCorner","Northeast corner",fences.transform,east,north,180,1);
place("WoodFenceCorner","Northwest corner",fences.transform,west,north,90,1);
foreach(var old in oldRoots)if(old==null)throw new System.Exception("An existing scene root was removed.");
if(npcCount!=UnityEngine.Object.FindObjectsByType<ForestNpc>(UnityEngine.FindObjectsSortMode.None).Length||workCount!=UnityEngine.Object.FindObjectsByType<ForestWorkTree>(UnityEngine.FindObjectsSortMode.None).Length)throw new System.Exception("Existing gameplay target counts changed.");
var report=new System.Text.StringBuilder();foreach(var pair in counts)report.AppendLine(pair.Key+": "+pair.Value);
System.IO.File.WriteAllText("C:/Users/pkt10/Documents/Codex3D/Models/VillageDecor/placement-report.txt",report.ToString());
System.IO.File.WriteAllText(target+"/README.md","# 마을 장식\n\n씬의 Village Decor 아래 Flowerbeds, Street Lamps, Mailboxes, Small Gardens, Village Perimeter Fence로 나눠 배치했습니다. 소품 모양과 충돌은 Prefabs, 색은 Materials에서 수정합니다.\n\nBlender 원본: C:/Users/pkt10/Documents/Codex3D/Models/VillageDecor\n농작물 및 자전거는 이번에 추가하지 않았습니다.\n\n"+report);
UnityEditor.AssetDatabase.ImportAsset(target+"/README.md");UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.Undo.CollapseUndoOperations(undo);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
UnityEditor.Selection.activeGameObject=root;
return report.ToString()+"Existing NPCs and work targets preserved. Four road openings retained. Scene saved.";
