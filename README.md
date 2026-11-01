# forestGame

숲 탐험·채집·상인 거래를 중심으로 개발 중인 Unity 게임 프로젝트입니다.

## 열기

1. Unity Hub에서 Unity **6000.3.11f1**을 설치합니다.
2. Add project from disk로 이 저장소의 루트 폴더를 선택합니다.
3. 패키지 복원과 에셋 임포트가 끝나면 `Assets/Scenes/Gameplay/ForestPlayground.unity`를 엽니다.

## 포함 파일

- `Assets/`: 게임 코드, 씬, 임포트한 에셋, FBX, 재질 및 프리팹
- `Packages/`, `ProjectSettings/`: Unity 패키지와 프로젝트 설정
- `SourceArt/Blender/`: 제작한 Blender 원본과 생성 스크립트
- `Assets/Game/Art/ForestEssentials50/`: 신규 소품 50종과 별도 견본 씬

Blender 전체 견본은 `SourceArt/Blender/ForestEssentials50/ForestEssentials50_Gallery.blend`입니다.
개별 FEP Blender 파일은 Collection 라이브러리이며 File > Append > Collection으로 가져옵니다.

`Library`, `Temp`, 빌드 결과와 개인 설정은 제외했습니다. Unity가 필요한 캐시를 재생성합니다.
기존 에디터 도구의 `C:/work/unity-tools`와 Blender 내보내기 경로는 원래 PC의 개발 환경용입니다.
다른 PC에서 이 로컬 도구를 사용하려면 경로와 연결을 따로 설정해야 합니다. 게임 FBX/프리팹 자체는 포함되어 있습니다.

이 폴더는 `C:/work/forest`의 업로드 시점 복사본입니다. 이후 원본에서 수정한 내용이 자동 동기화되지는 않습니다.
앞으로 이 저장소에서 계속 작업하려면 Unity Hub로 이 폴더를 열어 사용하세요.
가져온 외부 에셋의 이용 조건은 각 에셋의 라이선스를 따릅니다.
