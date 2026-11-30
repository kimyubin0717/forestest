# forestGame

숲 탐험·채집·광산 굴착·농사·주민 퀘스트를 개발 중인 Unity 프로젝트입니다.
2026-12-01: 실제 작업 프로젝트 `C:/work/forest`의 저장 파일과 모델·UI 제작 자료를 함께 반영했습니다.

## Unity에서 열기

1. Git으로 복제하거나 **Code → Download ZIP**으로 내려받아 압축을 풉니다.
2. Unity Hub에서 Unity **6000.3.11f1**을 설치합니다.
3. **Add project from disk**로 이 저장소의 루트 폴더를 선택합니다.
4. 패키지 복원과 에셋 임포트가 끝나면 `Assets/Scenes/Gameplay/ForestPlayground.unity`를 엽니다.

```sh
git clone --depth 1 https://github.com/kimyubin0717/forestGame.git
```

## 수정할 자료

- `Assets/`: 실행 코드, 씬, 모델 FBX, 텍스처, UI, 폰트, 오디오, 재질, 애니메이션, 프리팹과 원래 `.meta` GUID
- `Packages/`, `ProjectSettings/`: 패키지 정의·잠금 파일, 포함 패키지와 프로젝트 설정
- `SourceArt/Blender/`: Blender 제작 원본과 관련 생성 스크립트·텍스처·기록
- `SourceArt/Related/`: 모델 제작에 관련된 별도 작업 자료
- `SourceArt/Tools/`: 기존 모델 생성·내보내기 스크립트와 로컬 도구 설명
- `UI-HTML/`, `UI-Starlight/`: HTML·CSS·JavaScript UI 시안과 이미지·폰트
- `Tools/`, `Docs/`, `PARTS.md`, 작업 문서와 작은 검증 보고서

게임 코드는 `Assets/Game/Scripts/`, 에디터 도구는 `Assets/Game/Editor/`에서 수정합니다.
UI 런타임 코드는 `Assets/Game/Scripts/UI/`에 있으며, HTML UI 시안은 브라우저로 각 폴더의 `index.html`을 열어 확인합니다.
플레이어 Blender 원본은 `SourceArt/Blender/WhiteBigWalkPlayer/`에 있습니다.
승인된 플레이어 형태의 보호 규칙은 `Assets/Game/WhiteBigWalk/MODEL_LOCK.md`를 따릅니다.
모델 원본은 Unity `Assets` 밖에 보관하고, 수정한 모델만 FBX로 내보내 기존 에셋을 갱신하세요.

`SourceArt`의 날짜별 코드·장면·보고서는 제작 기록이며, 현재 실행 코드 위에 일괄 재설치하지 마세요.
`Library`, `Temp`, 자동 백업, 빌드 결과, 화면 캡처와 개인 설정은 제외했습니다.
첫 실행에는 인터넷을 통한 패키지 다운로드와 Unity 캐시 재생성이 필요합니다.
일부 검증 보고서의 로컬 이미지·로그 링크는 원래 PC에서만 열립니다.
원래 PC의 `C:/work/unity-tools`와 Blender 자동 내보내기 경로를 사용하는 선택적 개발 도구는 다른 PC에서 경로·연결 설정이 필요합니다.
게임에 필요한 임포트 모델·텍스처·프리팹은 `Assets`에 포함되어 있습니다.
가져온 외부 에셋의 이용 조건은 각 에셋의 라이선스를 따릅니다.

이 저장소는 업로드 시점의 저장 파일 복사본이며, 원본 PC의 이후 변경이 자동 동기화되지는 않습니다.
