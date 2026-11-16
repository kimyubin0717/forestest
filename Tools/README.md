# 작은 범위 작업 도구

기준 소스는 이 프로젝트의 Assets/Game이다. `PARTS.md`에서 해당 기능의 진입점을 먼저 고른다.

- `python Tools/Checks/compile_current.py`: 런타임 컴파일 확인.
- `python Tools/Checks/compile_editor_tests.py`: 에디터·EditMode 검사 코드 컴파일. 런타임 컴파일을 먼저 실행한다.
- 두 명령의 출력/DLL/응답 파일은 `Verification/CompileChecks`에 모인다. Unity Library를 교체하지 않는다.
- 연결된 Unity 확인은 AGENTS.md의 로컬 MCP 클라이언트를 쓴다. 요청 템플릿은 `Tools/Unity/Requests`에 있다.
- 요청과 결과 저장 예: `C:/work/unity-tools/server-env/Scripts/python.exe Tools/Unity/request.py Tools/Unity/Requests/map-input.json Verification/Map/input-job.json`.
- 검사 시작 응답의 job_id로 `get_test_job`을 조회한다. 결과가 running이면 다음 검사를 겹쳐 시작하지 않는다. 초기화가 막히면 원인을 확인하고 동일 실행을 무한 반복하지 않는다.

지도 메뉴는 지도 이미지만, NPC 메뉴는 표식 모델만 생성한다. 단순 코드 수정/파일 정리에 두 메뉴를 자동 실행할 필요는 없다.
