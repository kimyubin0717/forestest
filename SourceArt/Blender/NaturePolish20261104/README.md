# 숲·농장·광산 에셋 품질 개편 — 2026-11-04

`C:/work/forest/Assets/Scenes/Gameplay/ForestPlayground.unity`에 적용했다. 기존 플레이어 모델과 주민 퀘스트는 보존했다. 로컬 작업이며 GitHub 업로드와 EXE 재빌드는 하지 않았다.

## 달라진 점

- 숲: 기존 구형 수관을 FantasyForest 나무 에셋의 변형 3종으로 교체했다. 높이·수관 변형·회전·크기가 다르고 각 변형은 3단계 LOD를 사용한다. 잎 텍스처와 껍질 텍스처를 분리하고, 원래 껍질 메시만 타격 충돌체로 사용한다.
- 배치: 벌목 대상 180개를 서로 다른 군락과 빈 공간으로 재배치했다. 같은 행·열에 반복되는 배치를 제거했다. 길은 비워 두고, 주변에 바위·덤불·양치식물·버섯·그루터기를 섞었다.
- 광산: 광석 6개를 입구 주변과 터널 안의 서로 다른 위치에 배치했다. 바위·광석 4종의 변형, 주변 암석 26개, 거친 바위와 목재 지지대의 새 광산 외형을 추가했다. 기존의 진입 가능한 터널 충돌체는 유지했다.
- 농장: 6종 작물 72개의 작업 대상을 작은 재배밭으로 모았다. 원본 작물 에셋의 성장 방향과 군락을 변형하고, 수확하면 군락 전체가 숨겨지도록 작업 상태와 연결했다.
- 드롭: 목재는 통나무, 돌은 돌 조각, 채소는 각 작물의 열매 모델을 사용한다. 가방에서 떨어뜨리거나 체크포인트를 불러올 때도 같은 모델을 찾아 표시한다.
- 지면: FantasyForest 잔디 에셋을 봄 색감으로 보정하고 노멀맵을 적용했다. 흙밭에는 에셋 흙 텍스처를 사용한다.

## 결과 파일

- `NatureQualityAssets.blend`: 개별 에셋 원본과 모델 갤러리.
- `NaturePolishedWorld.blend`: 기본 마을·지형과 258개 새 작업 대상 배치를 함께 확인하는 Blender 장면. Unity의 모든 장식물·런타임 상태를 복제한 파일은 아니다.
- `NatureQuality_FBX_Pack.zip`: FBX 모델 22개, 텍스처와 재질 목록.
- `UnityQualityForest.png`, `UnityQualityForestOverview.png`, `UnityQualityMine.png`, `UnityQualityFarm.png`, `UnityQualityWorld.png`: Unity 적용 화면.
- `ForestPlayground.before-nature.unity`: 작업 전 씬 백업.
- 작업을 시작할 때 실행 중이던 진행은 `C:/Users/pkt10/nature-runtime-before.json`에 별도로 보관했다.

| 모델 | 개수 |
|---|---:|
| 나무 변형, 각각 LOD 3개 포함 | 3 |
| 바위·광석 변형 | 4 |
| 6품종 작물과 수확물 | 12 |
| 통나무·돌 조각 드롭 | 2 |
| 암석·목재 광산 외형 | 1 |
| 합계 | 22 |

Unity의 완성 프리팹과 URP 재질은 `Assets/Game/World/NatureQuality`에 있다. FBX 원본은 `Assets/Generated/Blender/NQ_*.fbx`이다. 나무의 COL_Trunk 메시에는 Renderer를 켜지 말고, 잎에 작업 Collider를 추가하지 않는다. FBX만 다른 프로젝트에 가져오면 해당 프로젝트의 렌더 파이프라인에 맞춰 재질을 연결해야 한다.

## 사용한 기존 에셋

- `Assets/Environment/FantasyForest`: 나무 3단계 LOD, 나뭇잎·껍질·잔디·흙 텍스처.
- `Assets/Props/Farming/CartoonFarmCrops`: 당근·옥수수·호박·토마토·순무·가지의 작물과 열매 모델·텍스처.
- `Assets/Samples/HumanCrafting/Human Crafting Animations`: Human_GoldOre 형상의 변형.
- `Assets/Game/Art/ForestEssentials50`: 통나무·바위·구리·철 광석과 숲 바닥 소품.

외부 유료 생성 서비스를 사용하거나 새 에셋을 구매하지 않았다. 원래 에셋의 라이선스와 사용 권한은 그대로 적용되며, 이 묶음은 현재 프로젝트의 로컬 파생 작업물이다.

## 검증과 보존

- `placement-report.json`: 189개 배치·연결 검사. 258개 기존 작업 ID를 유지하여 저장·퀘스트 연결을 보존했다.
- `nature-play-verification.json`: 840개 플레이 모드 검사. LOD·껍질 충돌체·독립된 작물 외형·수확 및 초기화·모델 드롭·저장 복원·가방이 찼을 때 드롭 보존을 확인했다.
- 기존 봄 퀘스트 플레이 검사 110개 통과. 세 구역 이동, 광산 진입과 주민 3명의 수락·납품·결말·저장 복원을 확인했다.
- `persistence-verification.txt`: 씬을 저장한 뒤 다시 열어 작업 258개와 주민 이야기 3개, 광산 외형·재질 연결을 확인했다.
- 보호된 플레이어 파일 74개의 해시가 동일하다.

현재 씬에서 모델 재질 오류가 없음을 확인했다. 장시간 수동 도구 조작과 프레임 성능 측정은 하지 않았다. 자전거와 물뿌리개 제작은 체크리스트의 예정 항목으로 유지한다.
