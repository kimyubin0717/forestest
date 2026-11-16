# Forest 종합 QA 보고서

> **UI 후속 수정 완료:** 장비 3칸·같은 칸 업그레이드 교체·하단 대화/퀘스트 적용. 관련 테스트 10/10 통과 및 실제 Game View 캡처 확인. 자세한 내용은 14절을 참조한다.

> **QA 결함 수정 기록:** QA-001~007 수정 적용, 자동화 **52/52 통과**. 자세한 내용은 **13절**을 참조한다. 아래 1~12절은 수정 전 QA 기록이다.

작성일: 2026-11-15 (KST) · 대상: `C:/work/forest` · Unity `6000.3.11f1`

## 1. 결론과 판정 기준

**수정 전 등록 결함은 7건이다. 6건은 자동화로 재현했고 1건은 정적 분석 의심 상태다.** 현재 확인한 범위에서 Critical / High로 확정할 근거는 없었다. 이 결과는 출시 승인이나 전체 기능의 정상 판정을 의미하지 않는다. 실제 화면을 보며 조작하는 플레이, 독립 실행 빌드, 해상도별 UI와 장시간 성능 검사는 남아 있다.

사용자의 최신 지시에 따라 QA와 보고서 작성만 수행했다. 광산 방식 변경, 장비 3칸, 업그레이드 교체, 관리자 도구·퀘스트 스킵의 구현 및 기존 게임 코드 수정은 이 보고서 검토 이후 작업으로 남겨 두었다.

검증 방법은 다음처럼 구분한다.

| 표시 | 의미 |
|---|---|
| 재현 완료 · EditMode | 실제 Unity Test Framework에서 게임 로직/저장 검증 함수를 실행했다. 화면 조작 결과는 아니다. |
| 재현 완료 · PlayMode | 별도 임시 씬에서 실제 Unity 런타임, 입력/물리 또는 관련 함수를 실행했다. 사람이 게임을 플레이한 결과와 구분한다. |
| 정적 분석 의심 | 코드 경로와 조건은 확인했으나 해당 플레이 상황을 런타임으로 재현하지 않았다. |
| 검증 불가 / 추가 QA | 이번 환경·백그라운드 조건에서 수행하지 않았다. 통과나 결함으로 집계하지 않는다. |

## 2. 실행 환경과 보존 범위

- Unity MCP 인스턴스: `forest@88d9c3bf535d4dda`, Windows Editor.
- 프로젝트의 `AGENTS.md`, `PARTS.md`를 기준으로 실행 코드를 조사했다. 외부 날짜별 복사본과 `Editor/Archive/Installers`는 재설치하지 않았다.
- 사용자 요청 이후 검증은 백그라운드로 수행했다. OS 키보드·마우스를 보내거나 Game View를 앞으로 가져오지 않았다. PlayMode 이동 테스트에는 별도 가상 Input System 키보드를 사용했다.
- 검사 시작 시 실제 게임은 Pause 상태였다. 당시 런타임 진행은 [initial-runtime.json](C:/Users/pkt10/ForestQA20261115/initial-runtime.json)에 보존했고 `ForestCheckpoint.Validate=True`를 확인했다. 좌표는 약 `(-1.842, 1.055, 166.061)`이다.
- **테스트 러너 종료 후 Unity는 EditMode / Stopped 상태다.** 초기 런타임 스냅샷은 현재 세션에 재적용하지 않았다. 기존 사용자 체크포인트를 덮어쓰지 않았다.
- 기존 저장 파일은 v1 두 종류와 v1 백업이며 수정 시각은 11월 3~5일이었다. 기본 v2 경로는 계산되지만 현재 파일은 없다. 검사는 별도 임시 파일로 수행했다.
- 생산 파일 262개(기존 스크립트·프리팹·주요 씬·설정 등)의 SHA-256 기준값과 종료 시 값을 비교해 변경 0개를 확인했다. 이 수치는 프로젝트 전체 파일의 해시 검사를 뜻하지 않는다.
- 추가한 것은 `Assets/Game/Tests/QA`의 격리 테스트, 보고서, 검사 증거다. 패키지·기존 씬·모델 형상·기존 GUID·저장 ID는 변경하지 않았다.

## 3. 프로젝트 구조 및 패키지

### 3.1 폴더와 자산

```text
Assets/
  Scenes/Gameplay/ForestPlayground.unity  # 현재 유일한 활성 빌드 씬
  Game/
    Scripts/<part>/                       # 실행 스크립트 60개
    Editor/<part>/                        # 연결 도구, 기존 검사, 관리자 창
    Editor/Archive/                       # 과거 기록
    Prefabs/                              # 플레이어 등 공통 프리팹
    World/                                # 광산·농장·주택·주민·장식
    WhiteBigWalk/                         # 승인된 플레이어 모델
    Resources/Fonts, UI/Starlight/         # 한글 폰트·UI 이미지
    Tests/QA/Editor, PlayMode/             # 이번에 추가한 테스트
  Generated/Blender/                      # 생성 모델의 Unity 입력 경로
  Environment, Props, Characters, ...     # 외부 에셋·데모 포함
Packages/manifest.json
ProjectSettings/
Verification/QA20261115/                  # 이번 실행 증거
QA_REPORT.md
```

Assets 전체에는 씬 10개, `.prefab` 파일 308개가 있다. 빌드에 포함되는 씬은 `ForestPlayground` 1개이며, 나머지는 외부 에셋 데모/아트 씬이다. 이들 데모는 게임 흐름 검증 대상으로 실행하지 않았다. `Assets/Game`의 게임 프리팹 자산 152개를 Unity API로 검사했다.

| 주요 패키지 | manifest 버전 |
|---|---:|
| Universal RP | 17.3.0 |
| Input System | 1.19.0 |
| Unity Test Framework | 1.6.0 |
| uGUI | 2.0.0 |
| AI Navigation | 2.0.11 |
| AI Inference | 2.6.1 |
| Timeline | 1.8.11 |
| Visual Scripting | 1.9.10 |
| Version Control / Collab Proxy | 2.11.4 |

설치되어 있다는 사실만으로 각 패키지가 게임에서 사용된다고 판단하지 않았다. 현재 플레이어는 CharacterController와 Input System, UI는 주로 IMGUI, 주민은 자체 로컬 배회 로직을 사용한다.

### 3.2 실행 스크립트별 역할과 의존 관계

모든 아래 경로의 기준은 `Assets/Game/Scripts/`이다.

