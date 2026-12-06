# 수확 후 밭 충돌·도구 접촉 이펙트 · 2026-12-01

실제 Unity 프로젝트 `C:/work/forest`의 최근 추가 할 일 두 항목을 처리했다. 원본/기존 meta 백업: `C:/Users/pkt10/ForestCropEffects20261201/backup`.

## 수확 후 보이지 않는 벽

실제 씬의 작물 72곳에서 폭6m×높이0.9m×깊이6m인 비 Trigger 작업 콜라이더를 확인했다. `ForestWorkTree`가 수확 후 꺼도 `ForestCropWork.RefreshSeason`이 E 상호작용을 위해 다시 켜므로, 보이지 않는 벽이 남았다.

빈 밭·경작한 밭·성장 중인 밭은 같은 콜라이더를 **바닥 기준 높이4cm**로 조정한다. 폭과 깊이·비 Trigger 판정은 유지하므로 기존 E Raycast 경로를 바꾸지 않아도 된다. 성숙 시에는 저장해 둔 원래 크기·중심으로 복원한다. 수확·파종·상태 불러오기 직후에도 즉시 반영하고 컴포넌트 비활성화 때 원래 크기를 복원해 에디터/재로드에 임시 크기가 남지 않게 했다.

- 실제 작물 오브젝트 사본 + 높이1.8m/반경0.28m/step0.3m 캡슐로 확인: 수정 전 네 상태 모두 왼쪽 경계 x=-3.31m에서 정지. 수정 후 phase0/1/2는 x=-5→+5m까지 통과, E용 레이 타깃도 유지. phase3은 원래 높이0.9m 수확 콜라이더 복원.
- 기존 농사 관련5검사 직접 실행 통과: 하루1회 성장,3일 성장·JSON, 비활성 자식의 부모 Work 연결, 구형 빈 농사 저장/씨앗 복원, 성장 중 부모 콜라이더 상호작용 유지.
- 실제 Play의 작물 사본에서 괭이 수확·보상1회 → E 타깃 → E 경작·파종·물 주기 → 성장 상태와 Work 상태 저장/복원 → 재성장·수확 콜라이더 복원 → 두 번째 수확과 통행 콜라이더 확인. 결과는 `Verification/CropEffects20261201/crop-cycle.txt`.

변경 코드는 `Scripts/Farming/ForestCropWork.cs`, `ForestCropPlant.cs` 두 파일이다. 바닥/지형·씨앗/작물 가격·저장 형식·기존 GUID는 변경하지 않았다.

## Blender 파편과 Unity 파티클

Blender MCP로 새 전용 Scene/컬렉션에 원점 중심 파편2종을 제작했다. 기존 기본 Scene의 Cube/Camera/Light는 유지했다. 자동 전체 내보내기를 끄고 이번 두 컬렉션만 FBX로 출력했다.

| 자산 | 정점 | 삼각형 | Blender 크기(m) | UV/재질 |
|---|---:|---:|---|---|
| ImpactWoodShard | 8 | 12 | 1.00×0.26×0.09 | 각1 |
| ImpactStoneChip | 12 | 20 | 0.843×0.772×0.641 | 각1 |

파티클에서 각각 약4~11cm로 축소해 사용한다. 닫힌 단일 메시, 경계/비다양체/역방향/중복정점/퇴화면0, UV 겹침0. PC 예산 검사 통과. 재질·와이어 다각도 검토, FBX 재가져오기 및 Unity 메시32삼각형·스케일1 검증 완료.

**수용한 QA 경고:** 두 파편은 지면에 놓는 소품이 아니라 중심을 기준으로 회전하는 입자이므로 최저점 z<0 경고만 의도적으로 허용했다.

- Blender 원본·생성 코드·QA·재가져오기 기록: `C:/Users/pkt10/Documents/Codex3D/Models/ToolImpacts20261201/`.
- Unity FBX: `Assets/Generated/Blender/ImpactWoodShard.fbx`, `ImpactStoneChip.fbx`.
- 참조용 프리팹: `Assets/Game/Resources/Effects/ImpactWoodShard.prefab`, `ImpactStoneChip.prefab`.

`ForestWorkEffects`의 기존 먼지·불꽃·잎에 Unity 내장 **Mesh Particle System**3개를 추가했다. 나무는 길쭉한 나무 조각, 광석/돌은 회색 파편과 불꽃, 흙/농사에는 갈색 흙덩이와 먼지가 접촉점·표면 법선에 맞게 튄다. Legacy 지층의 수동 타격·드릴 경로도 연결했다.

`ForestImpactFeedback`의 타격마다 개별 파편 GameObject를 생성/파괴하던 코드를 제거했다. 기존 직렬화 필드는 씬 호환을 위해 남겼다. 총8개 네이티브 시스템을 재사용하며 메시 입자는 시스템당96개로 제한하고 수명은0.30~0.55초다. 자동 emission은 끄고 수동 Emit만 사용한다. 빈 상태에서도 재생 준비가 유지되며, 화면 밖에서도 입자 수명이 끝나도록 했다. 런타임 파티클 재질도 종료 시 정리한다.

검증 과정의 플레이어 복제에서 `ForestMiningLight.Awake`가 이미 있는 Light를 중복 추가하던 오류를 발견했다. 기존 Light를 먼저 조회·재사용하도록 한 줄 보완했고, 재검증에서는 해당 오류가 없었다.

## 실제 검증·재현

Unity MCP 인스턴스 `forest@88d9c3bf535d4dda`, Unity6000.3.11f1.

- `ForestImpactVerification.Start()` 개발 전용 Play 검사: 네이티브 메시/셰이더, 실제 접촉점,2.6초 대기 뒤 재생, 입자 소멸,32회 타격 때 시스템 재생성 없음, 개수 제한 및 스냅샷 통과.
- 기존 `ForestToolInteractionTests`의 실제 InputSystem 입력 경로4메서드 직접 코루틴 실행 통과: 올바른 도구/한 휘두르기/보상1회, 벽 뒤 차단, 동력 드릴의 등급·입력·쿨다운, 곡괭이 준비→괭이 농사. 전체 테스트 러너 통과로 표현하지 않는다.
- 런타임 컴파일 종료0, 최종 Unity Console 오류0. 실제 파티클 이미지3장을 열어 확인했다.
- 기록: `Verification/CropEffects20261201/play-checks.txt`, `wood.png`, `ore.png`, `soil.png`.
- 편집 모드의 통행 검사/농사5검사 재현 코드: `Tools/Checks/CropEffects20261201/`.
- 검증 종료 후 Play 종료. 검사 사본·입력 장치는 정리했고 게임 저장 파일과 원본 씬을 검증용으로 덮어쓰지 않았다.

승인 플레이어 형상, 도구 위치, 기존 타격/보상/드릴 쿨다운, 저장 ID, 기존 meta GUID를 보존했다. 독립 EXE/ZIP 재빌드·장시간 FPS 측정은 하지 않았다.
