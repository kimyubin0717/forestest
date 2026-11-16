# 경사 광산과 탈것

현재 연결/조작/검사/남은 범위는 `C:/work/forest/Verification/ForestExpansion20261114.md`를 따른다.

런타임: `Scripts/Mining`(굴착), `Scripts/World/ForestVehicle.cs`(차량), `Scripts/Story/ForestExpedition.cs`·`ForestRecord.cs`(기록/엔딩), `Scripts/UI/ForestExpeditionUI.cs`와 기존 UI, `Scripts/Save/ForestCheckpoint.cs`.

씬 루트는 `Sloped Mine Expansion`이다. 기존 입구/작업 ID/플레이어 메시를 보존한다. 신규 모델 원본은 기존 `Documents/Codex3D/Models/*20261114`에 있고, 이 폴더는 임포트한 프리팹·재질·입구 바닥 절개 메시다. 수정은 필요한 파트와 직접 연결만 한다.

`ForestExpansionSetup`은 새 파트 최초 연결 기록이며 이미 연결한 씬의 수정용 설치기가 아니다. 전체 씬 재구성이나 전체 에셋 재출력을 반복하지 않는다.
