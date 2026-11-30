## 2026-11-30 개선 파트와 확인 위치

탈것: `World/ForestVehicle`·`Story/ForestExpedition`·`UI/ForestInventoryUI`, 선택 ID를 호환 저장. 성장 수치: 씬의 `ForestPlayerInventory` 가격/효율, `ForestVehicle.price`; 효과 설명 `UpgradeSummary`. 대사: `Resources/Story/ForestScenario.json`·`ForestVillageStory`. 읽기/접근성: `Core/ForestAccessibility`·`UI/ForestGameUI`·기존 대화 패널. 포탈: `ForestMinePortal` → `ForestGameUI.StartTravel`. 분수 환경음: `ForestWaterAmbience`. 집중 검사: `ForestFinishTests`·`ForestFinishPlayTests`, 에디터 실행 검증 도구는 `Editor/QA/ForestPolishVerification`·`ForestFilmVerification`. 상세는 [개선 기록](Docs/Polish20261130.md).

---

# 파트별 수정 위치

빠른 수정: `NEXT_TASK.md`와 아래 해당 행만 읽는다. 지도·표식·광산 조명의 생성 책임은 분리돼 있다.

실제 실행 코드의 기준은 이 Unity 프로젝트 한 곳이다. 날짜별 작업 폴더의 `.cs` 복사본은 기록이며 수정하거나 다시 설치하지 않는다.

