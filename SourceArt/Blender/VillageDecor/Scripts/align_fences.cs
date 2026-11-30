var root=UnityEngine.GameObject.Find("Village Decor");if(root==null)throw new System.Exception("Village Decor missing.");
var terrain=new System.Collections.Generic.List<UnityEngine.Collider>();foreach(var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Collider>(UnityEngine.FindObjectsSortMode.None))if(c.name.StartsWith("COL_SpringTerrain_"))terrain.Add(c);
System.Func<float,float,float> height=(x,z)=>{float best=float.NegativeInfinity;foreach(var c in terrain){UnityEngine.RaycastHit hit;if(c.Raycast(new UnityEngine.Ray(new UnityEngine.Vector3(x,120,z),UnityEngine.Vector3.down),out hit,240))best=UnityEngine.Mathf.Max(best,hit.point.y);}if(float.IsInfinity(best))throw new System.Exception("No terrain");return best;};
int count=0;foreach(UnityEngine.Transform item in root.transform.Find("Village Perimeter Fence")){
 UnityEditor.Undo.RecordObject(item,"Fit village fence to terrain");
 var p=item.position;float ground=height(p.x,p.z);var right=item.right*1.9f;right.y=height(p.x+right.x,p.z+right.z)-ground;
 var forward=UnityEngine.Vector3.Cross(right,UnityEngine.Vector3.up).normalized*1.9f;
 if(item.name.Contains("corner")){forward=item.forward*1.9f;forward.y=height(p.x+forward.x,p.z+forward.z)-ground;}
 var up=UnityEngine.Vector3.Cross(forward,right).normalized;
 item.position=new UnityEngine.Vector3(p.x,ground+.015f,p.z);item.rotation=UnityEngine.Quaternion.LookRotation(forward.normalized,up);item.localScale=new UnityEngine.Vector3(right.magnitude/1.9f,1,forward.magnitude/1.9f);
 UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(item);count++;
}
UnityEngine.Physics.SyncTransforms();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);
return "Fitted "+count+" fence modules to the existing terrain. Scene saved.";
