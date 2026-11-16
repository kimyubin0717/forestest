# forestGame

숲 탐험·채집·광산 굴착·농사·주민 퀘스트를 개발 중인 Unity 게임 프로젝트입니다.
2026-11-17 업로드: 실제 작업 프로젝트 `C:/work/forest`의 최신 저장 파일을 반영했습니다.

## 열기

1. **Code → Download ZIP**으로 다운로드하고 압축을 푼 뒤, Unity **6000.3.11f1**을 설치합니다.
2. Unity Hub의 Add project from disk로 압축을 푼 저장소의 루트 폴더를 선택합니다.
3. 패키지 복원과 에셋 임포트가 끝나면 `Assets/Scenes/Gameplay/ForestPlayground.unity`를 엽니다.

## 포함 파일

- `Assets/`: 게임 코드, 씬, 임포트한 에셋, FBX, 재질 및 프리팹
- `Packages/`, `ProjectSettings/`: Unity 패키지와 프로젝트 설정
- `Tools/`, `Docs/`, 루트 Markdown 문서와 작은 검증 보고서: 개발·작업 인계 기록
- `Assets/Game/Art/ForestEssentials50/`: 신규 소품 50종과 별도 견본 씬

다운로드 용량을 줄이기 위해 별도 Blender 제작 원본(`SourceArt`), 백업·복구 씬,
화면 캡처, 빌드 결과와 IDE/개인 설정은 제외했습니다. 게임에 필요한 FBX, 에셋과
원래 `.meta` GUID는 포함했습니다. 원래 PC의 제작 원본·캐시·백업은 보존했습니다.
일부 검증 보고서의 이미지·로그 링크는 원래 PC에서만 열립니다.

ZIP에는 현재 버전 파일만 들어갑니다. 일반 `git clone`은 과거 파일 이력도 받습니다.
최신 버전만 복제하려면 `git clone --depth 1 https://github.com/kimyubin0717/forestGame.git`을 사용하세요.

`Library`, `Temp`, 빌드 결과와 개인 설정은 제외했습니다. Unity가 필요한 캐시를 재생성합니다.
처음 열 때 패키지 다운로드와 임포트가 필요하므로 실제 디스크 사용량은 다운로드 크기보다 커집니다.
실행 파일 배포본은 포함하지 않습니다.
기존 에디터 도구의 `C:/work/unity-tools`와 Blender 내보내기 경로는 원래 PC의 개발 환경용입니다.
다른 PC에서 이 로컬 도구를 사용하려면 경로와 연결을 따로 설정해야 합니다. 게임 FBX/프리팹 자체는 포함되어 있습니다.

이 폴더는 `C:/work/forest`의 업로드 시점 복사본입니다. 이후 원본에서 수정한 내용이 자동 동기화되지는 않습니다.
앞으로 이 저장소에서 계속 작업하려면 Unity Hub로 이 폴더를 열어 사용하세요.
가져온 외부 에셋의 이용 조건은 각 에셋의 라이선스를 따릅니다.
