# UI 테마·대화 시점·플레이어 집 시범 (2026-11-22)

## UI
- `ForestGameUI.cs`: 숲 마을 공방 테마. 종이 카드·호두나무 잉크는 고정, 계절 강조색만 변화(봄 새싹/여름 숲/가을 수확/겨울 소나무). 모서리 반지름 11→14.
- `ForestHUD.cs`, `ForestMenuUI.cs`: 하드코딩된 남색·라벤더 제거. 대화·생활 과제·축제 탭 모두 `ForestMenuUI.DialogueTop`(y=352/540) 아래에만 그림. 대화 알림은 대화창 바로 위.
- `ForestFirstPersonView.cs`: 대화 중 NPC 얼굴(렌더러 상단 18%, 이름표·표식 제외)을 화면 높이 0.70에 오도록 시점을 부드럽게 맞춤.
- `Resources/UI/Starlight`: planet-0~3(계절 메달), sleep-background(숲속 밤) 이미지 교체. .meta/GUID 유지. 원본: `Documents/Codex3D/Backups/ModelPolish20261122/UI_Starlight`.
- 검사: `ForestUiNoticeTests` 4/4 통과(얼굴 영역 검사 추가). 캡처 `dialogue-naru.png`, `dialogue-naru-tasks.png` — 옆·아래를 보던 시점에서 얼굴 viewport y=0.70으로 맞춰짐.

## 문·맵 정리·작업 이펙트 (같은 날 후속)
- 문: 씬의 `EntryDoor_Hinge`가 열린 각도(270°)로 저장돼 있어 Awake가 열린 상태를 "닫힘"으로 기억함 → 0°로 수정. 문짝 1.46→1.57m, 2.32→2.37m, 힌지를 문틀 가장자리(x 0.73→0.79)로 이동해 틈 6~7cm→1~1.5cm. 문 주변 베벨 축소. `door-sheet.png`(닫힘/열림 안팎).
- 벽 너머 반짝이 점: 농장 표지판 TextMesh가 GUI/Text Shader(깊이 검사 없음)로 집 벽을 뚫고 보이던 것. `World/ForestDepthTestedText.cs`가 씬 로드 시 일반 TextMesh에 Forest/WorldSignText 재질을 적용. NPC 이름표도 사용. `leak-h2.0.png`.
- 떠 있던 물체: 정착 서류 책상 9.5cm, 자전거 11.5cm, 굴착기 9.2cm 내림. 경사면 소나무 50그루(프리팹 오버라이드) 8~41cm 내림. 공중에 떠 있던 방향 안내 글씨 → FEP_31 게시판(종이 메모 재질만 칠판으로) 위 앞뒤 고정 글씨. `directions-board.png`, `float-scan*.txt`.
- 작업 이펙트: `Tools/ForestWorkEffects.cs`(코드 생성 파티클 5종, 오브젝트 생성 없음, 편집 모드 무동작). 벌목(톱밥·계절 잎), 채굴(돌가루·불꽃, 연속 굴착·굴착기 포함), 흙, 경작, 파종, 물 주기, 수확. 연결: ForestImpactFeedback.Emit, ForestVoxelMining, ForestCropPlant. `fx-sheet.png`.
- 광산 입구 언덕: `RoundMine/Models/MineGrassCover.asset`을 같은 에셋(GUID 유지)에 다시 생성. 1.5m 격자 슈퍼타원 돔(H 19m, 둥근 어깨), 가장자리는 지형 45cm 아래로, 입구 구멍+상인방, 터널 막힘 0, 지붕 위 최소 1.64m. 원본 `Backups/ModelPolish20261122/Unity/MineGrassCover.asset`. `mine-new2-sheet.png`.
- 지형 절벽: `COL_SpringTerrain_*` 36개 표시 메시만 법선 평균 복사본(`World/Terrain/SmoothedTiles`)으로 교체(프리팹 오버라이드). 충돌은 원래 FBX 메시. 맵 FBX는 원본 .blend보다 나중 산출물이라 재출력하지 않음. `mine-smooth-sheet.png`.
- 길 교차부: 길 메시를 0.3m 격자로 래스터화 → 반지름 3.2m 모폴로지 닫힘으로 안쪽 모서리 44곳 검출 → 1/4원 패치 `World/Terrain/PathCornerFillets.asset`(씬 `Path Corner Fillets`, 길 재질, 지면+1.8cm). `paths-top-zoom.png`, `tour-after-sheet.png`.