| 파트 / 수 | 스크립트와 역할 | 직접 연결 |
|---|---|---|
| Core / 1 | `ForestGameSession`: 화면 상태, 새 게임, 초기화, 공통 진입점 | Player, Inventory, Wallet, Shop, Story, Save, Expedition |
| Player / 6 | `ForestPlayerController`: 이동·점프·낙하 복구. `ForestFirstPersonView`: 시점·커서. `ForestPlayerInput`: 메뉴·숫자키. `ForestPlayerPunch`: 좌우 펀치. `ForestWhitePlayerAnimation`: 몸·손 포즈. `ForestFollowCamera`: 이전 3인칭 카메라 | Input System, CharacterController, Tools, Vehicle |
| Tools / 8 | `ForestFirstPersonTool`: 연결·장착. `ForestToolInteraction`: E 우선순위. `ForestToolStroke`: 휘두르기 구분·타격. `ForestToolPresentation`: 손/도구 배치. `ForestToolContactLimiter`: 접촉·시점 제한. `ForestTwoHandGrip`: 양손. `ForestToolPickup`: 바닥 도끼. `ForestImpactFeedback`: 접촉 효과 | Player, Inventory, Work, Mining, UI |
| Inventory / 4 | `ForestPlayerInventory`: 8개 장비 슬롯. `ForestResourceInventory`: 36칸 자원 가방. `ForestResourcePickup`: 월드 드롭·자동 줍기. `ForestResourceYield`: 작업 보상 생성 | Tools, Work, Shop, Save |
| Economy / 4 | `ForestWallet`: 돈·부채·작업 수. `ForestShop`: 구매·판매·상환. `ForestMarket`: 일별 시세·난수 상태. `ForestMerchant`: 거리·시선 거래 | Inventory, Clock, GameSession |
| Mining / 4 | `ForestSlopedMine`: 경사 동선·깊이·52개 지층. `ForestDigCell`: 지층 내구도·등급·보상. `ForestPoweredDrill`: 연속 굴착. `ForestOreWork`: 기존 광석 작업 규칙 | Tools, Expedition, Save, Wallet |
| Farming / 3 | `ForestCropPlant`: 작물/계절 데이터. `ForestCropWork`: 제철·가방 공간·수확. `ForestFarmWork`: 삽 준비 후 경작 | Clock/Seasons, Inventory, Work |
| World / 12 | `ForestWorkTree`: 공통 작업 진행·완료·복구. `ForestWorkBehaviour`: 공통 규칙. `ForestTreeWork`, `ForestCarpentryWork`, `ForestDiggingWork`: 작업별 도구 규칙. `ForestWorkZone`: 위치 안내. `ForestPreparationCover`: 준비 시 표시. `ForestInteractionFocus`: 시선 선택. `ForestDoor`: 문 물리. `ForestDirectionSign`: 표지판/한글. `ForestBoundaryReturn`: 외곽 복귀. `ForestVehicle`: 승하차·주행·버킷 | Core, Tools, Inventory, Save |
| Residents / 3 | `ForestNpc`: 대화 대상. `ForestNpcLabel`: 이름 표시. `ForestResidentWander`: 근거리 배회·접지 | Story, Core, CharacterController |
| Seasons / 2 | `ForestWorldClock`: 날짜·시각·조명·시세 갱신. `ForestSeasons`: 7일 단위 사계절·재질 교체 | Market, Farming, UI |
| Story / 3 | `ForestStoryQuests`: 수락·아이템 전달. `ForestRecord`: 현장 기록/정착 대상. `ForestExpedition`: 발견·열람·엔딩 A/B·광산/차량 상태 | Save, Core, Mining, Vehicles |
| Save / 2 | `ForestCheckpoint`: v1/v2 캡처·검증·원자적 파일 교체·복원. `ForestSavePoint`: 분수·침대·수면 코루틴 | 대부분의 진행 시스템 |
| UI / 8 | `ForestGameUI`: 스타일·상태별 렌더. `ForestHUD`: 상태·목표·프롬프트. `ForestHotbarUI`: 장비. `ForestInventoryUI`: 가방·내려놓기. `ForestShopUI`: 거래. `ForestMenuUI`: 제목·휴식·대화·수면·엔딩. `ForestExpeditionUI`: 기록·일지·정착. `ForestControlsHUD`: 이전 도끼 안내 HUD | Core와 각 데이터 소유 컴포넌트 |

`ForestFollowCamera`와 `ForestControlsHUD`는 이전 흐름을 위한 코드다. 현재 활성 구성에서의 부착 여부와 향후 호환 필요성을 고려해 삭제 후보로만 다루며 이번에 삭제하지 않았다. `ForestGameSession`의 이전 직렬화 필드와 `ForestWorkBehaviour`의 Legacy 분기는 기존 씬/도구 호환 목적이 명시되어 있어 단순 중복 버그로 집계하지 않았다.

### 3.3 주요 플레이 흐름

```text
씬 로드 → GameSession.Start → 연결 확인/체크포인트 정보 조회 → Title
  ├─ 새 게임 → 돈 0 / 부채 10,000 / 도끼·삽·괭이 → Playing
  └─ 이어하기 → 파일/버전/월드/도구/광산 검증 → 초기화 후 복원 → Playing

Playing
  ├─ 시점·이동 → 물리 접촉 도구 작업 → 자원 드롭/수확 → 가방
  ├─ 주민 E → Dialogue → 퀘스트 수락·아이템 전달
  ├─ 상인 E → Shop → 자원 판매 → 도구/차량 구매·부채 상환
  ├─ 광산 → 등급별 지층 굴착 → 광물·깊이·현장 기록
  ├─ 차량 E 승하차 → 주행 / 굴착기 버킷
  ├─ I / J / Esc → Inventory / Journal / Pause → Resume
  ├─ 분수 E → 즉시 저장 / 침대 E → Sleeping → 다음 날 08시 저장
  └─ 명시적 정착 또는 진실 기록 완료 → 저장 성공 시 엔딩 → 계속하기/Title
```

여러 게임플레이 화면은 하나의 씬 안에서 `ScreenState`로 전환한다. 현재 별도 월드 선택이나 일반 플레이 중 씬 전환 흐름은 없다.

### 3.4 입력·이벤트·물리·코루틴 점검

- 이동은 InputAction 복제본, 메뉴/E/차량/드릴은 `Keyboard.current` / `Mouse.current` 직접 조회를 병용한다. 키 변경 기능을 구현할 경우 양쪽을 함께 다뤄야 한다.
- 시점 실행 순서 `-100`, 도구 `-50`, 드릴 `150`, 세션/메뉴 입력 `200`이 사용된다. 작업 타격은 stroke ID 중복 방지, 드릴/버킷은 시간 간격으로 제한한다.
- UI 활성 시 `State != Playing`과 `CanControl`로 주요 입력을 막는다. 물리 전체를 `Time.timeScale=0`으로 정지시키는 방식은 아니다. 문 등 일부 월드 물리는 계속 갱신될 수 있으며 이 동작의 기획 판정은 별도다.
- CharacterController 이동, Raycast, Overlap, BoxCast, 도구 MeshCollider와 ComputePenetration을 사용한다. 현재 플레이어 루트는 Ignore Raycast(2번) 레이어다. 자신의 콜라이더를 접지로 오인한다는 초기 의심은 이 실제 설정 및 테스트 결과로 등록하지 않았다.
- 수면은 `sleepingGame`으로 중복 시작을 막고 `finally`에서 카메라/수면 상태를 정리한다. 저장 실패 시 시각·시세 롤백 코드가 있다. 파괴/씬 종료와 코루틴이 겹치는 상황은 이번 자동화에 포함되지 않았다.
- 표지판의 Font/RenderPipeline 이벤트와 관리자 창의 Editor 이벤트는 구독/해제 쌍이 확인됐다. 정적 분석에서 확정적인 반복 구독 누수는 발견하지 못했다.

## 4. 전체 검사 범위와 결과

