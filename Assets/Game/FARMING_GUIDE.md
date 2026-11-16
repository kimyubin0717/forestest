현재 파트별 수정 위치와 작업 범위는 [PARTS.md](../../PARTS.md)를 기준으로 합니다. 이 문서의 이전 전체 연결·설치 메뉴를 부분 수정 때 다시 실행하지 않습니다.

현재 삽 선행 조건은 제거되었습니다. 최신 거래 규칙: [TRADING_GUIDE.md](TRADING_GUIDE.md).

# 농사 구역과 임포트 작물 안내

작업 씬은 `Assets/Scenes/Gameplay/ForestPlayground.unity`입니다. 농작물 에셋을 Project 창에 임포트하는 것만으로 씬에 자동 배치되지는 않습니다. 이 씬에서는 상시 표시하는 재배밭과 괭이로 완성하는 작업 밭을 함께 사용합니다.

## 파일 위치

| 위치 | 용도 |
|---|---|
| `Assets/Scenes/Gameplay/ForestPlayground.unity` | 실제 게임 씬 |
| `Assets/Game/Scripts` | 플레이어, 도구, 게임 상태와 작업 규칙 |
| `Assets/Game/Editor` | 씬 배치·컴포넌트 연결·검증 도구 |
| `Assets/Game/Prefabs` | 게임에서 사용하는 플레이어·작업물 프리팹 |
| `Assets/Game/Materials`, `Models`, `Terrain`, `Rendering` | 게임용 재질·메시·지형·렌더링 설정 |
| `Assets/Props/Farming/CartoonFarmCrops` | 임포트한 농작물 원본 팩 |

작물 팩의 `Prefabs/Standard`에는 당근(`Carrot`), 옥수수(`Corn`), 호박(`Pumpkin`), 토마토(`Tomato`), 순무(`Turnip`), 가지(`Eggplant`)의 `*_Plant.prefab`, `*_Fruit.prefab`과 `Dirt_Pile.prefab`이 있습니다. `Prefabs/Mobile`에는 다른 메시·재질 구성의 변형이 있습니다. 원본 메시·재질·텍스처는 각각 `Meshes`, `Materials`, `Textures`에 보관하며, 현재 배치에는 Standard 프리팹과 URP 재질을 사용합니다.

## Hierarchy에서 찾는 위치

```text
Expanded Work Zones
└─ 농사 구역
   ├─ Farm Crop Display
   │  ├─ 당근 · Carrot
   │  ├─ 옥수수 · Corn
   │  ├─ 호박 · Pumpkin
   │  ├─ 토마토 · Tomato
   │  ├─ 순무 · Turnip
   │  └─ 가지 · Eggplant
   ├─ Harvest Display · 수확물 전시
   │  ├─ Human_Table
   │  └─ 각 품종의 *_Fruit
   └─ Farm Plot 1 ~ Farm Plot 4
```

`Farm Crop Display`의 품종별 부모에는 흙바닥, 테두리와 작물 6개씩이 있습니다. 총 36개 작물을 게임 시작 전부터 볼 수 있습니다. `Harvest Display · 수확물 전시`에는 테이블과 6종 수확물 모델이 있습니다. 각 작물에는 작업 충돌체가 있으며 괭이로 20회 타격하면 해당 수확물이 2개 드롭됩니다.

기존 `Farm Plot 1`~`Farm Plot 4`는 처음부터 평탄한 땅입니다. 삽 준비 없이 괭이로 20회 경작하면 완성 밭과 작물 9개씩이 나타납니다. 작업 자체로 현금을 받지는 않으며, 작물을 수확하고 떨어진 아이템을 상인에게 팔아 돈을 법니다. 완성 상태는 재시작까지 유지됩니다.

## 배치 도구

편집 모드에서 게임 씬을 연 뒤 `Forest > Farming > Apply Imported Crop Assets`를 실행하면 기존 전시 작물을 농사 구역 아래 정리하고 품종별 재배밭을 구성합니다. 도구 소스는 `Assets/Game/Editor/Archive/Installers/Farming/ForestFarmAssetSetup.cs`입니다. 완료 후 씬을 확인하고 Ctrl+S로 저장하세요. 이미 구성된 씬에서 다시 실행하면 배치를 중복 생성하지 않습니다.

이번 구성은 작물 모델 배치와 기존 경작 완료 시각 표현입니다. 현재는 괭이 수확과 수확물 드롭·I키 자원 가방이 연결되어 있습니다. 씨앗 심기와 시간에 따른 성장은 아직 없습니다. 수확한 작물은 재시작 전까지 다시 자라지 않습니다.

전체 프로젝트 동작은 [README.md](README.md), 컴포넌트와 Inspector 연결 방법은 [REFACTOR_GUIDE.md](REFACTOR_GUIDE.md)를 참고하세요.
