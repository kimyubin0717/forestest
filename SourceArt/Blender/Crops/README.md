# 농장 표시용 작물 7종

밀·옥수수·감자·당근·양배추·토마토·딸기의 성숙한 작물 모델입니다. 참고 사진의 대표 형태와 색만 단순하게 표현했습니다.

- 전체 원본: Source/Crops_7Types.blend
- 개별 원본: 각 작물 폴더의 동일 이름 .blend
- Plant_Body: 줄기와 잎 / Plant_Crop: 수확할 부분
- 미리보기: Previews/Crops_Overview.png
- Unity 적용 완료: Assets/Game/World/SeasonalFarm/Prefabs. 각 프리팹의 ForestCropPlant에서 품목과 수확 계절을 수정합니다.
- 배치: 마을 동쪽 출구 가까이, 농장 중심 X=105. 28×24m 밭 8개와 수확 대상 72개를 정리했습니다.
- 봄: 감자·당근·딸기 / 여름: 밀·옥수수·토마토 / 가을: 밀·옥수수·당근·양배추 / 겨울: 양배추.
- 비제철에는 작물과 수확 충돌을 끄며 수확 판정에서도 차단합니다. 수확물은 가방에 바로 들어가고 가방이 부족하면 수확하지 않습니다.
- 기존 저장 ID와 자원 번호를 유지하고, 옛 9종 시세 저장을 새 13종 목록으로 읽을 수 있게 연결했습니다.
- 확인: Checks/verification.txt. 파종·성장 단계·자동 재생은 이번 작업에 추가하지 않았습니다.

## 2026-12-06 디테일 강화

- 생성 스크립트: Scripts/build_detailed_crops.py (Blender 안에서 `runpy.run_path(...)['run']()`). 기존 메쉬 데이터를 제자리에서 교체합니다.
- 바뀐 점: 부드러운 셰이딩(62° 이상만 각진 모서리), 휘고 가운데가 접힌 양면 잎, 옥수수 알갱이·껍질·수염, 밀 이삭 낟알·까락, 감자 울퉁불퉁한 형태와 눈, 당근 결과 깃털 잎, 양배추 둥근 바깥잎과 감싸는 잎, 토마토·딸기 덜 익은 초록 열매와 꽃받침, 딸기 씨.
- 삼각형 수(줄기+수확부): 밀 1808, 옥수수 1214, 감자 1670, 당근 1776, 양배추 1496, 토마토 1728, 딸기 1698.
- 유지한 것: 메쉬 이름(Plant_Body/Crop.00N), 재질 슬롯 12개, 메쉬별 재질 종류와 첫 등장 순서(Unity 서브메쉬 순서). 프리팹 7개, 렌더러 350개의 재질 순서 일치를 Unity에서 확인했습니다.
- 내보내기: codex_unity_bridge 애드온은 use_triangles=True라 메쉬 복사본 이름이 .007로 바뀝니다. 이 작물들은 이미 삼각형이므로 같은 설정에서 use_triangles=False로 작물별 직접 내보냈습니다.
- 백업: Backups/Crops_7Types_before_detail_20261206.blend, Backups/Individual_before_detail_20261206/, 이전 FBX는 Documents/Codex3D/Backups/CropDetail20261206.
- 미리보기: Previews/Crops_Detail_20261206.png