| 항목 | 이번 확인 | 한계 / 남은 검사 |
|---|---|---|
| 프로젝트/참조 | 실행 코드 60개 역할·호출 관계 검토. 게임 씬 + 게임 프리팹 152개 누락 스크립트 0, 깨진 비영 포인터 0. 연결 검증 `OK` | 참조가 null인 것이 의도인지 모든 필드를 기획별로 완전 검증한 결과는 아님. 외부 데모 전부 미검사 |
| 플레이어 | 실제 Update와 Input System 가상키로 걷기·달리기·점프 통과. 실제 CharacterController 벽 충돌 통과. 공중 접지 false 통과 | 실제 본 씬의 모든 경사/틈·낙하·고속 충돌·마우스 시점 체감 미검사 |
| 수동 도구 | 6개 작업 규칙의 정상 도구·중복 stroke·완료 후 재타격·Pause·도구 변경 경계 통과 | 실제 손/카메라 전체 동작, 빠른 E와 마우스 조합, 모든 접촉 방향 미검사 |
| 전동/광산 | 드릴의 충돌 분리 실패 자동 재현. 광산 상태 형식과 저장 경계 검사 | E 탑승 실입력, 실제 지층 52개 굴착·왕복, 드릴 쿨다운과 버킷의 전체 통합 재실행은 미수행 |
| 인벤토리 | 64 스택/36칸/총 2,304개, int.MaxValue 추가, 음수 추가·제거, 합치기·반복 제거, 부분 수용·반복 줍기 통과 | GUI 클릭 자체, 동시에 줍기·내려놓기, 지형별 드롭 접근성은 추가 QA |
| 거래/부채 | 원격/음수/반복 판매, 65개 다중 스택 판매, 최대 수량 요청, 재화 오버플로 보호, 구매·중복 구매·거리 이탈·상환 상한 통과 | 실제 상점 GUI 연타와 구매 중 화면 전환 미검사 |
| 퀘스트 | 수락 → 수량 부족 거부 → 전달 → 반복 전달 거부 통과 | 본 씬 전체 주민/챕터를 끝까지 진행하지 않음 |
| 저장 | v1 기본 형식, v2 지층/차량 형식, 미래 버전·NaN·음수·null bag·미보유 장착 거부, 두 번 쓰기 후 손상된 본 파일의 백업 복구, 파일 없음 처리 통과 | 실제 사용자 v1 파일 Apply, v2 전체 월드 왕복/기기 강제 종료/디스크 오류·가득 참·잠금 경쟁은 미검사 |
| UI/흐름 | 상태 전환·버튼 핸들러와 HUD/메뉴 렌더 경로 정적 분석. 관리자 텔레포트 핸들러 PlayMode 재현 | 실제 화면 수동 QA, 해상도·화면 비율·한글 넘침·초점·연타 미검사 |
| 성능 | 씬 구성 수집, UI 함수 관리 힙 증가량 대조 측정, Update/물리/할당/이벤트 분석 | 독립 빌드 FPS/프레임 시간/GPU/장시간 메모리 측정 미수행 |

씬 계수는 비활성 오브젝트를 포함하여 루트 15개, Renderer 6,581개, Collider 1,473개, 비활성 GameObject 237개, 활성 Camera 1개다. 이 개수 자체를 성능 결함으로 판정하지 않았다. 기존 작업 ID 272개는 모두 고유했다.

## 5. 자동화 테스트 결과

Unity Editor와 Unity Test Framework가 실제로 제공되어 실행했다. 실행 환경이 없는 상태를 가정한 결과가 아니다. 테스트가 기대하는 정상 동작과 현재 구현이 다른 경우 실패하도록 작성했다. 따라서 아래 실패 6개는 의도적으로 숨기지 않은 결함 재현 결과다.

| 실행 | 최종 고유 테스트 수 | 통과 | 실패 | 비고 |
|---|---:|---:|---:|---|
| EditMode / ForestQA.EditMode | 30 | 27 | 3 | invalid enum, 작업 수 오버플로, 유한하지만 과도한 저장 좌표 |
| PlayMode / ForestQA.PlayMode | 6 | 3 | 3 | 드릴 관통, 벽 내부 드롭, 탑승 중 관리자 이동 |
| 합계 | **36** | **30** | **6** | 정적 의심 QA-007은 테스트 수에 포함하지 않음 |

테스트 소스:

- [ForestQaEditModeTests.cs](Assets/Game/Tests/QA/Editor/ForestQaEditModeTests.cs)
- [ForestQaPlayModeTests.cs](Assets/Game/Tests/QA/PlayMode/ForestQaPlayModeTests.cs)

주요 증거:

- [EditMode NUnit XML](Verification/QA20261115/editmode-final.xml), [MCP 결과](Verification/QA20261115/editmode-broad.json)
- [PlayMode NUnit XML](Verification/QA20261115/playmode-final.xml), [MCP 결과](Verification/QA20261115/playmode-final-evidence.json)
- [씬 검사](Verification/QA20261115/scene-inventory.txt), [프리팹 검사](Verification/QA20261115/prefab-inventory.json)
- [경계값/초기 스냅샷 검사](Verification/QA20261115/boundary-evidence.json), [원본 무결성](Verification/QA20261115/final-integrity.json)

최종 실행 job: EditMode `c7037705d05440739cad992001532d17`, PlayMode `c1ca2a3dc9e441b88482289f78916217`.

초기 테스트 하네스는 Test Runner의 이름 없는 씬과 충돌한 임시 씬 생성 방식, 프레임 수에만 의존한 점프 대기, Physics transform 동기화 문제를 보정했다. 이 하네스 실패와 중간 재실행 횟수는 게임 결함 수나 통과 수에 합산하지 않았다. 최종 EditMode는 PreviewScene, PlayMode는 고유 이름의 추가 씬을 사용하고 자신의 객체/장치/씬만 정리한다. 본 씬이 1개만 남고 dirty=false인 상태를 확인했다.

## 6. 결함 상세

### QA-001 · 전동 드릴이 충돌 보정된 도구 위치를 따르지 않음

- **심각도:** Medium
- **관련 시스템/파일:** Tools / Mining. `Assets/Game/Scripts/Tools/ForestToolPresentation.cs:36–40`, `Tools/ForestToolContactLimiter.cs`의 Pose/Resolve, `Mining/ForestPoweredDrill.cs`.
- **발생 조건:** 6번 인덱스 전동 드릴(사용자 키 7), 또는 같은 분기를 쓰는 상위 장비를 장착한 채 벽 가까이에 접근한다.
- **재현 절차:** ① PlayMode의 `Regression_DrillLimiterMustActuallySeparateDrillMeshFromWall` 실행. ② 실제 `MT14_HandDrill_T3.prefab`을 카메라 기준으로 장착. ③ 카메라를 벽 밖에 둔 상태에서 드릴 끝부분과 겹치는 두께 0.12m 벽 배치. ④ limiter.Resolve 실행. ⑤ MeshCollider와 벽의 ComputePenetration 검사.
- **예상 결과:** 보정된 toolPivot을 따라 드릴 모델도 이동해 벽과 분리된다.
- **실제 결과:** Resolve 이후에도 penetration=true. 카메라가 벽 안에 있는 비정상 조건을 배제한 최종 테스트에서도 실패했다.
- **근본 원인:** slot>=6 분기는 `camera.TransformPoint(.23,-.3,.52)`로 heldTool의 월드 위치를 매번 지정하고 조기 반환한다. limiter가 보정하는 toolPivot 위치가 이 배치에 반영되지 않는다.
- **영향 범위:** 전동 장비 외형·손/접촉 위치의 일관성. 이 테스트만으로 벽 너머 자원 획득을 확정하지 않는다. 드릴 작업에는 첫 Raycast/팁 거리 검사가 별도로 있다.
- **수정 권장:** 전동 장비도 보정된 기준 Transform에서 위치를 계산하도록 배치 경로를 좁게 수정한다. 승인된 손/플레이어 메시와 일반 도구 포즈는 유지한다.
- **수정 전후 검증:** 현재 회귀 테스트가 실패→통과해야 한다. 추가로 T3/T4, 양 측면·바닥·천장, 좁은 공간 장착, 뒤로 물러나기, 실제 유효 채굴 거리와 손 연결을 확인한다.
- **검증 상태:** **재현 완료 · PlayMode 자동화**. 본 씬 수동 플레이 영상은 미확인.

### QA-002 · 가방 내려놓기 위치가 벽 내부일 수 있음

