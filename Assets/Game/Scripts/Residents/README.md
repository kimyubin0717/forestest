# NPC와 퀘스트 표식

ForestNpcQuestMarkerSystem은 NPC를 찾아 표식을 붙이고, ForestNpcQuestMarker는 개별 3D 모델의 상태/위치를 관리한다. 지도 컴포넌트와 독립적으로 동작한다. 퀘스트 내용/가능 여부는 Story/ForestVillageStory와 ForestQuestProgress가 제공한다.

모델: Resources/QuestMarkers. 생성 도구: Editor/Residents/ForestQuestMarkerSetup. 변경 검사는 ForestPartIsolationTests.MarkersWorkWhenMapIsRemoved와 표식 관련 검사만 고른다.
