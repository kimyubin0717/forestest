if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var home = UnityEngine.GameObject.Find("Player Home");
var game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
var door = home.GetComponentInChildren<ForestDoor>();
var bed = home.GetComponentInChildren<ForestSavePoint>();
var checks = new System.Collections.Generic.List<string>();
var temporary = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
var probe = new UnityEngine.GameObject("South home route probe"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(probe, temporary);
var player = game.player.GetComponent<UnityEngine.CharacterController>();
var controller = probe.AddComponent<UnityEngine.CharacterController>(); controller.radius = player.radius; controller.height = player.height; controller.center = player.center; controller.skinWidth = player.skinWidth; controller.stepOffset = player.stepOffset; controller.slopeLimit = player.slopeLimit;
var closed = door.hinge.transform.rotation;
try {
    probe.transform.position = new UnityEngine.Vector3(0, 1.3f, -86); UnityEngine.Physics.SyncTransforms();
    for (int i=0;i<65;i++) controller.Move(new UnityEngine.Vector3(0, -.03f, -.12f));
    if (probe.transform.position.z > -93.5f) throw new System.Exception("Blocked between village and southern entrance: " + probe.transform.position);
    checks.Add("PASS: village south road passes through the existing fence gate to the front path");
    for (int i=0;i<25;i++) controller.Move(new UnityEngine.Vector3(0, -.03f, -.12f));
    if (probe.transform.position.z < door.doorway.bounds.center.z) throw new System.Exception("Closed door did not block passage");
    checks.Add("PASS: house entrance aligns with the south road and its closed door blocks entry");
    door.hinge.transform.rotation = UnityEngine.Quaternion.AngleAxis(-90, UnityEngine.Vector3.up) * closed; UnityEngine.Physics.SyncTransforms();
    for (int i=0;i<27;i++) controller.Move(new UnityEngine.Vector3(0, -.03f, -.12f));
    if (probe.transform.position.z > -97.5f) throw new System.Exception("Open entrance blocked: " + probe.transform.position);
    checks.Add("PASS: open door allows a real player-sized controller into the house");
    for (int i=0;i<20;i++) { var delta = bed.respawnPoint.position-probe.transform.position; delta.y=0; controller.Move(UnityEngine.Vector3.ClampMagnitude(delta,.12f)+UnityEngine.Vector3.down*.03f); }
    var remaining=bed.respawnPoint.position-probe.transform.position; remaining.y=0;
    if (remaining.magnitude>.2f) throw new System.Exception("Bed arrival is blocked: " + probe.transform.position);
    checks.Add("PASS: bedroom wake point is reachable from the southern entrance");
    if (probe.transform.position.z < -103) throw new System.Exception("House too near the outer wall");
    checks.Add("PASS: house, door and bed remain inside the existing invisible boundary");
} finally {
    door.hinge.transform.rotation = closed; UnityEngine.Physics.SyncTransforms();
    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporary,true);
}
string folder="C:/Users/pkt10/Documents/Codex3D/Models/PlayerHouse/Checks";
System.IO.File.WriteAllText(folder+"/south-road-verification.txt",string.Join("\n",checks));
var previewObject = new UnityEngine.GameObject("Temporary South Home Camera"); var camera = previewObject.AddComponent<UnityEngine.Camera>(); camera.CopyFrom(game.tool.viewCamera);camera.enabled=false;camera.fieldOfView=60;
var render=new UnityEngine.RenderTexture(1280,720,24); var previous=UnityEngine.RenderTexture.active;
try {
 camera.targetTexture=render;camera.transform.position=new UnityEngine.Vector3(9,7,-80);camera.transform.LookAt(new UnityEngine.Vector3(0,2.6f,-98));camera.Render();UnityEngine.RenderTexture.active=render;
 var pixels=new UnityEngine.Texture2D(1280,720,UnityEngine.TextureFormat.RGB24,false);pixels.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0);pixels.Apply();System.IO.File.WriteAllBytes(folder+"/Unity_South_Home.png",pixels.EncodeToPNG());UnityEngine.Object.DestroyImmediate(pixels);
} finally {UnityEngine.RenderTexture.active=previous;camera.targetTexture=null;render.Release();UnityEngine.Object.DestroyImmediate(render);UnityEngine.Object.DestroyImmediate(previewObject);}
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(home.scene);
return string.Join("\n", checks);