- **심각도:** Medium
- **관련 시스템/파일:** `Assets/Game/Scripts/UI/ForestInventoryUI.cs:54–55`, `Inventory/ForestResourcePickup.cs:13–39`.
- **발생 조건:** 플레이어 전방 1.8m 위치가 벽/건물/두꺼운 장애물 내부일 때 자원 스택을 우클릭한다.
- **재현 절차:** ① 플레이어 전방에 벽을 둔다. ② 실제 UI와 같은 식 `player.position + player.forward*1.8f`으로 Spawn한다. ③ Physics.SyncTransforms 이후 드롭의 FloorPosition이 벽 Collider.bounds 내부인지 검사한다. 자동 테스트 `Regression_InventoryDropMustNotAppearInsideSolidWall`에 포함했다.
- **예상 결과:** 비어 있고 회수 가능한 바닥 위치에만 생성하거나, 공간이 없으면 내려놓기와 가방 차감을 거부한다.
- **실제 결과:** 드롭 기준점이 벽 안에 들어갔다. UI 코드는 생성 후 스택 수를 1개 줄인다. 픽업은 floor 기준 부유를 하며 모델 콜라이더가 꺼져 있어 물리적으로 벽 밖으로 밀려나지 않는다.
- **근본 원인:** 투사 위치에 대한 장애물/지면 검사와 안전한 대체 위치 선택이 없다.
- **영향 범위:** 드롭 가시성과 접근성. 벽 두께·회수 반경에 따라 근처에서 자동 회수될 수도 있다. 영구 소실이나 모든 벽에서의 회수 불가를 확인한 것은 아니다.
- **수정 권장:** 생성 전 가까운 충돌면과 빈 바닥을 검사하고 안전한 위치가 확정된 경우에만 자원을 차감한다. 공간이 없을 때 기존 가방 수량을 보존한다.
- **수정 전후 검증:** 벽 내부 생성 회귀 테스트 통과, 두꺼운 벽/모서리/절벽/지하 경사/가방 가득 참에서 내려놓기·회수 수량 일치 검사.
- **검증 상태:** **재현 완료 · PlayMode 생성 경로 자동화**. IMGUI 우클릭 자체는 이번 테스트에서 보내지 않았다.

### QA-003 · 탑승 중 관리자 이동이 승차 상태를 해제하지 않음

- **심각도:** Medium (Editor 관리자 기능에 한정)
- **관련 시스템/파일:** `Assets/Game/Editor/QA/ForestQaWindow.cs:116–125`, `Scripts/Player/ForestPlayerController.cs`의 ResetPosition, `Scripts/World/ForestVehicle.cs:131–133,163`.
- **발생 조건:** 차량 탑승 중 관리자 창의 바로 이동/좌표 이동 기능을 사용한다.
- **재현 절차:** ① 임시 PlayMode 씬에서 플레이어를 mounted 상태로 구성하고 보행 CharacterController를 끈다. ② 관리자 창을 표시하지 않고 실제 Teleport 핸들러를 호출한다. ③ 목적지 도착을 확인한다. ④ 차량의 LateUpdate/FollowRider를 실행한다. 테스트 `Regression_AdminTeleportMustReleaseMountedVehicle` 사용.
- **예상 결과:** 안전하게 하차 후 목적지로 이동하거나 차량을 포함한 일관된 이동 정책을 적용한다.
- **실제 결과:** 목적지로 이동한 뒤에도 `player.vehicle`가 남았다. FollowRider가 다시 좌석 위치를 적용한다. ResetPosition은 플레이어 CharacterController도 다시 활성화한다.
- **근본 원인:** 관리자 Teleport는 player.ResetPosition만 호출한다. 광산 ReturnToEntrance에 있는 ReleaseRider와 같은 탑승 상태 정리 단계가 없다.
- **영향 범위:** 관리자 이동 결과와 탑승/보행 물리 상태. 일반 배포 게임에는 EditorWindow 코드가 포함되지 않는다.
- **수정 권장:** 착지 가능 여부를 먼저 검증한 후 기존 ReleaseRider를 사용하고 이동한다. 실패한 목적지는 기존 탑승 상태를 유지한다.
- **수정 전후 검증:** 회귀 테스트 통과, 자전거/굴착기 각각 정상 이동·막힌 목적지 거부·손 표시·도구·하차 후 보행 검사.
- **검증 상태:** **재현 완료 · PlayMode 핸들러 자동화**. 실제 F8 창 클릭/OS 입력은 하지 않았다.

### QA-004 · 유한하지만 월드 범위를 벗어난 저장 좌표가 통과함

- **심각도:** Medium (손상/수정된 저장 데이터 경계)
- **관련 시스템/파일:** `Assets/Game/Scripts/Save/ForestCheckpoint.cs:184–188,197`, 적용 위치 `154,159`.
- **발생 조건:** 나머지 형식이 유효한 저장 데이터에서 플레이어 또는 드롭 좌표가 매우 큰 유한 값으로 바뀐다.
- **재현 절차:** ① 유효한 Data 구성. ② position을 `(1e20,1e20,1e20)`으로 지정. ③ ForestCheckpoint.Validate 호출. 테스트 `Regression_SaveMustRejectExtremeFiniteCoordinates` 사용.
- **예상 결과:** 지원 월드/안전 좌표 범위를 초과하면 현재 게임을 바꾸기 전에 거부한다.
- **실제 결과:** Validate가 true를 반환했다. NaN/Infinity는 거부하지만 큰 유한 좌표는 통과한다.
- **근본 원인:** ValidPosition이 세 성분의 유한성만 검사한다. 차량 상태에는 별도 크기 제한이 있으나 플레이어/드롭에는 없다.
- **영향 범위:** 잘못된 파일의 로드 허용 경계. Apply 코드가 이 좌표를 ResetPosition/Spawn에 전달하는 경로는 확인했지만, `1e20`으로 실제 물리 월드를 실행하거나 정상 세이브가 자연 발생적으로 손상되는 상황은 재현하지 않았다.
- **수정 권장:** 기존 지하·차량 저장을 포함하는 월드 안전 범위를 정의하고 플레이어/드롭 모두 검증한다. 거부는 ResetRun 이전에 유지한다. 정상 구버전 좌표를 과도하게 제한하지 않아야 한다.
- **수정 전후 검증:** 회귀 테스트 통과, 맵 경계·최심부·차량 좌석·구버전 정상 좌표 허용, 과도한 양/음 좌표 거부와 현재 상태 보존 검사.
- **검증 상태:** **재현 완료 · EditMode 검증 함수**. 비정상 좌표를 실제 본 씬에 Apply한 결과는 미검증.

### QA-005 · 잘못된 자원 ID가 가방에 들어가고 UI 이름/색 조회에서 예외 발생

- **심각도:** Low (비정상 런타임 데이터/API 입력)
- **관련 시스템/파일:** `Assets/Game/Scripts/Inventory/ForestResourceInventory.cs:15–20,43–46`, UI의 Name/ColorOf 호출부.
- **발생 조건:** Inspector/향후 관리자 기능/다른 호출 코드가 enum 범위를 벗어난 자원을 Add에 전달한다.
- **재현 절차:** ① 빈 가방에 Add((ForestResource)999,1). ② Name((ForestResource)999) 또는 ColorOf((ForestResource)(-1)) 호출. EditMode `Regression_BagMustRejectUnknownResourceId`와 별도 Unity 직접 호출 증거 참조.
- **예상 결과:** 입력을 거부하고 가방/UI 상태를 유지한다.
- **실제 결과:** Add는 1을 반환해 스택을 생성했다. Name999와 ColorMinus1은 각각 IndexOutOfRangeException을 발생시켰다(호출에서 catch하여 본 씬을 손상하지 않음).
- **근본 원인:** Add의 enum 범위 검증 누락과 표시 함수의 직접 배열 인덱싱.
- **영향 범위:** 비정상 데이터가 생성된 런타임 가방 표시·저장. 저장 파일의 자원 ID는 Validate에서 이미 거부하므로 잘못된 저장 ID가 그대로 Load된다고 보고하지 않는다. 정상 자원만 쓰는 현재 경로에서 자연 발생은 미확인이다.
- **수정 권장:** Add의 경계에서 ID를 검증하고 표시 함수도 안전하게 실패하도록 한다. 전체 자원 데이터 구조 변경은 불필요하다.
- **수정 전후 검증:** 회귀 테스트 통과, -1/20/999 및 정상 0~19에 대해 추가·이름·색·판매가·저장 일관성 검사.
- **검증 상태:** **재현 완료 · EditMode + Unity 직접 예외 호출**.

