# 전방 손잡이 기준 1인칭 모델

참고: 사용자가 제공한 Big Walk 이미지의 둥근 손과 단순한 팔 형태를 바탕으로 만든 새 장갑·소매입니다. 이미지 속 캐릭터 자체를 복제하지 않았습니다.

## 적용 결과

- Blender 원본: `FPG_LeftMitten.blend`, `FPG_RightMitten.blend`, `FPG_SimpleSleeve.blend`.
- Unity FBX: `C:/work/forest/Assets/Generated/Blender/FPG_*.fbx`.
- 모델 프리팹: `Assets/Game/Prefabs/ForwardGrip/`.
- 재질: `Assets/Game/Materials/ForwardGrip/`.
- 플레이어: `Assets/Game/Prefabs/ForestPlayer.prefab`.
- 실제 씬: `Assets/Scenes/Gameplay/ForestPlayground.unity`.
- 기본 손잡이 위치: 카메라 로컬 `(0, -0.29, 0.68)m`.
- 기본 도구 길이 축: 카메라 로컬 `(0, 0.208, 0.978)`, 전방에서 약 12도 위.
- 양손 중심 높이: 16:9, 수직 FOV 70도에서 화면 아래 약 21%.
- 두 손이 손잡이의 좌우 반쪽을 감싸는 닫힌 장갑 메시를 사용합니다. 사실적인 개별 손가락·리깅은 추가하지 않았습니다.
- 손과 도구는 공통 손잡이 자세를 따릅니다. 날의 축 회전은 별도이며, 충돌·반동 중에도 장갑이 손잡이를 따라갑니다. 팔은 카메라 아래의 좌우 원점에서 손목까지 이어집니다.
- 도끼와 개량 도끼는 좌우 베기, 곡괭이·괭이·망치·삽은 수직 휘두르기와 내려치는 타격을 사용합니다.

## 수정 스크립트

- `Assets/Game/Scripts/ForestTwoHandGrip.cs`: 손잡이 기준 장갑과 연결된 소매.
- `Assets/Game/Scripts/ForestToolPresentation.cs`: 전방 기본 자세, 마우스 수동 휘두르기, 공통 충돌·반동, 도구별 날 회전.
- `Assets/Game/Scripts/ForestFirstPersonTool.cs`: 기본 위치와 내리찍기 도구 분류.
- `Assets/Game/Scripts/ForestToolStroke.cs`: 모든 내리찍기 도구의 올리기/내리기 판정.
- `Assets/Game/Editor/ForestTwoHandSetup.cs`, `ForestResourceWorldSetup.cs`, `ForestTradeWorldSetup.cs`: 이전 자세로 되돌리는 생성 기본값 갱신.
- `Assets/Game/Editor/ForestForwardGripSetup.cs`: 모델·재질과 실제 씬·프리팹 적용.

기존 장갑 모델은 삭제하지 않고 비활성화했습니다. 사용자 변경을 해시로 확인한 뒤 수정했으며, 수정 전 스크립트·씬·프리팹은 `backup-203342/`에 보관했습니다. 플레이어의 씬 외부 게임 참조를 프리팹에 복사하지 않도록 프리팹과 씬에 각각 적용했습니다.

## 검증

검증은 임시 additive 씬에서 수행했습니다. 테스트 종료 후 임시 씬을 닫아 `ForestPlayground`만 로드된 편집 상태로 복원했으며, 씬의 미저장 변경은 없습니다.

| 검증 | 통과 |
|---|---:|
| 신규 자세·6개 도구 교체·4개 시점·휘두르기·클리핑·실제 메시 충돌·반동·접촉 타격·씬 연결 | 397 |
| 기존 컴포넌트·접촉·상점 게임 흐름 | 71 |
| 인벤토리·20회 작업·드롭·NPC | 37 |
| 판매·구매·경제 | 19 |
| 실제 플레이 모드의 6개 도구 교체·휘두르기·그립 | 6 |
| 합계 | 530 |

재실행 코드와 보고서는 이 폴더의 `verify.cs.txt`, `regression.cs.txt`, `prepare_play.cs.txt`, `capture_play.cs.txt`, `cleanup_play.cs.txt`, `*-verification.json`, `Forest*Verification.json`에 있습니다.

스크린샷은 실제 플레이 모드의 임시 플레이어 카메라에서 1280×720으로 렌더링했습니다. `tool-0` 도끼, `tool-1` 곡괭이, `tool-2` 괭이, `tool-3` 망치, `tool-4` 삽, `tool-5` 개량 도끼이며 각각 `-rest.png`와 `-swing.png`가 있습니다. `look-down-rest.png`는 아래를 보는 기본 자세입니다. 카메라 캡처이므로 화면 위 UI는 포함하지 않습니다.

실행 파일은 재빌드하지 않았습니다. 기존 실행 파일에는 변경이 반영되지 않으며, Unity Editor 프로젝트에 적용된 상태입니다. 독립 실행 파일에서의 수동 플레이와 전체 작업장 순회는 확인하지 않았습니다. 기존 Unity AI 생성기의 NoSubscription 오류는 남아 있으며 이번 손 모델과 별개입니다.
