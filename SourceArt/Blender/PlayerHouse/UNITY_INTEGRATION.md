# 플레이어 집과 저장

- Unity 프리팹: Assets/Game/World/PlayerHouse/PlayerHouse.prefab
- 마을 배치: (0, 1, -99), 남쪽 빈길 끝. 입구는 마을과 남쪽 울타리 통로를 향함.
- E 문 열기/닫기. 문에 플레이어가 있으면 닫기 차단.
- E 침대에서 자기: 누운 시점에 다음 날 08:00 상태를 자동 저장하고 침대 옆에서 깨어남.
- E 광장 분수대: 시간 변경 없이 저장.
- 주민 저장 버튼과 저장 권한 제거. 기존 저장 형식 v1과 작업 ID 유지.
- 수면/저장: Assets/Game/Scripts/Save/ForestSavePoint.cs, ForestCheckpoint.cs
- 문/조준: Assets/Game/Scripts/World/ForestDoor.cs, ForestInteractionFocus.cs
- 집중 검사: Assets/Game/Editor/PlayerHouse/Checks/ForestHousePlayVerification.cs
- 검증 기록: Checks/verification.txt (30개 통과). 실제 사용자 저장 파일 변경 없음.

Blender 원본 Source/PlayerHouse.blend와 프리뷰 유지. 전체 월드 재생성 및 전체 빌드는 실행하지 않음.