### QA-006 · 완료 작업 수가 int 최댓값에서 음수로 오버플로함

- **심각도:** Low (극단 경계값)
- **관련 시스템/파일:** `Assets/Game/Scripts/Economy/ForestWallet.cs:29`, `Core/ForestGameSession.cs` CompleteJob, `Mining/ForestDigCell.cs`, `Save/ForestCheckpoint.cs:190`.
- **발생 조건:** 정상 형식으로 허용되는 jobs=int.MaxValue 상태에서 작업을 한 번 완료한다.
- **재현 절차:** Restore(0,0,int.MaxValue) → RecordCompletedJob(). 테스트 `Regression_JobCounterMustNotOverflowNegative` 사용.
- **예상 결과:** 카운터를 포화시키거나 안전하게 처리해 0 이상을 유지한다.
- **실제 결과:** CompletedJobs가 `-2147483648`로 바뀌었다.
- **근본 원인:** `CompletedJobs++`에 오버플로 보호가 없다. 돈의 CreditSale에는 이미 별도 보호가 있다.
- **영향 범위:** 작업 통계 표시와 이후 체크포인트 검증. 음수 jobs는 Validate가 거부하므로 해당 상태에서는 저장이 거부될 수 있다. 정상 플레이로 21억 회에 도달하는 현실적인 빈도는 매우 낮다.
- **수정 권장:** 카운터 증가를 포화 연산 등으로 제한한다. 저장 포맷/기존 저장 ID 변경은 필요 없다.
- **수정 전후 검증:** int.MaxValue-1 → 최댓값 → 추가 작업, 정상 작업 완료, 부채/돈 불변과 저장 가능 여부 검사.
- **검증 상태:** **재현 완료 · EditMode**. 21억 회 반복 플레이를 수행한 결과가 아니다.

### QA-007 · 10FPS 미만에서 차량 이동 시간이 잘려 속도 배율이 깨질 가능성

- **심각도:** Low (성능 저하 상황에서의 기능 문제)
- **관련 시스템/파일:** `Assets/Game/Scripts/World/ForestVehicle.cs:113,135–142`.
- **발생 조건:** 탑승 상태에서 Time.deltaTime이 0.1초를 초과한다.
- **재현 절차:** 독립 실행/개발 빌드에서 vSync와 프레임 제한을 통제하고 약 5FPS로 설정 → 평탄하고 빈 곳에서 10초간 W 주행 → 실제 경과 시간·처리 delta·변위를 기록하고 정상 프레임과 비교한다. 이번에는 실행하지 않았다.
- **예상 결과:** 낮은 프레임에서도 충돌 안전성을 유지하며 실제 게임 시간에 대한 속도 배율을 보존한다.
- **실제 결과:** 런타임 측정 없음. 코드상 Update는 delta를 최대 0.1초로 줄이고 Drive는 그보다 큰 입력을 거부한다. dt=0.2초인 5프레임은 1초 동안 총 0.5초만 적분한다. 장애물 없는 조건의 수학적 예상 이동률은 정상의 약 50%다.
- **근본 원인:** 큰 delta를 여러 작은 단계로 처리하지 않고 초과 시간을 버린다.
- **영향 범위:** 자전거/굴착기 주행·중력. 붐 관절은 원래 Time.deltaTime을 사용해 본체와 시간 처리도 달라진다. 실제 현재 게임이 5FPS로 저하된다는 주장은 아니다.
- **수정 권장:** 안전한 시간 소단계 처리 또는 물리 틱 기반 이동 중 최소 변경을 선택한다. 한 번의 큰 Move로 바꿔 충돌 안전성을 잃지 않아야 한다.
- **수정 전후 검증:** 5/10/30/60FPS 같은 시간의 주행 거리 비교, 회전·중력·버킷 충돌 및 E 하차 검사.
- **검증 상태:** **정적 분석 의심**. 실제 제한 FPS 주행 재현은 추가 QA.

## 7. 심각도별 통계와 수정 우선순위

| 심각도 | 자동 재현 완료 | 정적 분석 의심 | 합계 |
|---|---:|---:|---:|
| Critical | 0 | 0 | 0 |
| High | 0 | 0 | 0 |
| Medium | 4 | 0 | 4 |
| Low | 2 | 1 | 3 |
| **합계** | **6** | **1** | **7** |

### 우선 수정 TOP 10 요청에 대한 현재 목록

등록 결함은 7건이므로 아래 7건 전체를 우선순위순으로 제시한다. 아래 예상 영향은 수정 설계 시 재검증 범위를 뜻하며, 아직 코드는 수정하지 않았다.

| 순위 | ID | 이유 / 예상 영향 범위 | 필요한 확인 |
|---:|---|---|---|
| 1 | QA-002 | 일반 조작에서 드롭 접근성 저하 가능. 가방 UI·픽업 생성 위치에 한정 | 내려놓기 성공/실패별 수량, 지형·벽·절벽 |
| 2 | QA-001 | 전동 장비의 핵심 접촉 표현 불일치. 장비 배치와 limiter 직접 의존부 | T3/T4·일반 도구 포즈·실제 작업 팁 |
| 3 | QA-004 | 저장 신뢰 경계를 보완. 플레이어/드롭 위치 검증부 | v1/v2 정상 지하·차량 저장 호환 |
| 4 | QA-003 | 이후 관리자 QA 결과를 오염시킴. Editor Teleport와 탑승 해제 | 자전거/굴착기, 실패 목적지의 상태 보존 |
| 5 | QA-005 | 관리자 도구 추가 전에 자원 입력 경계를 보강 | 정상 20종, 잘못된 ID, UI/판매/저장 |
| 6 | QA-007 | 우선 프레임 제한으로 재현한 뒤 수정 여부 확정 | 낮은 FPS 거리와 충돌·중력 |
| 7 | QA-006 | 극단 입력에서도 저장 가능한 상태 보존 | 최대 카운터·정상 완료·저장 |

결함 수정과 별도로 우선 필요한 QA 게이트는 ① 본 씬 시작→판매/업그레이드→광산→양 엔딩→재로드의 전체 플레이, ② 독립 빌드의 프레임/메모리 장시간 측정, ③ 해상도/초점/빠른 UI 전환 회귀다. 이 세 항목은 미확인 버그로 집계하지 않았다.

## 8. 예외·빠른 조작 검사 정리

