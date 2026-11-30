# Codex · Blender · Unity 연결

대상 Unity 프로젝트: `C:/work/forest` (Unity 6000.3.11f1)
Blender: 5.2.3 LTS
Blender MCP: mcp-for-blender 2.2.6, `127.0.0.1:9876`
Unity MCP: 기존 `http://127.0.0.1:8080/mcp`

## 사용 방법

1. Unity 프로젝트와 Blender를 엽니다. 애드온은 Blender 시작 시 자동 연결됩니다.
2. 새 Blender MCP 도구를 불러오려면 Codex를 한 번 완전히 종료하고 다시 엽니다.
3. Codex에 예를 들어 다음과 같이 요청합니다.

   > Blender에서 로우폴리 소나무를 만들고 forest 프로젝트에 자동 임포트해줘.

4. Blender의 `CodexExport` 아래에 모델마다 별도 컬렉션을 만듭니다.
   컬렉션 이름이 Unity의 FBX 파일 이름이 됩니다.
5. 모델을 수정한 뒤 Object 모드에서 잠시 기다리면 FBX가 갱신됩니다.
   Unity는 Edit 모드에서 수 초 안에 변경을 가져옵니다.

Unity 출력: `C:/work/forest/Assets/Generated/Blender/`
Blender 원본 권장 위치: `Models/` (Unity Assets 외부)
수동 내보내기: Blender 뷰포트 N 패널 → Codex Unity → Export to Unity Now.
원하는 경우 해당 패널에서 Auto Export to Unity를 끌 수 있습니다.
Unity Project 창에서 FBX를 씬에 드래그하거나 Codex에 배치도 요청하세요.

## 설치한 파일

- Blender 사용자 애드온: `blender_mcp.py`, `codex_unity_bridge.py`
- Unity 에디터 자동 임포트: `Assets/Editor/CodexBlenderAutoImport.cs`
- Codex 설정: `~/.codex/config.toml`의 `[mcp_servers.blender]`
- 연결 설정: `bridge.json`
- 내보내기 결과/오류: `export-status.json`
- MCP 설치 경로: `tools/mcp-for-blender/`, 실행기: `bin/mcp-for-blender.exe`
- 설정 변경 전 백업: 이 폴더의 `codex-config.*.bak.toml`

## 참고

이 경로는 Codex가 작성한 Blender Python으로 모델을 만듭니다.
별도의 OpenAI API 키나 유료 3D 생성 서비스 키를 추가하지 않았습니다.
Meshy/Tripo 같은 외부 이미지→3D 서비스는 별도 설정이 필요합니다.
Unity 내장 AI 생성기의 기존 NoSubscription 오류는 이 연결과 별개입니다.
현재 프리셋은 정적 메시용이며 애니메이션/리깅은 별도 내보내기 옵션이 필요합니다.
FBX 기본 재질은 가져오지만 복잡한 Blender 셰이더 노드는 Unity URP 재질로
다시 구성하거나 텍스처로 베이크해야 할 수 있습니다.

기존 Unity 씬은 저장하거나 덮어쓰지 않았으며 설정을 위해 Play 모드를 종료했습니다.
기존 Blender Cube/Camera/Light는 유지했습니다.
테스트 자산: `ConnectionTestTree.fbx`, 원본: `Models/ConnectionTestTree.blend`.

## 문제 확인

- Blender N 패널의 MCP for Blender에서 서버 실행 상태 확인.
- Blender Codex Unity 패널에서 자동 내보내기 상태와 오류 확인.
- Unity Console의 `[Codex Blender] Imported ...` 메시지 확인.
- Codex 연결 확인: MCP 서버 목록에서 blender가 활성 상태인지 확인.
- Blender 연결만 점검: `blender_client.py`를 기존 Unity-tools Python으로 실행.
- 새 Unity 프로젝트 연결은 `bridge.json`의 경로와 해당 프로젝트의
  자동 임포트 스크립트를 함께 설정해야 합니다.

공식 Codex MCP 문서: https://learn.chatgpt.com/docs/extend/mcp?surface=cli
Blender MCP 프로젝트: https://github.com/ahujasid/mcp-for-blender
