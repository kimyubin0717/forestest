# 마을 주민 14명 Unity 적용

`C:/work/forest/Assets/Scenes/Gameplay/ForestPlayground.unity`에 승인된 Blender 주민 14명을 적용했다. 광장, 주택과 여관·공방 주변에 나눠 놓았다.

- 각자 집 주변 반경 1.35~2.7m에서 임의의 지점을 고르고, 초속 0.45~0.63m로 걷다가 1~3초 쉰다. 이 행동을 계속 반복한다.
- 움직일 때 다리와 팔이 교차하고 몸이 조금 움직인다. NPC 전용 관절 피벗을 사용한다.
- 플레이어가 3.2m 이내로 다가오면 멈추고 바라본다. E로 대화할 수 있고, 대화·일시정지·메뉴에서는 배회를 멈춘다.
- CharacterController로 지면과 건물·캐릭터 충돌을 처리한다. 막힌 목표는 다시 고른다. 마을을 횡단하는 경로 탐색은 추가하지 않았다.
- 기존 나루·단·봄 오브젝트와 퀘스트·체크포인트 연결을 유지했다. 나머지 11명은 각자 짧은 인사말을 한다.
- 기존 258개 채집 대상의 저장 ID와 플레이어 보호 파일 74개를 유지했다.

## 파일

- Blender 파생 원본: `VillageResidents_UnityReady.blend`
- 승인된 미리보기 원본: `../VillageNpc14_20261104/VillageNPC14.blend` (변경 없음)
- 개별 FBX 14개: `VR14_*.fbx`; Unity에는 `Assets/Generated/Blender/`로 복사했다.
- Unity NPC 프리팹 14개와 재질: `Assets/Game/World/VillageResidents/`
- 동작: `Assets/Game/Scripts/ForestResidentWander.cs`
- 배치 정보: `placement-report.json`
- Unity 적용 모습: `UnityResidents14.png`와 개인별 PNG 14개

FBX 모델 루트의 축 변환 회전을 유지해야 한다. 임의로 0도로 초기화하면 모델이 기울어진다.

## 검증

- `resident-play-verification.json`: 151개 통과. 14명 모두 이동·보행 피벗·모델 기립·지면·지역 반경을 확인했다. 가까운 플레이어 대기, 대화, 추가 주민 인사, 퀘스트 체크포인트·저장 복원, 일시정지도 확인했다.
- `../SpringVillage20261104/play-verification.json`: 110개 통과. 주요 이동 동선, 3개 채집 장소, 퀘스트 수락·납품·결말·저장 복원을 확인했다.
- 씬을 저장하고 다시 열어 14명 연결과 258개 작업 ID를 확인했다.
- 실제 플레이어 저장 파일 대신 별도 `checkpoint-self-test.json`으로 저장 검사를 수행했다.

이전 씬은 `ForestPlayground.before-residents.unity`, 수정한 기존 스크립트는 `backup/`에 보관했다. EXE 재빌드, GitHub 업로드와 장시간 플레이 검사는 수행하지 않았다.
