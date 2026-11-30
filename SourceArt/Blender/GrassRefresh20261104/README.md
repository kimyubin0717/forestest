# 풀밭 텍스처 교체 — 2026-11-05

기존의 촘촘한 잔디 그림 대신 부드럽고 대비가 낮은 봄 잔디를 새로 만들어 적용했다. 내장 image_gen 도구를 사용했고 최종 프롬프트는 `generation-prompt.txt`에 보관했다.

- 새 텍스처 원본: `SoftSpringGrass.png`
- Unity 텍스처: `C:/work/forest/Assets/Game/World/NatureQuality/Textures/SoftSpringGrass_20261105.png`
- 적용 재질: `Assets/Game/World/NatureQuality/Materials/NQ_MeadowGrass.mat`
- 해상도 1024, 밉맵 11단계, Trilinear 필터, 이방성 16, 무압축 RGB24.
- 거칠게 보이던 별도 노멀맵과 광택을 제거하고 반복 배율을 조정했다.
- 지형 36개와 장식 풀 메시 1개에 적용된다. 지형 메시와 충돌체는 변경하지 않았다.

`After_Player.png`, `After_GrassClose.png`, `After_Village.png`에서 플레이어 시점, 가까운 풀밭과 마을 전경을 확인할 수 있다. `Before_Player.png`는 이전 잔디 화면이다.

재질을 디스크에 저장하고 다시 불러와 설정을 확인했다. 다른 재질 85개와 보호된 플레이어 파일 74개의 해시가 동일하며, 주민 14명과 채집 대상 258개 ID를 유지했다. 결과는 `verification.json`에 기록했다.

이전 풀밭 재질은 `NQ_MeadowGrass.before.mat`에 보관했다. EXE 재빌드와 장시간 플레이 검사는 하지 않았다.