| 상황 | 결과/근거 |
|---|---|
| 같은 stroke 반복, 완료 대상 재타격 | 작업 규칙 테스트 통과. 진행/작업 수 추가 증가 없음 |
| 가방 가득 참, 드롭 일부 수용 후 반복 줍기 | 잔여 수량 보존과 중복 획득 방지 통과 |
| 같은 자원 반복 판매/구매 | 판매 재요청 0, 이미 산 도구 재구매 거부 통과 |
| int.MaxValue 판매/추가/상환 | 보유 수량/가방 수용량/현금·부채로 제한. 재화 오버플로 판매는 아이템 제거 전 거부 |
| 음수 요청 | 가방 제거·판매·상환·음수 현금 신용 처리 경계 확인. 음수 구매 설정값은 별도 정책 확인 필요 |
| 도구 전환 중 다른 작업 호출 | 잘못된 도구 작업 거부, 진행도 보존 통과. 화면 입력 동시성은 추가 검사 |
| Pause 중 작업 | 작업 진행 거부 통과. 실제 메뉴 열기와 이동 Update가 같은 프레임인 경우는 미검사 |
| 퀘스트 아이템 부족/전달 연타 | 부족 시 소모 없음, 완료 후 재소모 없음 통과 |
| null bag / 미래 버전 / NaN / 음수 돈 | 저장 검증에서 거부 통과 |
| 본 파일 손상 / 백업 유효 | 이전 저장으로 복구 통과. 두 파일 모두 손상된 경우의 사용자 화면은 미검사 |
| 존재하지 않는 파일 | 예외 없이 false 반환 통과 |
| 저장 중 디스크 잠금·권한 오류·강제 종료 | try/catch/atomic 교체 코드 검토만 수행. 실제 장애 주입 미수행 |
| 씬 전환 직전 저장 | 현재 플레이 흐름에 일반 씬 전환 기능이 없음. 향후 구현 시 통합 검사 |
| 실제 물리 충돌 중 장비·E·I·Esc 동시 입력 | 수동/프레임 통합 QA 필요. 개별 테스트 통과로 전체를 정상 판정하지 않음 |

## 9. 성능 및 안정성

### 9.1 실제 측정

백그라운드 Editor에서 UI 자원 표시 함수를 100회 예열 후 각 10,000회 직접 호출했다. `Profiler.GetMonoUsedSizeLong()`의 관측 관리 힙 증가량은 다음과 같다.

| 측정 | 관측 증가량 |
|---|---:|
| 대조군 byte[1,048,576] | 1,052,672 bytes |
| ForestResourceInventory.Name ×10,000 | 1,949,696 bytes |
| ForestResourceInventory.ColorOf ×10,000 | 3,723,264 bytes |

근거: [performance-heap.json](Verification/QA20261115/performance-heap.json).

이 수치는 Editor의 힙 증가량이며 호출당 정확한 GC.Alloc, 빌드 할당량, 프레임 시간으로 환산할 수 없다. `GC.GetAllocatedBytesForCurrentThread()`는 양성 대조군에서도 0을 반환해 이번 환경의 계측값으로 사용하지 않았다. 최초의 0 결과를 ‘할당 없음’으로 해석하면 안 된다. GC 비활성화 방식은 Editor 미지원 예외로 실행되지 않았으며 최종 GCMode는 Enabled다.

코드상 Name/ColorOf는 호출마다 배열을 구성한다. 가방·상점·자원 아이콘처럼 반복 조회되는 경로에 대해 작은 정적 테이블 캐시를 우선 검토할 수 있다. 실제 버벅임이나 누적 메모리 누수로 확정하지 않았다.

### 9.2 정적 성능 권장 사항

| 우선 | 위치 | 관찰과 권장 | 아직 측정하지 않은 것 |
|---|---|---|---|
| 1 | Inventory.Name/ColorOf | 반복 배열 생성. 값이 고정된 테이블 재사용 검토 | 실제 UI 화면별 GC/프레임 영향 |
| 2 | UI/ForestHUD + World/ForestInteractionFocus | OnGUI에서 여러 Focused 조회, RaycastAll 배열·정렬 반복. 동일 프레임의 시선 대상 공유 검토 | 프레임당 실제 호출·물리 시간 |
| 3 | World/ForestVehicle | 탑승 Update마다 idle 상태에도 ClearAt/Overlap 배열, 주행 BoxCastAll·LINQ. 입력/회전 변화에 맞춰 최소 검사 검토 | 실제 탑승 물리 CPU와 GC |
| 4 | Mining/ForestPoweredDrill | Update와 LateUpdate에 GetComponentsInChildren Transform 배열/팁·그립 탐색. 장비 변경 시 앵커 캐시 검토 | 장비별 자식 수·할당 부하 |
| 5 | Tools/ForestToolContactLimiter | NonAlloc 96 버퍼·여러 분리/스윕 단계. 접촉 밀집 구역을 따로 계측 | 버퍼 포화 여부·최악 프레임 시간 |
| 6 | Tools/ForestImpactFeedback, Inventory/ForestResourcePickup | 타격 파편/드롭 Instantiate·Destroy. 파편은 상한 80개로 제한됨. 실제 부하 확인 후 풀링 여부 결정 | 대량 드롭·굴착 연속 작업 |
| 7 | Seasons/ForestSeasons | 계절 변경 시 씬 재질 목록/배열 처리. 매 프레임 전체 교체는 아니므로 계절 경계만 프로파일 | 계절 변경 순간의 프레임 스파이크 |

Renderer 6,581개와 Collider 1,473개가 동시에 보이거나 활성 검사에 모두 참여한다는 뜻은 아니다. LOD/컬링/배치·그림자·CPU/GPU 시간을 함께 측정하기 전에는 대규모 자산 삭제나 구조 변경을 권하지 않는다.

확인한 수명 관리: 픽업 소유 재질 파괴, UI 생성 텍스처 5종 OnDestroy 정리, ImpactFeedback 생성 AudioClip 정리, InputAction 복제본 OnDestroy 정리, 표지판/관리자 이벤트 해제. 장시간 누수 검증은 수행하지 않았으므로 ‘누수 없음’ 판정은 내리지 않는다.

### 9.3 콘솔

최종 게임 콘솔 error 조회는 0건이었다. NUnit의 재현 실패는 위 결과에 별도로 기록했다. 검사 도구의 지원되지 않는 GC 설정 시도는 계측 실패로 분류했고 게임 예외/결함 통계에 포함하지 않았다.

## 10. 미구현 / 향후 QA 필요

아래 항목은 현재 버그 수에 포함하지 않는다.

| 항목 | 현재 상태 / 다음 구현 후 검사 |
|---|---|
| A Game About Digging A Hole식 작은 단위 굴착 | 현재는 고정된 52개 큰 지층 face를 내구도로 여는 방식. 작은 셀/표면 변형·광물 혼합 굴착은 향후 구현 |
| 간단한 대각선 하행 땅굴 | 현재 작성된 경사 동선에 굽은 구간이 있음. 요청한 단순 동선 변경은 미적용 |
| HUD 장비 3칸 / 삽 업그레이드 동일 칸 교체 | 현재 8슬롯·키 1~8. 슬롯 표시/도구 등급·소유·세이브 호환 설계 후 구현 필요 |
| 관리자 여러 도구 지급/사용·퀘스트 스킵 | 현재 F8 Editor 전용 시간 배속·낮/밤·좌표/지역 이동. 요청한 확장 기능 미구현 |
| 월드별 별도 저장 슬롯 | 현재 제품/스토리 v1/v2 단일 체크포인트와 백업. 월드 ID·다중 슬롯 선택은 없음 |
| 지역별 난이도/지역 시세 | 장비 등급·계절·전역 일별 시세는 있으나 별도 지역 경제/난이도 시스템은 확인되지 않음 |
| 사용자 설정 화면·키 재설정·설정 영구 저장 | uiScale/reduceMotion 등 Inspector 값은 있으나 완성된 일반 사용자 설정 메뉴는 확인되지 않음 |
| 씨앗 심기·생장 전체 루프 | 현재 작성된 작물의 계절별 수확 규칙이 중심. 별도 재배 루프는 향후 확인/구현 |
| 일반 플레이 씬 전환 | 현재 단일 씬. 다중 씬 진입/데이터 유지 QA는 해당 기능 구현 후 필요 |

