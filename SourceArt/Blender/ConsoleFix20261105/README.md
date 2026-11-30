# Unity 콘솔 오류 정리 — 2026-11-05

## 수정

- 미리보기 캡처에서 편집 모드에도 `Destroy`를 호출하던 부분을 `DestroyImmediate`로 수정했다. 남아 있던 임시 카메라를 제거하고 편집 모드에서 캡처·정리 재검사를 통과했다. 수정된 코드는 `CaptureGrassPreview.cs.txt`에 보관했다.
- 게임 코드에서 사용하지 않는 `com.unity.ai.assistant` 편집기 패키지를 제거해 `NoSubscription` 요청을 중단했다. 추론·내비게이션·Unity MCP 패키지는 유지했다. 이전 manifest와 lock 파일을 보관했다.
- OS에서 임시 생성하던 한글 폰트를 `Assets/Game/Resources/Fonts/NanumGothic-Regular.ttf`의 지속 가능한 프로젝트 참조로 바꿨다. UI, NPC 이름과 표지판 생성 경로를 수정했다. 폰트 원본과 라이선스는 [Google Fonts의 나눔고딕](https://github.com/google/fonts/tree/main/ofl/nanumgothic)이며, OFL.txt를 폰트 옆에 포함했다.
- 자동 임포터가 스크립트 재로딩 때마다 모든 FBX를 강제로 가져오던 동작을 수정했다. 파일의 변경 시각·크기를 프로젝트별 EditorPrefs에 기억하고, 실제 변경 파일만 안정화 확인 후 가져온다.
- 잘못된 면 경고가 난 FBX 9개를 삼각형으로 다시 내보냈다. Blender 원본은 변경하지 않았다. 모델/메시 이름과 크기가 모두 동일함을 확인했다. 내보내기 애드온에도 삼각형 옵션을 적용했다.

## 검증과 보존

- 수정한 FBX 9개를 강제로 재임포트해 경고가 재발하지 않음을 확인했다. `reimport-verification.json`에 메시 경계 차이 0을 기록했다.
- 자동 임포트의 첫 스캔 대기, 두 번째 스캔 가져오기, 변경 없는 세 번째 스캔 건너뛰기를 확인했다. 103개 파일의 캐시를 확인했다.
- 스크립트 컴파일·도메인 재로딩 후 구독·폰트·면 경고가 재발하지 않는지 확인했다.
- 기존 퀘스트/이동 검사 110개, 주민 동작 검사 151개, 자연/채집/저장 검사 840개를 다시 실행했다. 자세한 결과는 각 모델 작업 폴더의 검증 JSON과 최종 `verification.json`을 참고한다.
- 플레이어 보호 파일 74개와 Blender 원본 해시를 확인했다. 이전 FBX는 `*.before.fbx`, 스크립트와 설정은 `*.before`로 보존했다.
- 이전 전체 에디터 로그는 `Editor.before.log`에 보관했다. `[Forest MCP] Connected`와 실제 변경 모델의 `[Codex Blender] Imported`는 정상 연결·가져오기 로그다.

Unity 에디터 전체 재시작과 EXE 재빌드는 수행하지 않았다.
