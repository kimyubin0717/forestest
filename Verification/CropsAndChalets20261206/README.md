# 작물 디테일 강화·마을 집 손그림 스타일 통일 (2026-12-06)

사용자 요청: "밝고 힐링되는 분위기, 건축물·작물 디테일이 부족해서 AI가 조합한 느낌" → Blender로 직접 모델 수정.

## 작물 7종 (농사 파트)
- 원본: `Documents/Codex3D/Models/Crops/Source/Crops_7Types.blend`, 생성 스크립트 `Crops/Scripts/build_detailed_crops.py`.
- 부드러운 셰이딩, 휘고 접힌 양면 잎, 옥수수 알갱이·껍질·수염, 밀 낟알·까락, 감자 눈, 당근 결·깃털 잎, 둥근 양배추 잎, 덜 익은 토마토·딸기, 딸기 씨.
- 작물당 1,214~1,808 삼각형(이전 219~1,260).
- 메쉬 이름·재질 슬롯·서브메쉬 순서 유지 → `SeasonalFarm/Prefabs` 7개, 렌더러 350개 연결·재질 순서 불일치 0. 코드·저장 ID 변경 없음.
- 브리지 애드온의 `use_triangles=True`가 메쉬 이름을 `.007`로 바꾸므로 이번 재출력은 `use_triangles=False`(이미 삼각형)로 직접 출력.
- 캡처: `crops-detail.png`, `farm-tomato-ingame.png`, `farm-cabbage-ingame.png`.

## 마을 집 12채 (마을 장식 파트)
- 11-22 시범 집 `PS_Chalet09`와 같은 손그림 스타일로 나머지 집 00~08, 10~12를 교체. 원본 `Documents/Codex3D/Models/PaintedChalets20261206/PS_Chalets.blend`, 스크립트 `build_painted_chalets.py`.
- 시범 집 메쉬를 원래 집의 벽 사각형·처마·용마루·정면 방향에 맞춰 구간별로 늘림(가로 0.9~1.4배). 사용자 지정 노멀도 같은 변환으로 보정.
- 원래 집 색(SV_*) 유지: 무채색 손그림 텍스처 `PS_PlasterNeutral/PS_RoofNeutral/PS_ShutterNeutral` + 색 재질 10종(`PaintedStyle/Materials/PS_Plaster_*`, `PS_Roof_*`, `PS_Shutter_Blue`). Peach 벽·Slate 지붕·Green 덧창은 원래 PS 재질.
- 씬: `Spring Village and Three Districts` 아래 `PS_Chalet00`~`12`(시범 집과 같은 변환). 원래 `COL_Chalet_XX`·`VIS_ChaletTrim_XX`·`VIS_FlowerBoxes_XX`는 렌더러만 끄고 MeshCollider 유지.
- 원래 자리와의 수평 오차 0.1m 이내, 기단 바닥 지면 0.15m 아래. 집당 14,008 삼각형(13채 합 약 18만).
- 씬 백업: `Documents/Codex3D/Backups/PaintedChalets20261206/ForestPlayground.unity.bak`.
- 캡처: `village-south-before.png` → `village-south-after.png`, `village-main-after.png`. 콘솔 오류·경고 0.

## 건축물 이격(빈틈·튀어나옴) 수정 (2026-12-07)
- 기준 집(PS_Chalet09) 수치 분석: 용마루 덮개가 지붕 위 8cm 떠 있었고 두 지붕판이 꼭대기에서 0.18~0.64m 벌어져 하늘이 보였다. 박공 삼각형 경사가 지붕보다 완만해 꼭대기 쪽에 최대 40cm 빈틈, 벽 위와 박공 사이 14cm 틈. 문짝이 문틀 상자 뒤 6cm에 묻혀 문 텍스처가 안 보였다. 오른쪽 지붕판은 원본부터 면이 안쪽으로 뒤집혀 있었다.
- 수정(`fix_chalet_gaps.py`): 지붕판을 경사 방향으로 늘려 중심에서 만나게 하고 용마루를 지붕에 얹음, 박공 경사·높이를 지붕 아래면에 맞춤, 문짝을 문틀 앞 4cm로, 차양 받침목 2개, 뒤집힌 지붕판 면·노멀 수정, 박공 십자 목재의 같은 면 겹침(깜빡임) 해소. 13채 모두 재생성(집당 14,224 삼각형).
- 마을회관 종탑: 흰 상자 + 12cm 떠 있는 유리판이던 탑을 같은 손그림 재질의 `PS_TownTower`(돌 기단, 목재 기둥·층 띠(12번 집 띠 높이와 일치), 창, 종루 루버, 처마, 모서리 덮개 있는 지붕)로 교체(`build_town_tower.py`, 7,120 삼각형). 탑에 반쯤 잘려 보이던 12번 집 옆벽 창은 창 단위로 제거. 원래 COL_TownHallTower는 렌더러만 끄고 충돌 유지.
- 플레이어 집: 지붕 아래면이 박공보다 약 20cm, 옆벽 위보다 11cm 떠 있어 틈이 보였다 → 지붕 19cm 내림, 박공 꼭대기 4.87. FBX Geometry 이름 24개 동일(임시 삼각화 사본으로 출력), 문 힌지·메쉬 충돌 20개 연결 유지. 원본 백업 `PlayerHouse/Backups/PlayerHouse_before_roofgap_20261206.blend`.
- 광산 입구: 언덕 표면 위로 1~9m 튀어나와 계단처럼 보이던 Mouth rock fill 기둥 44개를 표면+0.25m로 낮춤. 동굴 앞면 뒤 0.4m에 묻혀 안 보이던 "광산" 간판을 앞으로 0.5m 이동.

## 외곽 복귀·지평선 (2026-12-07 확인)
- 이미 구현됨: `World Boundary and Horizon`의 보이지 않는 벽 14개에 닿으면 `ForestBoundaryReturn`이 마을 중앙(0,1.12,-8)으로 이동. Play에서 서쪽 벽(Outer limit 13)으로 이동시켜 (0,1.02,-8) 복귀 확인. 원경 잔디(±3600m)도 있음.
- 보완: 멀리 안개에 묻힌 잔디가 회색 띠로 하늘과 갈라져 끝이 보였다 → 낮 안개색을 하늘 지평선색(0.74,0.89,0.95)으로(`ForestWorldClock`), 하늘 재질 지면색을 같은 색으로. 원경이 하늘로 자연스럽게 이어진다.

## 하지 않은 것
- 플레이어 집 외관 질감 교체(UV 없음), 분수대.
- EditMode 105개 중 3개 실패는 이번 작업 전(12-02~03)부터의 검사: 스토리 개정으로 사라진 "하늘" 대사를 기대하는 검사 1개, 장비 칸 규칙 변경 후 갱신되지 않은 검사 2개.
- 창가 꽃(PS_Flowers)은 계절 팔레트에 없어 겨울에도 분홍으로 남음(시범 집과 동일).