## 길·건물 높이 맞춤, 광산 굴착 (3차)
- 건물 받침: Chalet_09 최대 0.93m 뜸, Chalet_11·12·시청 0.2~0.9m 묻힘 → 건물 둘레 2m 평탄 + 7m 완만 연결로 지형 표시·충돌 메시를 같이 수정(타일 6개, 풀·꽃 메시도 같은 변위). 잔여 3cm 초과 0. 주변 울타리·우편함 등 90개 재안착.
- 길: 원래 VIS_LightVillageLanes 숨김, `World/Terrain/VillageLanesConformed.asset`(0.35m 마칭 스퀘어, 모서리 R3.2m, 지형+2.5cm) 대체. `tour-conform-sheet.png`.
- 드릴: 동력 드릴(슬롯 6·7)은 시점 접촉 제한 제외, 팁 너머 1.2m까지 계속 굴착. 반경 T3 1.0m, T4 2.0m(`ForestVoxelMining.DigRadius`).
- 출구 경사: `ForestVoxelField` 굴착 시 플레이어 발 기준 앞쪽 원뿔/뒤쪽 상승면(26°, 발밑 0.2m) 아래는 부호 거리로 남김 → 매끈한 경사로. 시뮬레이션: T3 2.0m·T4 4.1m 구덩이에서 원위치까지 걸어 나옴(CharacterController 기본 0.3m/45°).
- 끊김: 모양이 바뀐 덩어리만 즉시 재생성, 음영만 바뀐 주변은 프레임당 2개씩 나눠 처리(굴착 1회 23~27ms→14~16ms). 굴착 바닥 계단 오르내림 시 눈높이 SmoothDamp(0.09s).
- 측정: 대화·평상시 대기에서 카메라/도구 흔들림 0(`rec-*.csv`).

## 플레이어 집 (PH_PlayerHouse)
- 원본 `PlayerHouse.blend`에 비파괴 CuteBevel(2분할, 35°)+WeightedNormal. 벽 판은 블록 이음 홈이 생겨 제외.
- 지붕: 처마 7% 확장, 높이 8%, 판 두께 0.16→0.30m, 모서리 0.10m. 바닥·문 위치·문 힌지 유지.
- 내보내기: 모디파이어를 굽고 삼각화한 메시를 원래 이름으로 직접 FBX 출력(Geometry 이름 24개 원본과 일치, 힌지 회전 0 유지). 삼각형 1,840→11,712.
- Unity: MeshFilter/MeshCollider 누락 0, 콘솔 오류 0. 캡처 `player-house-ingame.png`.

## 스타일 시범: 로우폴리 + 손그림 텍스처 + 부드러운 조명
- 남쪽 집(Chalet_09): Blender 새 모델 `Documents/Codex3D/Models/PaintedStyle20261122/PS_Chalet09.blend` → `Assets/Generated/Blender/PS_Chalet09.fbx`(14k tris, 원래 자리 오차 10cm 이내). 원래 렌더러 3개만 숨김, 충돌체 유지.
- 손그림 텍스처 10종(회벽·나무·슬레이트·돌·문·유리·덧창·꽃·잔디·흙길) `Assets/Game/World/PaintedStyle`. 지형 타일 36개 PS_Grass, 길 PS_Dirt.
- 조명: ForestWorldClock 주변광 단색→하늘/지평선/땅 3색, 해 1.5→1.3·그림자 0.72→0.5, 후처리 대비 8→-6·채도 3→10·노출 .08→.14·블룸 .12→.22, MSAA 4x. `pilot-sheet.png`.
