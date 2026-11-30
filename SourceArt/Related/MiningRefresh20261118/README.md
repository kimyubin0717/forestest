# 넓은 땅굴 모델 교체 · 2026-11-18

기존 Unity 프로젝트 C:/work/forest 및 기존 Blender 원본을 수정했다. 원형 공동은 길이 48m, 내부 폭 8.2~10m의 직선 땅굴로 교체했다. 경사로·굽은 구간·종점은 폭 8m의 같은 흙벽/각진 어깨 천장 형태로 통일했다. 목재 지지대, 철제 고정부, 등불을 연결하고 위층 바닥 위로 튀어나오던 아래층 지지대는 해당 배치에서만 제거했다.

## 변경 범위

- 기존 FBX/프리팹 10개와 씬의 시각 배치 14개. FBX/프리팹 GUID 20개 유지.
- 기존 EntranceFloor.asset 메시를 제자리 갱신. 바닥의 기존 하강 구멍 유지.
- 광석 20개를 양쪽 벽으로 이동해 통로 확보. 기존 작업 ID 272개, 굴착 ID 52개, 경로/귀환 지점 54개 유지.
- 입구의 Free mining entrance 표식을 통로에서 벽 쪽으로 이동. 기존 컴포넌트 유지.
- 플레이어, 차량, 기록 소유자, 지하 굴착 설정 및 저장 형식 유지. 굴착 가능한 복셀의 초기 빈 공간을 넓히는 변경은 하지 않았다.

## 기존 Blender 원본

- ../Models/RoundMine20261105/RoundMine.blend
- ../Models/SlopedMine20261114/SlopedMine.blend
- ../Models/MissingModels20261114/MissingModels.blend

각 원본의 대상 컬렉션만 수정했다. 이전 형상은 숨김 컬렉션에 보존했다. 별도 Backups 폴더에는 원래 Blender 파일, Unity 씬·모델·프리팹·meta·바닥을 보관했다.

## 모델별 기본 삼각형 수

| 모델 | 기본 삼각형 |
|---|---:|
| RM_CavernShell | 2212 |
| RM_CavernRoof | 656 |
| RM_MineTimbers | 3180 |
| SM14_SlopeEntry_12m | 2324 |
| SM14_SlopeDarkRock_12m | 2324 |
| SM14_SlopeDeep_12m | 2324 |
| MG14_BendLeft_90 | 2664 |
| MG14_BendRight_90 | 2664 |
| MG14_PassingBay_12m | 2324 |
| MG14_TruthRoom_Open | 2068 |

Bevel 평가 후 수치는 각 *-qa.json의 objects에 기록되어 있다.

## 검증 및 수용한 경고

Blender 게임 에셋 QA에서 모든 대상 오류 0건. 재질/와이어 다각도 검토와 Unity 입구·내부 화면 검토 완료. Unity에서 바닥 24곳, 머리 공간 5곳, 광석 접근 20곳, CharacterController 이동 7구간 및 ID/GUID 보존 등을 포함한 61개 검사를 통과했다. 보고서는 unity-visual-checks.json. 전환 부품은 닫힌 연결 성분을 통째로 제거해 열린 절단면을 만들지 않았다.

- UV 중첩: 반복 타일 재질용 의도적 좌표다. 개별 텍스처 베이크용 UV가 아니며, Unity 라이트맵용 2차 UV는 별도 생성했다.
- 맞닿은 뒷면: 벽/천장/바닥을 독립적인 닫힌 모듈과 충돌체로 유지하기 위한 접촉면이다.
- 지면 아래 최저점: 경사와 매립 기초의 의도된 형상이다.
- 평면 n-gon 16개: 변형되지 않는 바위 받침의 Bevel 캡이며 FBX 출력 시 삼각형으로 변환된다.

전체 게임 테스트, 장시간 플레이, 모든 깊이의 굴착 플레이 검사는 수행하지 않았다. 이번 변경은 광산 시각 모델과 배치에 한정되며 기존 복셀 굴착 공간 크기는 유지된다.

## 화면

- Unity-Entrance.png
- Unity-WideGallery.png
- Unity-OreAisle.png

Unity 씬: Assets/Scenes/Gameplay/ForestPlayground.unity
위층/경사로 접속부의 배치별 파생 메시: Assets/Game/World/SlopedMine/SurfaceTransition