| 요청한 파트 | 실행 코드 | 모델·재질·배치 | 필요한 확인 |
|---|---|---|---|
| 연속 채굴 지형·깊이 등급·굴착기 X 자동 굴착(비밀의 방) | `Scripts/Mining/ForestContinuousMine.cs`(자동 굴착), `ForestVoxelWorld.cs`, `ForestVoxelField.cs`, `ForestVoxelMining.cs`, `ForestVoxelMesher.cs`(작은 큐브 표시/부드러운 충돌) | `Shaders/Mining/ContinuousGround.shader`, `Editor/Mining/ForestMainMineSetup.cs` | 본 광산 Scene/Game 화면·국소 굴착·3/7/13/20m 등급·벽/바닥/천장/귀환 |
| 퀘스트·주민 대사·HUD 목표 | `Scripts/Story/ForestQuestProgress.cs`, `ForestVillageStory.cs`, `Scripts/UI/ForestHUD.cs` | `STORYBOARD.md`, 기존 하단 대화 UI | `ForestEveningTests.AcceptingTheNextQuestReplacesFestivalTrackingImmediately` + 변경한 HUD |
| NPC 입체 !/? | `Scripts/Residents/ForestNpcQuestMarkerSystem.cs`(생성), `ForestNpcQuestMarker.cs`(모델/상태) | `Resources/QuestMarkers`, `Editor/Residents/ForestQuestMarkerSetup.cs` | `ForestPartIsolationTests.MarkersWorkWhenMapIsRemoved`, `ForestEveningTests.QuestMarksAreSolidMeshesWithDepthAndNoCanvas` |
| M 지도·지도 배경 | `Scripts/UI/ForestVillageOverlay.cs`(지도 전용) | `Resources/Maps`, `Editor/UI/ForestMapSetup.cs` | `ForestMapInputTests`, `ForestEveningTests.TopViewMapUsesSquareNorthUpWorldBoundsAndARealImage`; 배치 변경 때만 지도 재촬영 |
| 본 광산 범위·탈출 방지 | `ForestVoxelField.OpenRoof`(방 바닥 밖 지표 3m 보호), `ForestContinuousMine.roofOpening` | 2026-11-24 ×2 확장, 흙 볼륨 = TimberFrames 범위 1.1배, 재굽기 `ForestMainMineSetup.Apply` | 방 안/밖 지표 굴착, 옆·뒤 벽 탈출 |
| 광산 구역 정리(90% → 흙 제거·점등) | `Scripts/Mining/ForestMineSections.cs`, 호출 `ForestVoxelWorld.Dig` | `ForestContinuousMine.wallLantern`(FEP_26_Lantern), 저장 없음(흙 상태로 재계산) | 한 구역 90% 굴착 → 정리·조명·이웃 벽 메시, 저장/불러오기 |
| 소리 설정 | `Scripts/Core/ForestAudioSettings.cs`, `UI/ForestMenuUI.SettingsScreen` | PlayerPrefs `forest.volume.*` | 새 소리는 `ForestAudioSettings.PlayEffect`/`Music` 경유 |
| 효과음·환경음 | `Scripts/Core/ForestSounds.cs`(Play/Loop/환경음), `ForestSoundLibrary.cs` | `Assets/Sound`(원본 WAV), `Resources/Audio/ForestSoundLibrary.asset`, 메뉴 Forest/Audio/Rebuild sound library | 소리 추가 시 `ForestSoundLibrarySetup.Files`에 등록 → 재빌드, Play에서 재생 확인 |
| 광산 작업등 | `Scripts/Mining/ForestMiningLight.cs` | `Core/ForestGameSession.ResetRun`에서 연결; UI와 독립 | `ForestPartIsolationTests.MiningLightIsCreatedWithoutUIAndDoesNotDuplicate` |
| 광산·채광 | `Assets/Game/Scripts/Mining` | `Assets/Game/World/RoundMine`, `Editor/Mining/ForestMineEntranceSetup.cs` | 광산 화면·통행, 채광 변경 시 `Editor/Mining/Checks` |
| 경사 굴착·지하 기록 | `Assets/Game/Scripts/Mining`, `Scripts/Story/ForestExpedition.cs`, `ForestRecord.cs` | `World/SlopedMine`, 씬의 `Sloped Mine Expansion` | `Editor/Mining/ForestExpansionVerification.cs`의 필요한 파트만, 입구/바닥만 조정 |
| 자전거·굴착기 | `Assets/Game/Scripts/World/ForestVehicle.cs` | `Sloped Mine Expansion/Rideable Bicycle`, `Rideable Mini Excavator` | E 승하차·차량 속도·주행/하차·탑승 복원만 |
| 기록·두 엔딩 UI | `Assets/Game/Scripts/UI/ForestExpeditionUI.cs`, 기존 `ForestMenuUI`·`ForestHUD` | `ForestExpedition`, 정착 서류/진실 기록 | 읽기 취소·완료·저장 실패·두 열람 플래그, 적용 기록은 `Verification/ForestExpansion20261114.md` |
| 사계절·시간 | `Assets/Game/Scripts/Seasons` | `Assets/Game/World/Seasons`, `Assets/Game/Shaders/Seasons` | 계절이 바뀌는 경계와 `Editor/Seasons/Checks` |
| 플레이어 집·수면 | `Assets/Game/Scripts/Save/ForestSavePoint.cs`, `Scripts/World/ForestDoor.cs` | `Assets/Game/World/PlayerHouse`, 씬의 `Player Home` | 출입·침대 다음 날 08시 자동 저장·분수대 저장, `Editor/PlayerHouse/Checks` |
| 저장·불러오기 | `Assets/Game/Scripts/Save` | 기존 저장 형식·ID 유지 | 변경한 데이터의 저장·복원과 잘못된 데이터 거부 |
| 나무·공통 작업·지형 안내 | `Assets/Game/Scripts/World` | `Assets/Game/World/NatureQuality` | 변경한 나무·충돌·상호작용만 |
| 농사 | `Assets/Game/Scripts/Farming` | `Assets/Game/World/SeasonalFarm`, 씬의 `Seasonal Farm Layout` | 계절별 수확·가방 공간·작물 저장 호환·농장 통행 |
| 맵 외곽·지평선 | `Assets/Game/Scripts/World/ForestBoundaryReturn.cs` | `Assets/Game/World/Boundary`, 씬의 `World Boundary and Horizon` | 경계 충돌·구역 간 외곽 이동·원경만 |
| 마을 장식·울타리 | 별도 실행 코드 없음 | `Assets/Game/World/VillageDecor`, 씬의 `Village Decor` | 바닥 높이·길과 입구 통행·장식 프리팹만 |
| 주민·NPC | `Assets/Game/Scripts/Residents` | `Assets/Game/World/VillageResidents` | `Editor/Residents/Checks` |
| 퀘스트 | `Assets/Game/Scripts/Story` | 씬의 `ForestStoryQuests` 설정 | `Editor/Story/Checks` |
| 맨손 펀치 | `Assets/Game/Scripts/Player/ForestPlayerPunch.cs`, `ForestWhitePlayerAnimation.cs` | `Assets/Game/Prefabs/ForestPlayer.prefab`, 기존 흰색 팔·손 메시 유지 | 좌우 클릭·복귀·벽 충돌·도구 전환, `Editor/Player/Checks/ForestPunchPlayVerification.cs` |
| 플레이어·시점 | `Assets/Game/Scripts/Player` | `Assets/Game/WhiteBigWalk`, `Prefabs/ForestPlayer.prefab` | 변경한 이동·시점만, 승인 모델 보존 |
| 도구·손·접촉 | `Assets/Game/Scripts/Tools` | 기존 도구 프리팹 | 변경한 도구의 실제 접촉만 |
| 가방·아이템 | `Assets/Game/Scripts/Inventory` | 드롭·아이템 프리팹 | `Editor/Inventory/Checks` |
| 거래·가격 | `Assets/Game/Scripts/Economy` | 상인·상점 설정 | `Editor/Economy/Checks` |
| 개발·QA 관리자 | `Assets/Game/Editor/QA/ForestQaWindow.cs` (에디터 전용) | F8 / Forest > QA 관리자 | 시간 배속·낮밤·안전한 이동, 배포 코드 제외 |
| 화면·HUD | `Assets/Game/Scripts/UI` | 기존 UI 설정 | 변경한 화면만 |
| 게임 상태·공통 연결 | `Assets/Game/Scripts/Core` | `ForestGameSession` | 영향을 받는 호출부만, `Editor/Core/Checks`는 필요할 때만 |

