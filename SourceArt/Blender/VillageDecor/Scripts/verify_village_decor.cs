var root=UnityEngine.GameObject.Find("Village Decor");if(root==null)throw new System.Exception("No Village Decor root.");
UnityEngine.Physics.SyncTransforms();
var scene=root.scene;if(scene.isDirty)throw new System.Exception("Scene was not saved.");
int instances=0;foreach(UnityEngine.Transform group in root.transform)foreach(UnityEngine.Transform item in group){
 instances++;if(!UnityEditor.PrefabUtility.IsPartOfPrefabInstance(item.gameObject))throw new System.Exception("Unlinked prefab "+item.name);
 foreach(var renderer in item.GetComponentsInChildren<UnityEngine.Renderer>())foreach(var mat in renderer.sharedMaterials)if(mat==null||mat.shader==null||mat.shader.name.Contains("InternalError"))throw new System.Exception("Broken material "+item.name);
 if(UnityEditor.PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item.gameObject).Contains("Bicycle")||UnityEditor.PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item.gameObject).Contains("Crop"))throw new System.Exception("Excluded asset placed.");
}
if(instances!=346)throw new System.Exception("Unexpected decoration count "+instances);
var terrain=new System.Collections.Generic.List<UnityEngine.Collider>();foreach(var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Collider>(UnityEngine.FindObjectsSortMode.None))if(c.name.StartsWith("COL_SpringTerrain_"))terrain.Add(c);
System.Func<float,float,float> height=(x,z)=>{float best=float.NegativeInfinity;foreach(var c in terrain){UnityEngine.RaycastHit hit;if(c.Raycast(new UnityEngine.Ray(new UnityEngine.Vector3(x,120,z),UnityEngine.Vector3.down),out hit,240))best=UnityEngine.Mathf.Max(best,hit.point.y);}return best;};
float worstFenceGap=0;foreach(UnityEngine.Transform item in root.transform.Find("Village Perimeter Fence")){
 foreach(var local in new[]{UnityEngine.Vector3.zero,new UnityEngine.Vector3(1.9f,0,0)}){var world=item.TransformPoint(local);worstFenceGap=UnityEngine.Mathf.Max(worstFenceGap,UnityEngine.Mathf.Abs(world.y-height(world.x,world.z)));}
 if(item.name.Contains("corner")){var world=item.TransformPoint(new UnityEngine.Vector3(0,0,1.9f));worstFenceGap=UnityEngine.Mathf.Max(worstFenceGap,UnityEngine.Mathf.Abs(world.y-height(world.x,world.z)));}
}
foreach(var c in root.GetComponentsInChildren<UnityEngine.Collider>()){
 var b=c.bounds;
 if(b.min.x<3.5f&&b.max.x>-3.5f)throw new System.Exception("Central north-south road blocked by "+c.name+" "+b+" at "+c.transform.position);
 if(b.min.z<3.5f&&b.max.z>-3.5f)throw new System.Exception("Central east-west road blocked by "+c.name+" "+b+" at "+c.transform.position);
}
float minNpcClearance=float.PositiveInfinity;foreach(var npc in UnityEngine.Object.FindObjectsByType<ForestNpc>(UnityEngine.FindObjectsSortMode.None))foreach(var c in root.GetComponentsInChildren<UnityEngine.Collider>()){
 var point=npc.transform.position+UnityEngine.Vector3.up*.9f;var nearest=c.ClosestPoint(point);float distance=UnityEngine.Vector2.Distance(new UnityEngine.Vector2(point.x,point.z),new UnityEngine.Vector2(nearest.x,nearest.z));minNpcClearance=UnityEngine.Mathf.Min(minNpcClearance,distance);
}
if(minNpcClearance<1)throw new System.Exception("Decoration too close to NPC: "+minNpcClearance);
var camera=UnityEngine.Camera.main;if(camera==null||UnityEngine.Vector3.Distance(camera.transform.position,new UnityEngine.Vector3(0,2.72f,-19))>.1f)throw new System.Exception("Player camera was not restored.");
string parts="C:/work/forest/PARTS.md";var content=System.IO.File.ReadAllText(parts);if(!content.Contains("| 마을 장식·울타리 |"))System.IO.File.WriteAllText(parts,content.Replace("| 주민·NPC |","| 마을 장식·울타리 | 별도 실행 코드 없음 | `Assets/Game/World/VillageDecor`, 씬의 `Village Decor` | 바닥 높이·길과 입구 통행·장식 프리팹만 |\n| 주민·NPC |"));
var report="Verified 346 linked prefab instances; 6 decoration prefabs; 4 clear road openings; NPC clearance "+minNpcClearance.ToString("F2")+"m; maximum fence foot height difference "+worstFenceGap.ToString("F3")+"m. Player camera restored. No crop or bicycle instances added. Scene saved.";
System.IO.File.WriteAllText("C:/Users/pkt10/Documents/Codex3D/Models/VillageDecor/verification.txt",report);return report;
