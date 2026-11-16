# 모델링 현황 — 미완성 기본형 보완

**Unity 적용 업데이트 (2026-11-14):** 신규 모델 24종 임포트/프리팹화와 경사 굴착·차량·기록·엔딩·저장 연결을 완료했다. 현재 범위와 검증은 [Unity 적용 기록](Verification/ForestExpansion20261114.md)을 따른다. 아래 “아직 미구현” 문장은 이전 모델 제작 단계 기록이다. 자유 복셀/청크·농사 확장·월드 슬롯은 후속이다.

2026-11-14. 현재 TODO·Unity 에셋 파일·기존 Blender 원본/manifest를 대조했다. 이미 있는 모델은 유지하고 최신 기획에서 필요한 **11종의 기본 모델**을 보완했다. 아래의 제작 완료는 Blender 외형·UV·메시 검사/렌더 준비를 뜻하며 Unity에 기능이 연결됐다는 뜻이 아니다.

## 이번 제작 11종

원본 폴더: `C:/Users/pkt10/Documents/Codex3D/Models/MissingModels20261114`.

| 모델/컬렉션 | 용도 | 상태 |
|---|---|---|
| `MG14_BendLeft_90` | 좌로 90° 휘면서 12° 경사를 유지하는 갱도. 중심 반경 5.5m | 제작·UV·메시 검사 완료 |
| `MG14_BendRight_90` | 우로 90° 휘는 대응 모듈 | 제작·UV·메시 검사 완료 |
| `MG14_PassingBay_12m` | 폭이 넓어지는 12m 경사 구간. 미니 굴착기 회차/대피 공간 | 제작·크기 비교 완료, 실제 주행 검증 대기 |
| `MG14_TruthRoom_Open` | 열린 입구의 흰 벽돌 방. 끝부분 경사가 평평한 방 바닥으로 연결 | 제작·메시 검사 완료 |
| `MG14_TruthRecord` | 방 중앙의 진실 기록대와 펼쳐진 한글 기록. `ENDING_TRUTH_001` | 제작·본문 확대 렌더 완료 |
| `MG14_SettlementLedgerKit` | 빚 장부·정착 서류·도장/인주. 기존 책상/야외 식탁 위에 사용 | 제작·메시 검사 완료 |
| `MG14_FestivalBunting_6m` | 일반 엔딩 축제용 6m 깃발 줄. 부착 기준 높이 2.7m | 제작·메시 검사 완료 |
| `MG14_SeedPacket` | 파종/씨앗 아이템용 기본 봉투. 폭 0.135m/높이 0.1875m | 제작·한글 라벨 렌더 완료 |
| `MG14_CoalOre` | 석탄 자원 광석 외형 | 기존 FEP 광석의 새 메시/재질 복사본 제작 |
| `MG14_SilverOre` | 은 광맥 외형 | 기존 FEP 광석의 새 메시/재질 복사본 제작 |
| `MG14_GoldOre` | 금 광맥 외형 | 기존 FEP 광석의 새 메시/재질 복사본 제작 |

좌/우 굽이의 경로 길이는 각각 약 8.64m이고 수직 하강은 약 1.84m다. 회차 구간의 전체 외곽 폭 8m에는 벽 두께가 포함된다. 바닥/통로/차량 Collider와 실제 회전 반경은 Unity에서 확인해야 한다. 원점·입구/출구·주차·읽기 기준점은 `model-manifest.json`에 있다.

## 기존 모델을 재사용할 항목

아래는 파일/기존 제작 기록에서 확인했다. 게임 기능 연결·URP 재질·실제 충돌 검증은 별도다.

