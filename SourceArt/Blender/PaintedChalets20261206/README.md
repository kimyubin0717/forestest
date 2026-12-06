# 손그림 스타일 마을 집 12채 (2026-12-06)

- 원본: `PS_Chalets.blend` (시범 집 `PS_Chalet09` + 생성된 `PS_Chalet00`~`12`, 09 제외).
- 생성: Blender에서 `runpy.run_path('build_painted_chalets.py')['run']()`. 집 정보(벽 사각형·처마·용마루·정면·문·색)는 스크립트의 `HOUSES` 표. 값은 `SpringVillage20261104/SpringVillageWorld.blend`의 `COL_Chalet_XX` 메쉬 분석값.
- 색 텍스처: `PaintedStyle20261122/make_neutral_textures.py`가 Unity의 `PS_PlasterNeutral/PS_RoofNeutral/PS_ShutterNeutral.png`를 만든다. Blender 미리보기 재질은 곱하기 노드로 같은 색을 쓰고, 색 값은 재질의 `unity_tint` 속성에 있다.
- 내보내기: 집마다 `Assets/Generated/Blender/PS_ChaletXX.fbx` (브리지와 같은 축·배율, embed_textures 끔). Unity 재질은 이름으로 `Assets/Game/World/PaintedStyle/Materials`에 재매핑.
- 재생성 순서(2026-12-07): ① 원본 PS_Chalet09에 `fix_chalet_gaps.py`(한 번만, 메쉬에 `gap_fix_20261206` 표시) → ② `build_painted_chalets.py` → ③ `build_town_tower.py`의 `run()`(종탑) 후 `trim_house()`(12번 집에서 탑에 묻힌 창 제거). 백업 `Backups/PS_Chalets_before_gapfix.blend`.
- 기록: `C:/work/forest/Verification/CropsAndChalets20261206/README.md`.
