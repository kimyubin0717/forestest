var text=new System.Text.StringBuilder();
foreach(var key in new[]{"SmallFlowerbed","StreetLamp","Mailbox","SmallGarden","WoodFenceStraight","WoodFenceCorner"}){
 var path="Assets/Generated/Blender/VD_"+key+".fbx";
 UnityEditor.AssetDatabase.ImportAsset(path,UnityEditor.ImportAssetOptions.ForceSynchronousImport);
 var model=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
 if(model==null)throw new System.Exception("Missing model "+key);
 var instance=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(model);
 var bounds=instance.GetComponentsInChildren<UnityEngine.Renderer>()[0].bounds;
 foreach(var r in instance.GetComponentsInChildren<UnityEngine.Renderer>())bounds.Encapsulate(r.bounds);
 text.AppendLine(key+" min="+bounds.min+" max="+bounds.max+" rotation="+instance.transform.eulerAngles+" scale="+instance.transform.localScale);
 UnityEngine.Object.DestroyImmediate(instance);
}
var lanes=UnityEngine.GameObject.Find("VIS_LightVillageLanes");
if(lanes!=null){var mf=lanes.GetComponent<UnityEngine.MeshFilter>();var xs=new System.Collections.Generic.SortedSet<float>();var zs=new System.Collections.Generic.SortedSet<float>();foreach(var p in mf.sharedMesh.vertices){var w=mf.transform.TransformPoint(p);xs.Add((float)System.Math.Round(w.x,2));zs.Add((float)System.Math.Round(w.z,2));}text.AppendLine("Lane X: "+string.Join(",",xs));text.AppendLine("Lane Z: "+string.Join(",",zs));}
foreach(var t in UnityEngine.GameObject.Find("Nature Quality Dressing").GetComponentsInChildren<UnityEngine.Transform>())if(t.name.Contains("Tree")||t.name.Contains("Garden"))text.AppendLine(t.name+" "+t.position);
return text.ToString();
