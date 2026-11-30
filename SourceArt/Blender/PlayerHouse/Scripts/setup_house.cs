if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
if (UnityEngine.GameObject.Find("Player Home") != null) throw new System.Exception("House already placed; edit the existing prefab instead.");
string folder = "Assets/Game/World/PlayerHouse";
System.IO.Directory.CreateDirectory(folder + "/Materials");
UnityEditor.AssetDatabase.Refresh();
string fbx = "Assets/Generated/Blender/PH_PlayerHouse.fbx";
var importer = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(fbx);
foreach (var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbx)) {
    var source = asset as UnityEngine.Material; if (source == null) continue;
    var material = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
    material.name = source.name; material.color = source.color;
    material.SetFloat("_Smoothness", .12f); material.SetFloat("_Cull", 0); material.enableInstancing = true;
    if (source.name.Contains("WindowGlass")) {
        material.SetFloat("_Surface", 1); material.SetFloat("_SrcBlend", 5); material.SetFloat("_DstBlend", 10); material.SetFloat("_ZWrite", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = 3000;
    }
    string path = folder + "/Materials/" + source.name + ".mat";
    UnityEditor.AssetDatabase.CreateAsset(material, path);
    importer.AddRemap(new UnityEditor.AssetImporter.SourceAssetIdentifier(typeof(UnityEngine.Material), source.name), material);
}
importer.importAnimation = false; importer.SaveAndReimport();
var root = new UnityEngine.GameObject("Player Home");
var visual = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(fbx));
visual.transform.SetParent(root.transform, false);
visual.transform.localRotation = UnityEngine.Quaternion.Euler(0, 180, 0) * visual.transform.localRotation;
UnityEditor.PrefabUtility.UnpackPrefabInstance(visual, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
var all = visual.GetComponentsInChildren<UnityEngine.Transform>(true);
var hingeTransform = System.Array.Find(all, t => t.name == "EntryDoor_Hinge");
var doorMesh = System.Array.Find(all, t => t.name == "Door_Leaf_and_Handles").GetComponent<UnityEngine.MeshFilter>();
foreach (var mesh in visual.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) {
    if (mesh == doorMesh) continue;
    if (mesh.name == "Rug") continue;
    var collider = mesh.gameObject.AddComponent<UnityEngine.MeshCollider>(); collider.sharedMesh = mesh.sharedMesh;
    mesh.gameObject.isStatic = true;
}
var leaf = doorMesh.gameObject.AddComponent<UnityEngine.BoxCollider>();
leaf.center = doorMesh.sharedMesh.bounds.center; leaf.size = doorMesh.sharedMesh.bounds.size;
var body = hingeTransform.gameObject.AddComponent<UnityEngine.Rigidbody>();
body.isKinematic = true; body.useGravity = false; body.interpolation = UnityEngine.RigidbodyInterpolation.Interpolate;
var door = hingeTransform.gameObject.AddComponent<ForestDoor>(); door.hinge = body; door.leaf = leaf;
var clearance = new UnityEngine.GameObject("Doorway Clearance"); clearance.transform.SetParent(root.transform, false);
clearance.transform.localPosition = new UnityEngine.Vector3(0, 1.4f, -3.33f);
var opening = clearance.AddComponent<UnityEngine.BoxCollider>(); opening.isTrigger = true; opening.size = new UnityEngine.Vector3(1.7f, 2.4f, 1.0f); door.doorway = opening;
var bed = new UnityEngine.GameObject("Bed"); bed.transform.SetParent(root.transform, false);
System.Array.Find(all, t => t.name == "Bed_WoodFrame").SetParent(bed.transform, true);
var mattress = System.Array.Find(all, t => t.name == "Bed_Mattress_Blanket_Pillows"); mattress.SetParent(bed.transform, true);
var bedBounds = mattress.GetComponent<UnityEngine.Renderer>().bounds;
var bedCollider = bed.AddComponent<UnityEngine.BoxCollider>(); bedCollider.isTrigger = true; bedCollider.center = bedBounds.center; bedCollider.size = bedBounds.size + new UnityEngine.Vector3(.08f, .08f, .08f);
var wake = new UnityEngine.GameObject("Wake Point"); wake.transform.SetParent(root.transform, false);
wake.transform.localPosition = new UnityEngine.Vector3(-.9f, .30f, .65f); wake.transform.localRotation = UnityEngine.Quaternion.Euler(0, 180, 0);
var bedView = new UnityEngine.GameObject("Bed Lie View"); bedView.transform.SetParent(root.transform, false);
bedView.transform.localPosition = new UnityEngine.Vector3(-2.55f, 1.08f, 2.15f); bedView.transform.localRotation = UnityEngine.Quaternion.Euler(-80, 180, 0);
var point = bed.AddComponent<ForestSavePoint>(); point.kind = ForestSavePoint.SaveKind.Bed; point.displayName = "내 집 침대";
point.interactionCollider = bedCollider; point.respawnPoint = wake.transform; point.bedView = bedView.transform;
var lamp = new UnityEngine.GameObject("Warm Interior Light"); lamp.transform.SetParent(root.transform, false); lamp.transform.localPosition = new UnityEngine.Vector3(0, 2.7f, .4f);
var light = lamp.AddComponent<UnityEngine.Light>(); light.type = UnityEngine.LightType.Point; light.color = new UnityEngine.Color(1, .82f, .60f); light.intensity = 2; light.range = 9; light.shadows = UnityEngine.LightShadows.None;
UnityEngine.Physics.SyncTransforms();
var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAssetAndConnect(root, folder + "/PlayerHouse.prefab", UnityEditor.InteractionMode.AutomatedAction);
root.transform.SetPositionAndRotation(new UnityEngine.Vector3(12, 1, -34), UnityEngine.Quaternion.Euler(0, 180, 0));
var pathMaterial = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); pathMaterial.color = new UnityEngine.Color(.58f, .47f, .31f); pathMaterial.SetFloat("_Smoothness", .05f);
UnityEditor.AssetDatabase.CreateAsset(pathMaterial, folder + "/Materials/EntryPath.mat");
var pathObject = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube); pathObject.name = "Home Entry Path";
pathObject.transform.SetParent(root.transform, false); pathObject.transform.localPosition = new UnityEngine.Vector3(0, .025f, -4.65f); pathObject.transform.localScale = new UnityEngine.Vector3(2.1f, .05f, 2.65f); pathObject.GetComponent<UnityEngine.Renderer>().sharedMaterial = pathMaterial;
var fountain = new UnityEngine.GameObject("Fountain Save Point"); fountain.transform.position = new UnityEngine.Vector3(0, 2.4f, 0);
var fountainCollider = fountain.AddComponent<UnityEngine.BoxCollider>(); fountainCollider.isTrigger = true; fountainCollider.size = new UnityEngine.Vector3(7.3f, 3, 7.3f);
var arrival = new UnityEngine.GameObject("Fountain Arrival Point"); arrival.transform.SetParent(fountain.transform, true); arrival.transform.position = new UnityEngine.Vector3(0, 1.12f, -8);
var fountainPoint = fountain.AddComponent<ForestSavePoint>(); fountainPoint.kind = ForestSavePoint.SaveKind.Fountain; fountainPoint.displayName = "마을 광장 분수대"; fountainPoint.interactionCollider = fountainCollider; fountainPoint.respawnPoint = arrival.transform;
int residents = 0;
foreach (var npc in UnityEngine.Object.FindObjectsByType<ForestNpc>(UnityEngine.FindObjectsSortMode.None)) {
    npc.checkpoint = false; residents++;
    if (npc.lines != null) for (int i = 0; i < npc.lines.Length; i++) if (npc.lines[i].Contains("저장")) npc.lines[i] = "진행은 광장 분수대에서 저장하거나, 집 침대에서 잠을 자며 자동 저장할 수 있어요.";
    UnityEditor.EditorUtility.SetDirty(npc);
}
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);
UnityEditor.AssetDatabase.SaveAssets();
UnityEngine.Physics.SyncTransforms();
return "Placed PlayerHouse prefab at " + root.transform.position + "; bed=" + bedBounds + "; door=" + hingeTransform.position + "; disabled resident saves=" + residents + "; work targets=" + game.trees.Length;
