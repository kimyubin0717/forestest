# 광산

지형 데이터: ForestVoxelField → 메시: ForestVoxelMesher → 청크/충돌/저장: ForestVoxelWorld. 입력 연결은 ForestVoxelMining, 입구 배치는 ForestContinuousMine이다. 조명은 ForestMiningLight.Ensure가 게임 시작부에서 연결한다.

표면 음영만 바꾸면 Shaders/Mining/ContinuousGround.shader와 해당 화면을 확인한다. 광산 물리는 ForestVoxelPlayTests 중 바뀐 행동만 검사한다. 지도/NPC 검사는 기본 범위가 아니다.