| 필요한 항목 | 기존 경로/제작물 | 판단 |
|---|---|---|
| 승인된 흰 플레이어/손 | `Assets/Game/WhiteBigWalk`, `Models/WhiteBigWalkPlayer` | 모델 유지, 재제작 안 함 |
| 촌장/농부/여행자 등 주민 | `Assets/Game/World/VillageResidents/Prefabs/VR14_*`, 기존 14명 | 역할/대사 연결로 재사용 |
| 도끼·삽·곡괭이·괭이·망치 | `Assets/Props/Veresen/BasicTools/Prefabs` | 기존 그립/프리팹 유지 |
| 일반 드릴·폭발 드릴·미니 굴착기 | `Models/MiningTools20261114/MiningTools.blend`의 `MT14_*` 3종 | 제작돼 있음 |
| 밝은/중간/짙은 경사 갱도 | `Models/SlopedMine20261114/SlopedMine.blend`의 `SM14_Slope*` | 기존 12m 구간 재사용 |
| 흰 벽돌 잔해·일반 탐사 종이·굴착 선단 | 같은 파일의 `SM14_BuriedWhiteMasonry`, `SM14_WhiteBrickRubble`, `SM14_FoundWorkRecord`, `SM14_DiggingFace` | 제작돼 있음 |
| 구리/철/수정 | `Assets/Game/Art/ForestEssentials50/Prefabs/FEP_38_CopperOre.prefab`, `FEP_39_IronOre.prefab`, `FEP_40_CrystalCluster.prefab` | 재사용 |
| 다이아몬드 드롭/보석 | `Assets/BTM_Assets/BTM_Items_Gems/Prefabs/5SideDiamond.prefab` 등 | 기존 보석 모델 재사용, 자원 등록은 별도 |
| 작물·수확물·밭 | `Assets/Game/World/SeasonalFarm`, `World/NatureQuality`, 기존 농작물 팩 | 기존 작물 메시/프리팹 재사용 |
| 물뿌리개·모종 트레이·자루 | `FEP_17_WateringCan`, `FEP_23_SeedlingTray`, `FEP_06_SupplySack` | 외형은 이미 있음, 파종/물 주기 기능은 미구현 |
| 광산 운반 수레·랜턴·안내 표지 | `FEP_15_OreCart`, `FEP_26_Lantern`, `FEP_44_DirectionSign` | 안내/장식에 재사용 |
| 정착 장소·축제의 책상/의자/게시판/천막 | `FEP_09_Workbench`, `FEP_28_Bench`, `FEP_30_PicnicTable`, `FEP_31_NoticeBoard`, `FEP_32_MarketCanopy` | 기존 광장의 최소 정착 지점에 조합 |
| 플레이어 집·침대·분수대·마을 장식 | `Assets/Game/World/PlayerHouse`, `SpringVillage`, `VillageDecor` | 기존 모델과 씬 연결 유지 |

정착을 위한 회관 전체 건물을 새로 만드는 대신 현재 계획대로 기존 광장/책상에 장부와 정착 서류를 놓는다. 작물별 씨앗 봉투는 이번 기본 봉투를 공유하고 표시/아이콘을 연결한다. 모델이 있다는 이유로 아이템 ID·가방·상점 등록이 완료됐다고 표시하지 않는다.

## 히든 엔딩 — 사용자 최종 기획

**지하 끝 → 진실의 방에 들어감 → 방 안의 진실을 끝까지 읽음 → 바로 엔딩 크레딧.**

- 입장만으로는 끝나지 않는다. 읽기를 중간에 닫으면 생활/탐험으로 돌아간다.
- 최종 기록은 `ENDING_TRUTH_001`이며 일반 탐사 쪽지 `MINE_NOTE_001~003`과 다르다.
- 문 열기 선택, 잠긴 문, 비밀 통로 해금, 별도 단말기, 추가 최종 확인은 넣지 않는다.
- 장비 티어는 광산 셀 파괴에 사용한다. 방까지 온 플레이어에게 특정 장비 보유/모든 선택 단서 수집을 엔딩 조건으로 다시 요구하지 않는다.
- 초기 기획의 방송 복구/관측 단말기/문 개방 연출은 현재 필수 모델 목록에서 제외했다. 그 미완성 소품을 만들기 위해 끝나는 방의 구조를 복잡하게 만들지 않는다.
- 엔딩 본문은 기존 대본처럼 주인공이 AI인지 인간인지 확정하지 않는다. `ending-flow.json`에 본문과 단순화한 트리거 계약을 보관했다.

## 파일과 확인 범위

- `MissingModels.blend`: MG14 11종 원본, 이전 씬/자산은 보존.
- `MissingModels-routes.png`: 굽이·회차 구간. 진행 면을 보이려고 미리보기에서 벽/천장 일부를 숨김.
- `MissingModels-truth-room.png`, `MissingModels-truth-interior.png`, `MissingModels-truth-record.png`: 진실의 방·내부 시점·기록 확대.
- `MissingModels-life-props.png`, `MissingModels-ores.png`: 생활 소품과 광물. 씨앗 봉투는 미리보기에서만 3배 확대.
- `model-manifest.json`: 원점/치수·기준점·원본 삼각형 수·UV/닫힌 메시 검사 결과. Font 곡선·bevel 적용 뒤의 삼각형 수는 별도.
- `ending-flow.json`: 진실 기록 ID·본문·읽기 완료→크레딧 규칙. **게임에서 실행되는 코드가 아님.**
- `FONT-LICENSE.txt`: 포함된 NanumGothic 폰트의 OFL 라이선스.

11종의 원본 메시에서 UV, 양의 면적, 비다양체 에지 0을 확인했다. 은/금 광맥은 원본 FEP 메시의 재질 배치를 복원해 서로 구분됨을 렌더로 확인했다. 기존 모델·코드·GUID·저장 ID는 변경하지 않았다. 자동 전체 FBX 내보내기는 꺼 두었으며 새 모델을 내보낼 때도 MG14 컬렉션 11개만 대상으로 한다.

현재 기획에 필요한 핵심 모델은 기본형을 갖췄다. 남은 작업은 해당 모델의 Unity 임포트·재질·Collider·씬 배치, 굴착/아이템/승하차/기록 읽기/크레딧·저장 연결과 실제 플레이 검증이다. 선택 주민/추가 변형·연출은 구체적인 기획이 정해질 때 별도 판단한다.