위 표의 `Editor/...` 경로는 `Assets/Game/Editor/...`를 뜻한다. 플레이 씬은 `Assets/Scenes/Gameplay/ForestPlayground.unity`다.

## 다음 수정의 작업 원칙

1. 요청을 해당 파트에 연결하고 그 파트의 코드·에셋부터 수정한다.
2. 공통 코드가 실제로 영향을 받는 경우에만 연결된 파트까지 넓힌다.
3. 광산 모양 수정에 계절·NPC·퀘스트 전체 검사를 반복하지 않는다. 수정한 화면과 필요한 충돌만 확인한다.
4. 모델 전체 재생성·전체 FBX 재출력·전체 씬 재설치·전체 검증은 기본 절차가 아니다. 요청 또는 실제 의존성 변경이 있을 때만 한다.
5. `Editor/Archive/Installers`는 과거 설치 코드와 최초 구성 코드다. 부분 수정을 위해 `Apply()`나 메뉴를 다시 실행하지 않는다.
6. 파일 이동에는 Unity `AssetDatabase.MoveAsset`을 사용해 `.meta` GUID를 보존한다.

## 원본·작업 기록

- Blender와 임포트 원본의 기존 경로는 연동을 위해 유지한다. 광산 원본은 `C:/Users/pkt10/Documents/Codex3D/Models/RoundMine20261105`, 플레이어 원본은 `Models/WhiteBigWalkPlayer`다.
- `Assets/Generated/Blender`는 자동 내보내기 폴더이므로 위치를 바꾸지 않는다.
- 계절/초기 광산 작업 기록(2026-11-05): `C:/Users/pkt10/Documents/Codex3D/SeasonsMine20261105`. 이 안도 `Mining`, `Seasons`, `Save`, `Checks`, `Backups`, `Archive`로 구분했다.
- `Archive/CodeSnapshots`는 당시 코드 사본이다. 이후 수정은 위 표의 Unity 실행 코드에서 한다.

## 2026-11-05 연결 점검·정리

이전 맵 출력물·불필요 지형·샘플 에셋 121개와 빈 폴더 5개를 제거했다. 남아 있는 에셋 GUID와 272개 작업 ID는 유지했다. 현재 씬과 프로젝트 프리팹 276개의 연결, 전체 GUID 참조, Play 모드 실행을 확인했다. `Editor/Archive/Installers`의 예전 맵 재설치는 실행하지 않는다. 삭제 목록과 검사 기록은 `C:/Users/pkt10/Documents/Codex3D/ProjectCleanup20261105/README.md`에 있다.

## 작은 수정의 실행 범위

- 지도 배경만: `Forest/Map/Rebuild top view only` (`ForestMapSetup.Apply`). 광산/표식 에셋을 재생성하지 않는다.
- 표식 모델만: `Forest/NPC/Rebuild quest marker models only` (`ForestQuestMarkerSetup.Apply`). 지도/광산을 재생성하지 않는다.
- `ForestEveningSetup.Apply`와 `ForestApprovedQa.Run`은 이전 일괄 작업용이다. 평소 수정의 기본 실행 경로로 쓰지 않는다.
- 파일/문서 정리: 해시·GUID·컴파일. 책임 분리: 해당 격리 검사만 추가한다. 전체 게임 QA는 실제 공통 영향이 있을 때만 한다.
- 빠른 컴파일: `python Tools/Checks/compile_current.py`, 필요 시 `python Tools/Checks/compile_editor_tests.py`. 결과는 `Verification/CompileChecks`에 모인다.
- MCP 요청 실행/파트별 프리셋: [Tools 안내](Tools/README.md).
