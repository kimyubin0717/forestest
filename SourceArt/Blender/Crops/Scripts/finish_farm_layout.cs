var dressing=UnityEngine.GameObject.Find("Nature Quality Dressing");int hidden=0;
foreach(UnityEngine.Transform child in dressing.transform)if(child.name.EndsWith("cultivated bed")||child.name.EndsWith("crop sign")){UnityEditor.Undo.RecordObject(child.gameObject,"Remove superseded farm decoration");child.gameObject.SetActive(false);hidden++;}
var content=System.IO.File.ReadAllText("C:/work/forest/PARTS.md");content=content.Replace("| 농사 | `Assets/Game/Scripts/Farming` | 작물 프리팹·`World/NatureQuality` | 변경한 작물·수확만 |","| 농사 | `Assets/Game/Scripts/Farming` | `Assets/Game/World/SeasonalFarm`, 씬의 `Seasonal Farm Layout` | 계절별 수확·가방 공간·작물 저장 호환·농장 통행 |");System.IO.File.WriteAllText("C:/work/forest/PARTS.md",content);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(dressing.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(dressing.scene);
return "Disabled "+hidden+" old cultivated beds and old crop signs; only the new organized farm remains.";