참고 자료는 공식 [발매일 트레일러](https://www.youtube.com/watch?v=4pCvvyzFlXA), [발표 트레일러](https://www.youtube.com/watch?v=P-Ys4PRZxsw), [Steam 게임 소개](https://store.steampowered.com/app/3244220/A_Game_About_Digging_A_Hole/)를 찾았다. 공식 소개의 채굴→판매→장비 업그레이드 흐름은 참고할 수 있다. YouTube 영상 프레임을 직접 재생·분석한 결과는 없으므로 정확한 굴착 단위/메시 알고리즘을 영상으로 검증했다고 표시하지 않는다.

## 11. 추가 실제 플레이 및 출시 전 검사

1. 본 씬에서 새 게임→주민 요청→벌목/채집→판매→곡괭이/드릴 구매→E 차량 승하차→광산 최심부→각 엔딩→계속하기를 실제로 진행한다. 이전 날짜의 통과 기록은 이번 플레이 결과로 합산하지 않는다.
2. 분수 저장, 침대 수면 중 연타, 저장 직후 종료, 로드 반복, v1 원본 파일을 복사한 안전한 경로에서의 실제 Apply, v2 파손·복구·탑승 상태 복원을 검사한다.
3. 이동하면서 I/E/Esc/J/숫자키/좌우 클릭을 겹쳐 입력하고 한 프레임의 메뉴 전환·장비 상태를 기록한다. 단축키와 UI 프롬프트의 우선순위가 일치하는지 확인한다.
4. 도구의 벽/바닥/천장 접촉, 양손 그립, 빠른 시점 회전, 좁은 틈 장착·교체, 완료한 오브젝트가 파괴되는 순간의 재입력을 검사한다.
5. 광산 전체 경사/모듈 연결부, 자전거·굴착기 차체/버킷 충돌, 하차 후보가 모두 막힌 경우와 해제 후 복구, 외곽 경계 복귀를 검사한다.
6. 1280×720, 1920×1080, 2560×1440, 4:3, 울트라와이드, 창 크기 변경에서 가방/상점/기록/엔딩/한글 텍스트와 버튼 실제 클릭 영역을 확인한다.
7. 창 초점 이탈/복귀와 커서 캡처, 관리자 창 종료, 가방/대화/상점 이동 잠금, 컨트롤러 입력을 확인한다.
8. 독립 실행 개발 빌드에서 CPU/GPU 프레임 시간, GC.Alloc, 드로우콜, 메모리 사용량을 기록한다. 일반 이동·연속 굴착·대량 드롭·계절 변경·긴 세션을 구분한다. 평균 FPS와 p95/p99 프레임 시간을 함께 남긴다.
9. 저장 실패(잠금/권한/공간 부족)와 강제 종료를 별도 테스트 경로에서 주입하고 원본/백업/현재 런타임 상태가 보존되는지 확인한다.

## 12. 문서·검사 유지보수 권장

- `Assets/Game/README.md:9`는 1~3키, `:18`은 저장 v1로 안내하지만 현재 실행 코드는 1~8키와 v2/구버전 fallback을 사용한다. 최신 기능 안내를 동기화해야 한다. 게임 결함 통계와 분리한 문서 불일치다.
- 새 3칸 HUD를 구현하더라도 기존 저장의 8개 소유 비트/선택 ID를 바로 재번호화하지 말고 호환 정책부터 정해야 한다.
- 이번 테스트 어셈블리는 `TestAssemblies`로 구분했고 런타임을 새 asmdef로 옮기지 않았다. 테스트는 Assembly-CSharp 타입을 reflection으로 참조하므로 타입/필드 이름 변경 시 하네스도 함께 확인해야 한다.
- 실제 수정 착수 시 해당 파트와 직접 의존부만 바꾸고, 여기의 실패 재현 테스트를 먼저 통과시킨 뒤 필요한 플레이 회귀만 수행한다. 전체 월드 재생성·과거 설치 코드 실행·전체 모델 재출력은 필요하지 않다.

**최초 QA 단계의 산출물은 분석과 재현 테스트다. 이후 승인된 결함 수정 결과는 다음 13절에 기록한다.**

## 13. 수정 적용 및 회귀 검증 결과 · 2026-11-15

사용자의 “이제 다 수정” 요청에 따라 QA-001~007을 현재 Unity 실행 코드에 수정했다. **최종 자동화 52개가 모두 통과했으며, 등록 결함 7건의 수정 경로가 회귀 테스트를 통과했다.** 아래 1~12절의 발견 내용과 실패 결과는 수정 전 기록으로 보존한다. 화면 직접 플레이와 독립 빌드 성능의 추가 QA 필요 상태는 유지한다.

### 13.1 적용한 수정

| ID | 수정 내용 | 수정 후 검증 |
|---|---|---|
| QA-001 | T3/T4 heldTool을 충돌 보정된 toolPivot 기준으로 배치. 자유 공간의 기존 카메라 오프셋은 유지 | 실제 T3·T4 프리팹 각각 초기 포즈 일치, 얇은 벽 밖의 카메라, 5회 반복 Resolve 후 MeshCollider 관통 없음 |
| QA-002 | InventoryUI.DropOne에서 전방 공간·바닥·지면 경사·착지 공간을 먼저 검사. 생성이 성공한 경우에만 1개 차감 | 벽 앞/바닥 없음에서 드롭 거부 및 수량 보존. 빈 바닥에서는 1개씩 생성하고 0개에서 반복 요청 중지 |
| QA-003 | 관리자 Teleport가 착지 가능성을 확인한 뒤 기존 ReleaseRider(false)로 탑승을 정리하고 이동 | 목적지 도착, vehicle 참조 해제, 다음 FollowRider에서 좌석으로 되돌아가지 않음 |
| QA-004 | 플레이어/드롭 저장 위치에도 차량과 같은 10km 반경의 안전 범위 적용 | 큰 양/음 좌표 및 과도한 드롭 좌표 거부. 정상 지하 좌표/기존 v1 파일/초기 보존 스냅샷 검증 통과 |
| QA-005 | 자원 ID 검증을 추가·수량·수용량 경계에 적용하고 표시 함수에 안전한 대체 이름/색 사용 | -1/20/999/int.MaxValue 거부, 표시 예외 없음, 정상 20종 추가·이름 조회 통과 |
| QA-006 | 작업 수가 int.MaxValue에서 포화하도록 변경 | 최댓값 직전 증가 후 추가 작업을 해도 int.MaxValue 유지 |
| QA-007 | Update의 0.1초 시간 절삭 제거. 유효한 프레임 시간을 최대 0.05초 이동 단계로 나눠 처리 | 두 차량의 1/5/10/30/60FPS에 해당하는 delta로 1초 주행 거리 일치, 0.2초 delta에서 얇은 벽 충돌 유지, 비정상 입력 무시 |

QA-007은 수정 전 기존 시간 절삭을 분리한 동일 물리 경로에서 먼저 재현했다. 5FPS에 해당하는 0.2초 입력 5회의 자전거 변위는 4.675m, 굴착기는 1.225m로 정상 1초 변위의 절반이었다. 수정 후 두 차량 모두 목표 거리(9.35m / 2.45m)를 테스트 허용오차 0.08m 이내에서 만족했다. **이 검사는 프레임 간격을 주입한 실제 CharacterController 경로 검사이며, 독립 빌드를 실제 5FPS로 제한해 CPU/GPU 성능을 측정한 결과는 아니다.**

차량 시간 입력은 한 호출당 1초까지 지원하고 NaN/Infinity/음수·과도한 입력을 거부한다. Unity maximumDeltaTime을 1초 초과로 올리는 경우에는 이 한도를 함께 검토해야 한다. 속도 공식은 자전거=달리기×1.7, 굴착기=걷기×0.7 그대로다.

자원 표시 함수를 안전하게 바꾸는 과정에서 고정 이름/색 배열도 재사용하도록 했다. 동일한 10,000회 예열 후 호출의 관측 관리 힙 증가량은 두 함수 모두 0 bytes였다. 이는 해당 직접 호출의 관측값이며 전체 UI GC나 프레임 성능 통과를 뜻하지 않는다. README의 도구 키 1~8과 v2/구버전 이어받기 안내도 실제 구현에 맞췄다.

### 13.2 최종 테스트 결과

| 실행 | 총계 | 통과 | 실패 | 건너뜀 |
|---|---:|---:|---:|---:|
| EditMode | 31 | 31 | 0 | 0 |
| PlayMode | 21 | 21 | 0 | 0 |
| **합계** | **52** | **52** | **0** | **0** |

- EditMode 최종 job: `416a15654be14ec7a332f41777270c67`.
- PlayMode 최종 job: `c26d3ee803444a1aaab72d3f037457d2`.
- 정상 드롭을 찾는 중간 테스트는 픽업이 테스트 부모의 자식이 아닌 같은 씬의 별도 루트로 만들어지는 점을 반영해 검색 범위만 보정했다. 이 하네스 실패는 게임 결함으로 추가하지 않았다.
- 내려놓기 회귀는 UI와 동일한 공개 DropOne 핸들러를 호출한다. IMGUI 우클릭이나 OS 입력을 보내지는 않았다.
- 최종 콘솔 error 0건. Editor 초점은 다른 앱에 있었고 검증 종료 상태는 Stopped, 본 씬 1개, dirty=false, 연결 검사 OK였다.

검증 증거:

- [EditMode XML](Verification/QA20261115/Fixes/edit-results.xml), [결과 JSON](Verification/QA20261115/Fixes/edit-results.json)
- [PlayMode XML](Verification/QA20261115/Fixes/play-results.xml), [결과 JSON](Verification/QA20261115/Fixes/play-final.json)
- [수정 전 차량 재현](Verification/QA20261115/Fixes/before-play.json)
- [기존 저장·속도·씬·관리 힙 확인](Verification/QA20261115/Fixes/post-verify.json)
- [최종 콘솔](Verification/QA20261115/Fixes/console-errors.json)
- [파일 무결성](Verification/QA20261115/Fixes/final-integrity.json), [게임 코드 변경 diff](Verification/QA20261115/Fixes/fixes.diff)

새 차량 시간 테스트: [ForestQaVehicleTimeTests.cs](Assets/Game/Tests/QA/PlayMode/ForestQaVehicleTimeTests.cs).

### 13.3 변경 범위와 보존 사항

생산 코드 변경은 보고서의 결함에 연결된 7개 스크립트, 문서는 README와 이 보고서다. 해당 테스트 2개를 갱신하고 차량 시간 테스트 1개를 추가했다. 최초 생산 파일 262개와 비교하면 예상한 코드 7개만 달라졌고 나머지 255개는 동일했다. 기존 씬/프리팹/설정의 예상 밖 변경은 없었다. 승인된 플레이어 메시·저장 ID·기존 GUID·패키지를 변경하지 않았다.

`forest-spring-story-v1.json`, `forest-checkpoint-v1.json`은 기존 파일을 쓰지 않고 TryRead로 읽기/검증만 했으며 모두 유효했다. 실제 본 씬 Apply 및 v2 전체 플레이 왕복의 수동 검증은 여전히 남는다. 최초 진행 스냅샷도 변경 후 검증을 통과했고 별도 파일에 그대로 보존돼 있다.

### 13.4 남은 범위

- 이번 수정은 **등록 결함 7건**에 대한 것이다. 작은 셀 광산·장비 3칸/업그레이드 교체·관리자 도구/퀘스트 스킵은 기존 10절의 미구현 항목으로 남는다.
- 본 씬 실제 마우스/키 플레이, 다양한 지형에서 내려놓기와 장비 손 연결의 시각 확인, 해상도별 UI, 독립 빌드·장시간 성능 검사는 이번 백그라운드 회귀로 대체하지 않았다.


## 14. UI 후속 수정 완료 · 2026-11-15

장비 3칸과 하단 NPC 대화 요청을 적용했다. HUD·가방의 장비는 도끼/굴착장비/작업도구 3칸이며 삽 업그레이드는 굴착장비 칸을 교체한다. 가방 장비 칸 우클릭으로 기존 도구를 전환할 수 있다. 숫자키도 1~3으로 맞췄고 기존 저장의 8개 내부 도구 ID는 유지했다.

NPC 대화와 퀘스트는 전체 화면 메뉴 배경 없이 하단 패널로 표시한다. 위쪽 월드는 그대로 보이며 카메라를 변경하지 않는다. 관련 EditMode 7개와 PlayMode 3개가 통과했다. 실제 Game View 캡처에서 대화·퀘스트·3칸 가방을 확인했고 초기 진행을 복원한 뒤 Pause 상태로 뒀다.

[적용 기록·검증·화면 캡처](Verification/UI20261115/README.md)를 참조한다. 10절 및 13.4절의 장비 3칸 미구현 기록은 이번 적용 이전 상태다. 작은 셀 광산과 관리자 확장은 계속 별도 구현 범위로 남는다. 여러 해상도의 시각 검사와 OS 클릭으로 모든 버튼을 조작하는 검증은 수행하지 않았다.


## 15. 전체 후속 작업 진행 · 2026-11-15

자유 채굴·농사·경제 장부·독립 과제·월드 슬롯과 관리자 확장을 진행했다. [현재 구현·검증·남은 범위](WORK_STATUS.md)를 따른다. 앞선 테스트 통과를 최신 통합 QA의 통과로 합산하지 않는다. Unity 응답 중단으로 최종 회귀가 미완료이며 재시작에 대한 구체적 승인을 요청했다.


## 16. 승인 후 본 광산·스토리·지도 통합 QA 완료 · 2026-11-15

본 씬의 연속 지형 적용과 저장을 완료했다. 기존 52개 흙 선단을 숨기고 국소 채굴·실제 깊이 색상/도구 제한을 적용했다. 주민 시나리오/!/?/M 지도·안내를 연결했다. EditMode 53/53, PlayMode 28/28, 마지막 관련 PlayMode 14/14 재검사가 통과했다. 저장 백업 복구와 구형 개통 통로의 신규 광석 충돌을 수정했다.

15절의 승인 대기는 종료됐다. 기존 Windows Unity의 잠금 때문에 격리 프로젝트에서 검증한 씬·생성 에셋을 원본 보존 대조 후 반영했다. [최종 근거와 미검증 범위](Verification/ApprovedResume/README.md), [현재 남은 항목](WORK_STATUS.md)을 따른다. 원래 열려 있던 Unity 화면의 정상 갱신 및 수동 UI/해상도·장시간/빌드 성능을 확인했다고 주장하지 않는다.


## 17. 저녁 광산·퀘스트·지도 수정 완료 · 2026-11-15

사용자 피드백 6건을 수정하고 본 프로젝트에 반영했다. 삽을 기본 곡괭이로 대체하고 구형 삽 저장을 이전했다. 공동 음영/Forward+ 작업등과 입구 외부 지형 제한, 다음 수락 퀘스트 추적, NPC 입체 메시 !/?, 실제 탑뷰 지도를 적용했다.

통합 EditMode 58/58·PlayMode 28/28 이후 영향받은 최종 EditMode 12/12·광산 PlayMode 5/5·지도 2/2를 재검사했다. 실제 16:9/4:3 Game View, 퀘스트 1장 완료→2장 수락, 굴착/광석/수락 퀘스트의 전체 체크포인트 저장·읽기·Apply 보존을 확인했다. 원본 오브젝트·작업 ID·GUID·승인 플레이어 에셋을 보존했다.

[최종 화면·검증·남은 제한](Verification/EveningFixes/README.md)을 따른다. 지도/표식의 이전 시각 QA 미완료 기록은 이번 확인 이전 상태다. OS 전체 제스처·장시간/빌드 성능과 원본 Windows 잠금 복구는 여전히 별도다.
