# 플레이어 집

단순한 1층 집 모델입니다. 실제로 뚫린 현관과 내부 공간이 있으며 침대, 침대 옆 탁자, 탁자, 의자, 옷장, 서랍장, 러그를 배치했습니다.

- 원본: Source/PlayerHouse.blend
- 외관: Previews/PlayerHouse_Exterior.png
- 내부: Previews/PlayerHouse_Interior.png
- 01_Exterior: 집 전체 / 02_Interior_Cutaway: 앞벽·왼쪽 벽·지붕을 미리보기에서만 숨긴 내부 보기
- 문: 06_AnimatedDoor의 EntryDoor_Hinge. 로컬 Z축 기준 0~90도.
- 애니메이션: 1프레임 닫힘, 30~60프레임 열림, 90프레임 닫힘. 24fps. 저장 시 40프레임으로 문을 열어뒀습니다.
- 입구: 폭 1.6m, 높이 2.4m. 바닥·입구 단차 0.18m. 지붕과 가구는 파트별 컬렉션으로 분리했습니다.
- Blender 모델과 문 애니메이션만 저장했습니다. Unity 배치·충돌체·문 상호작용은 연결하지 않았습니다.
