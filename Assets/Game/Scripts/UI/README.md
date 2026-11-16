# 화면 파트

- 지도: ForestVillageOverlay (지도만 담당, 기존 클래스명은 참조 호환 때문에 유지). 배경: Resources/Maps. 개별 생성 메뉴: Forest/Map/Rebuild top view only.
- 목표 표시: ForestHUD. 실제 과제 상태는 Story에서 읽는다.
- 공통 연결/스타일: ForestGameUI. NPC 표식은 Residents/ForestNpcQuestMarkerSystem에 위임한다.

지도 수정에는 ForestMapInputTests와 지도 좌표/이미지 검사만 선택한다. UI 변경 때문에 광산 재생성이나 전체 QA를 실행하지 않는다.
