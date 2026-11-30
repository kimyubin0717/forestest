# 흰색 캐릭터 리깅·애니메이션 적용

## 보존 기준

승인된 원본 `WhiteBigWalkPlayer.blend`는 수정하지 않았습니다. 원본의 메시 정점, 곡선 제어점, 위치·크기와 재질 색상을 직접 비교해 확인했습니다. SHA-256은 `rig-report.json`, 형상별 기준은 `MODEL_LOCK_HASHES.json`에 기록했습니다.

앞으로 모델의 형태·비율·흰색·검은 눈동자·구형 손을 유지합니다. 시점 수정 요청에는 카메라/FOV/클리핑/뷰 오프셋과 본 자세만 조정합니다. 이 규칙은 이 폴더의 `AGENTS.md`, `MODEL_LOCK.md`와 Unity 프로젝트의 `AGENTS.md`, `Assets/Game/WhiteBigWalk/MODEL_LOCK.md`에 기록했습니다.

## 결과 파일

- `WhiteBigWalkPlayer_Rigged.blend`: 원본을 보존한 리깅 작업본. 전신 16개 본, 1인칭 7개 본.
- Unity 모델: `Assets/Generated/Blender/WhiteBigWalkBody.fbx`, `WhiteBigWalkFirstPerson.fbx`.
- 모델 프리팹과 재질: `Assets/Game/WhiteBigWalk/`.
- 실제 플레이어 프리팹: `Assets/Game/Prefabs/ForestPlayer.prefab`.
- 적용 씬: `Assets/Scenes/Gameplay/ForestPlayground.unity`.
- 런타임 연결: `Assets/Game/Scripts/ForestWhitePlayerAnimation.cs`.
- 적용 도구: `Assets/Game/Editor/ForestWhitePlayerSetup.cs`.
- 수정 전 씬·프리팹·프로젝트 지침: `unity-backup-212054/`.

Blender 자동 내보내기는 꺼뒀습니다. 애니메이션용 FBX만 명시적으로 내보냈으며, 기존 정적 자동 내보내기 설정은 변경하지 않았습니다.

## 애니메이션과 게임 연결

| 구분 | 클립 | 연결 |
|---|---|---|
| 전신 | Idle / Walk / Run | 실제 플레이어 수평 속도로 Blend Tree 구동 |
| 전신 | Jump | 접지 상태와 연결, 루트 모션은 사용하지 않음 |
| 전신 | Wave | Animator의 Wave 트리거로 재생 가능, 새 입력키는 추가하지 않음 |
| 1인칭 | Idle / Walk / Run | 실제 이동 속도로 구동 |
| 1인칭 | Hold | 도구 장착 상태와 연결 |

장착 중 도구 휘두르기는 기존 마우스 입력/타격/충돌 제한을 유지합니다. 흰색 팔의 본을 충돌 보정이 끝난 공통 손잡이 위치에 맞춰 움직이며, 손은 구형 메시를 유지합니다. 구형 손에 손가락을 추가하지 않았습니다. 비장착 상태에서도 흰색 팔·손이 표시됩니다. 전신은 1인칭에서 그림자만 표시해 머리나 몸이 카메라를 가리지 않게 했습니다. 이전 인간형 몸과 장갑 모델은 삭제하지 않고 비활성화했습니다.

## 검증

- 임시 additive 씬에서 리그/클립/구형 손 형태/카메라 각도/6개 도구 교체/휘두르기/메시 충돌/접촉 타격/반동/장착 해제/실제 씬 연결 269개 검사 통과 (`unity-rig-verification.json`).
- 기존 컴포넌트 71개, 인벤토리·20회 작업·드롭·NPC 37개, 거래 경제 19개 검사 통과. 결과는 `C:/Users/pkt10/Documents/Codex3D/ForwardGrip20261102/Forest*Verification.json`에 있습니다.
- 플레이 모드에서 6개 도구의 흰색 리그 그립과 5개 전신 클립 검사 11개 통과 (`unity-play-verification.json`).
- 총 407개 검사 통과. 실제 Unity 프레임을 진행시켜 GPU 스키닝이 반영된 도끼 기본/휘두르기와 전신 기본/걷기 화면을 추가 확인했습니다.
- 확인된 최종 화면: `Unity_Tool_0_Rest.png`, `Unity_Tool_0_Swing.png`, `Unity_Body_Idle.png`, `Unity_Body_Walk.png`.
- `verify_unity.cs.txt`는 새 리그 검증을 재실행하는 코드입니다. 음수 축 보정이 있는 스킨 메시를 검사하므로 BakeMesh(useScale: true)로 변환된 메시와 본 위치를 비교합니다.
- 종료 상태: 편집 모드, `ForestPlayground`만 로드, 임시 씬 제거, 미저장 씬 변경 없음.

실행 파일은 재빌드하지 않았습니다. 독립 실행 파일에서의 전체 수동 플레이는 확인하지 않았으며, 기존 EXE에는 새 캐릭터가 반영되지 않습니다.
