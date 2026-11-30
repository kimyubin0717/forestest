if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Return to Edit mode first");
var root = UnityEngine.GameObject.Find("Player Home");
var game = UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
var source = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/World/PlayerHouse/PlayerHouse.prefab");
if (source == null || root == null) throw new System.Exception("House prefab or scene instance missing");
string folder = "C:/Users/pkt10/Documents/Codex3D/Models/PlayerHouse/Checks";
System.IO.Directory.CreateDirectory(folder);
var cameraObject = new UnityEngine.GameObject("Temporary House Preview Camera");
var camera = cameraObject.AddComponent<UnityEngine.Camera>();
camera.CopyFrom(game.tool.viewCamera); camera.enabled = false; camera.fieldOfView = 58; camera.nearClipPlane = .04f;
var render = new UnityEngine.RenderTexture(1280, 720, 24); camera.targetTexture = render;
var oldTarget = UnityEngine.RenderTexture.active;
try {
    for (int i = 0; i < 2; i++) {
        camera.transform.position = i == 0 ? new UnityEngine.Vector3(22, 7.5f, -20) : new UnityEngine.Vector3(11.9f, 2.8f, -31.5f);
        camera.transform.LookAt(i == 0 ? new UnityEngine.Vector3(12, 2.8f, -34) : new UnityEngine.Vector3(13, 2.2f, -36));
        camera.Render(); UnityEngine.RenderTexture.active = render;
        var texture = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
        texture.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0); texture.Apply();
        System.IO.File.WriteAllBytes(folder + (i == 0 ? "/Unity_House_Exterior.png" : "/Unity_House_Interior.png"), texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
    }
} finally {
    UnityEngine.RenderTexture.active = oldTarget; camera.targetTexture = null;
    render.Release(); UnityEngine.Object.DestroyImmediate(render); UnityEngine.Object.DestroyImmediate(cameraObject);
}
string readme = "# 플레이어 집과 저장\n\n- Unity 프리팹: Assets/Game/World/PlayerHouse/PlayerHouse.prefab\n- 마을 배치: (12, 1, -34), 입구는 광장 쪽 길을 향함.\n- E 문 열기/닫기. 문에 플레이어가 있으면 닫기 차단.\n- E 침대에서 자기: 누운 시점에 다음 날 08:00 상태를 자동 저장하고 침대 옆에서 깨어남.\n- E 광장 분수대: 시간 변경 없이 저장.\n- 주민 저장 버튼과 저장 권한 제거. 기존 저장 형식 v1과 작업 ID 유지.\n- 수면/저장: Assets/Game/Scripts/Save/ForestSavePoint.cs, ForestCheckpoint.cs\n- 문/조준: Assets/Game/Scripts/World/ForestDoor.cs, ForestInteractionFocus.cs\n- 집중 검사: Assets/Game/Editor/PlayerHouse/Checks/ForestHousePlayVerification.cs\n- 검증 기록: Checks/verification.txt (30개 통과). 실제 사용자 저장 파일 변경 없음.\n\nBlender 원본 Source/PlayerHouse.blend와 프리뷰 유지. 전체 월드 재생성 및 전체 빌드는 실행하지 않음.\n";
System.IO.File.WriteAllText("C:/Users/pkt10/Documents/Codex3D/Models/PlayerHouse/UNITY_INTEGRATION.md", readme, new System.Text.UTF8Encoding(false));
string partsPath = "PARTS.md", parts = System.IO.File.ReadAllText(partsPath);
if (!parts.Contains("| 플레이어 집·수면 |")) {
    parts = parts.Replace("| 저장·불러오기 |", "| 플레이어 집·수면 | `Assets/Game/Scripts/Save/ForestSavePoint.cs`, `Scripts/World/ForestDoor.cs` | `Assets/Game/World/PlayerHouse`, 씬의 `Player Home` | 출입·침대 다음 날 08시 자동 저장·분수대 저장, `Editor/PlayerHouse/Checks` |\n| 저장·불러오기 |");
    System.IO.File.WriteAllText(partsPath, parts, new System.Text.UTF8Encoding(false));
}
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);
UnityEditor.AssetDatabase.SaveAssets();
return "Saved scene, part map and integration notes. Rendered native Unity exterior/interior previews.";
