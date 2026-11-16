# 객체별 컴포넌트 리팩토링 검증 — 2026-11-01

게임 실행 코드는 `Assets/Game/Scripts`, 연결 도구와 검증 코드는 `Assets/Game/Editor`에 있습니다.
Inspector 연결 표: [REFACTOR_GUIDE.md](../Assets/Game/REFACTOR_GUIDE.md).

## 변경

- 게임 세션에서 인벤토리, 지갑, 상점 거래, 메뉴/슬롯 키 입력을 분리했습니다.
- 도구 획득, 휘두르기 판정, 손/도구 표현을 각각 컴포넌트로 분리했습니다.
- 작업 대상마다 나무/광석/밭/목공/굴착 담당 컴포넌트를 연결했습니다. 공통 진행도와 준비 단계는 기존 ForestWorkTree에 남겼습니다.
- HUD, 핫바, 상점 화면, 메뉴를 UI 자식 오브젝트로 나눴습니다. 기존 IMGUI 표시 방식을 유지합니다.
- 참조 필드에 한글 Header와 Tooltip을 추가하고 씬 연결/검사 메뉴를 만들었습니다.
- 현재 ForestPlayground 씬과 ForestPlayer 프리팹을 연결하고 저장했습니다. PrototypeOre/Soil은 모델 전용 프리팹으로 유지합니다.
- 기존 생성 도구가 작업 대상을 만들 때도 연결 도구를 호출하도록 갱신했습니다.

## 검증 결과

| 확인 | 결과 | 상세 기록 |
|---|---|---|
| Unity 스크립트 컴파일 | 통과 | 게임 소스 경로의 오류 로그 없음 |
| 임시 additive 씬의 통합 검사 | 71개 통과 | [component-refactor-tests.json](component-refactor-tests.json) |
| 실제 물리 접촉 | 통과 | convex 큐브 도구 메시와 대상 Collider, 중복 타격, 오도구, 곡괭이 올림/내림, 무접촉 무진행 |
| 재생 및 준비 상태 유지 | 통과 | 나무/광석/굴착 재생, 밭과 선행 작업 유지 |
| 자연스러운 Play 모드 시작 | 통과 | [component-refactor-playcheck.json](component-refactor-playcheck.json) |
| 연결 도구 두 번 재실행 | 설정 유지·중복 객체 0 | [component-refactor-connections.json](component-refactor-connections.json) |
| 기존 씬/설정 보존 | 통과 | [component-refactor-preservation.json](component-refactor-preservation.json) |

Play 검사는 저장된 실제 플레이어와 Game Systems를 임시 additive 씬에 복제해 수행했습니다.
Start 초기화, 시작 화면, 접지, 도끼 장착, 구매, 상환, 재시작이 통과했습니다.
시작 화면 캡처는 `Captures/component-refactor-title.png`입니다.
검사 후 임시 씬을 닫았고 원래 게임 씬만 열린 편집 모드로 복원했습니다. 저장되지 않은 변경과 누락 스크립트는 0입니다.

작업 대상 200개, 구역 5개, 표지판 7개 및 원래 배치/충돌/보상/가격/초기 부채를 보존했습니다.
기존 스크립트 GUID와 프리팹 override도 유지했습니다.
전체 맵의 장시간 수동 플레이와 Windows 실행 파일 재빌드는 이번 검증에 포함하지 않았습니다.
Unity AI Assistant 패키지의 `NoSubscription` 예외 로그는 별도로 남아 있으며 게임 소스 오류는 발견되지 않았습니다.

수정 전 백업: `C:/work/forest-backups/20261101-component-refactor`.
