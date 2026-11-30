## 2026-11-30 최신 — 사용자 재개 후 게임 반복 QA 완료

이 절이 아래 CPU 중단 당시 기록보다 우선한다. 사용자 전체 흐름 검사 요청으로 재개했고, 전체 빌드는 다시 실행하지 않았다. [상세 결과와 한계](../RepeatFlow20261130.md).

- 원본 수정: 부모/자식 농사 연결·72개 작물 저장·구형 null/빈 농사 상태, 같은 프레임 연출 종료/재시작 director 재사용·씬 종료 참조, B의 카메라 컷 사이 광산 관측자 복원.
- 로직101개+Play52개 각각3회=459회 통과. 마지막 농사 호환11개×3회 추가 통과(중복). 실제 씬의 주 과제15개/두 엔딩을 3경로, 세 번째는 전체18개 과제까지 753단계 확인. 문10쌍·탈것각5쌍·포탈왕복3회·가상 Esc10회 정상.
- B 영상 재감상 전 QA 위치가 바닥에 겹쳐 안전 복원 이동되던 문제도 QA 경로에서 수정. B MP4 재출력/디코딩 완료: 1080p30, 31.933초, stereo48k. EndingB-decoded-31.png를 실제로 열어 지형 유지 확인. 아래 'B 영상 지형 누락 미해결' 문구는 과거 기록이다.
- 남음: 자연 플레이 시간/경제·청감 평가·장시간 성능(사용자 제외)·독립 EXE. MP4 color primaries=0 호환 경고, 지하 광석 배치의 공중 노출 구도는 미술 보완 여지가 있음. 게임 반복 검증 통과를 영상 미술 완성 승인으로 해석하지 않는다.
- 종료: Play/컴파일/film/loading/digging 모두 false, ForestPlayground Title, camera/view true. 테스트 데이터는 Verification 경로 사용. 이전 설치 스크립트 재적용 금지.

---

## 2026-11-30 재개 후 CPU 규칙에 따른 재중단 — 이 절이 아래 이전 기록보다 우선

사용자가 재개를 요청해 작업했으나 Windows 빌드의 셰이더 컴파일에서 CPU 급증을 확인해 중단했다. **다시 명시적 재개 요청을 받기 전에는 관련 수정·빌드·영상 재출력·검증을 진행하지 않는다.**

### 확인한 중단 상태

- 14개 UnityShaderCompiler가 1초 동안 CPU 10.625초를 소비(논리 CPU 12개 기준 약 89%). 프로세스 부모를 확인하니 12개가 forest Unity PID 2620 소속, 나머지 2개는 다른 Unity 소속이었다.
- Unity 빌드 진행창의 Cancel만 눌렀다. `Builds/build-result.txt`는 `Cancelled`로 종료. forest 소속 12개 셰이더 worker는 취소 뒤 재측정 CPU 0초/초(유휴 풀). 다른 Unity·사용자 프로세스를 종료하지 않았다. 반복/재시도 작업은 시작하지 않았다.
- 마지막 MCP 확인: `playing=False changing=False compiling=False game=Title`. 씬은 Unity가 빌드 전 상태로 자동 복귀했다. 관련 Recorder/디코더 검사도 이미 종료돼 있다.
- **최신 독립 EXE 검증은 아직 하지 않았다. 빌드 취소로 Builds/Windows를 최신 완료 빌드라고 간주하지 않는다.**

### 이번에 실제 적용한 수정

- `ForestStoryFilmPlayer`: 자막 GUIStyle을 복사해 제목의 28pt/명조체/중앙 정렬이 다음 자막에 남지 않게 했다. 중복 BeginEnding 차단, reduced-motion 마지막 시작 시점 일치.
- `ForestOpeningConversation`: 중복 Begin으로 스냅샷이 교체되지 않게 차단.
- 기존 Timeline 에셋에서 연속 인물 숏의 dolly 좌표를 잇고 B 방/통로 구도를 조정했다. GUID는 보존.
- `ForestVoxelWorld`: 기존 획득물의 수동 바닥 낙하만 영화 중에도 허용(일시정지 시 멈춤). 자동 획득/보상은 여전히 `game.IsPlaying`일 때만 처리. 지형·광석 생성·IDs/잔량/보상을 영화용으로 지우지 않았다. 영화가 물체 낙하를 멈춰 공중에 떠 보이던 원인이었다.
- QA 3개 Timeline 데이터 검사 추가, 테스트 asmdef에 설치된 Unity.Timeline 참조 추가. 기존 Opening/ControlsHelp 포함 **9/9 EditMode 통과**, 결과 `Verification/StoryFilms20261130/edit-tests.json`.
- `ForestCheckpoint`의 기존 비직렬화 `verificationPath`를 DEVELOPMENT_BUILD에서도 컴파일. 일반 저장 경로와 포맷은 변경하지 않음. 개발 EXE는 명시적 `-forest-film-qa` 옵션에서만 별도 경로를 reflection으로 설정하는 QA helper를 설치했다. **아직 EXE로 실행하지 않았다.**
- `ForestStoryVideoCheck`(Editor) 설치. 실제 Windows Media Foundation 기반 Unity VideoPlayer로 출력 MP4를 준비·seek·decode하여 각 3프레임 PNG 생성.

### 이번 검증 결과

- 3종 37개 기존 Play/출력 체크 재통과. 최신 결과 `checks.txt`.
- 실제 computer-use 마우스로 최종 기록 12페이지 전부 다음 버튼으로 진행. 12/12 페이지 표시만으로는 `State=Record`, `EndingB=false`; 그다음 `읽기 완료` 버튼을 누르자 `State=Success`, `EndingB=true`, 실제 Timeline 재생. `actual-ui-checks.txt`.
- 키보드 Esc 테스트 도중 별도 프로그램의 topmost `CrashReportClientEditor.exe` 오류 창이 생겨 정확한 키 라우팅 확인은 중단. 해당 창은 닫거나 조작하지 않았다. Esc가 정상이라고 보고하지 않는다.
- 추가 API 검사에서 duplicate Begin, disable 복귀, 재화/도구 불변, 마지막 카메라 위치/방향 일치까지 통과한 후 `CanControl/cursor` 체크가 실패했다. Unity 포커스가 없는 상태에서는 커서 잠금이 해제되어 생긴 것으로 보이나 **독립 앱 검증 전 확정하지 않는다**. 실패 로그를 지우지 않았다. `C:/Users/pkt10/forest_film_extra_checks.cs`는 OS 포커스를 별도로 구분해 다시 검사하도록 준비했으며, 마지막 업데이트 후 아직 실행하지 않았다.
- 최신 MP4는 1920×1080, 30fps, 1개 stereo 48kHz 음향 트랙. 디코더 실측 Opening 36.233초/1087프레임, A 43.533초/1306프레임, B 31.700초/951프레임. `video-decode.txt`, 각 `*-decoded-*.png`.
- 음향 트랙 존재는 확인했으나 청취 평가는 하지 않았다. Media Foundation이 color primaries=0 기본값 경고를 냈다. 디코딩 자체는 성공했고 글자 깨짐은 관찰되지 않았으나 색 메타데이터 호환은 남은 확인 사항이다.

### 새로 발견한 가장 중요한 미해결 사항

**B MP4의 마지막 프레임이 아직 잘못됐다. 최종 완성 영상으로 전달하면 안 된다.**

- `EndingB-decoded-31.png`에서 마을 인서트 뒤 지하 방으로 돌아올 때 지형이 빠져 지상 하늘이 보인다.
- 원인: voxel world streaming의 observer가 연출 카메라를 따라 마을로 이동해 광산 chunk가 unload되고, B 컷 복귀까지 준비되지 않음.
- 최소 수정안은 **연출 동안 각 `ForestVoxelWorld.observer`를 플레이어 Transform에 고정하고 기존 observer를 저장/복구**하는 것. 플레이어는 방에 남아 있으므로 광산 지형을 유지할 수 있다. 전체 광산 생성/굴착/LoadAll 필요 없음.
- 수정안은 `C:/Users/pkt10/forest_film_streaming_fix.py`에 **준비만 했고 원본에 적용하지 않았다**. 이 파일만 검토 후 적용할 것. 이전 apply/fix1~4 설치 이력을 재실행하지 않는다.
- 이 수정안은 QA helper에 선택한 ID만 검사/출력하도록 옵션도 추가. `forest_film_b_only.cs`는 적용 후 B만 재출력한다. 현재 helper는 이 옵션이 아직 없으므로 **아직 실행하면 안 됨**.
- 먼저 chunk 유지·정상 종료/skip/disable observer 원복을 실제 검사하고 B만 재출력·다시 decode. 그 뒤 최종 코드로 Windows 빌드를 재시도하는 순서. CPU 규칙 때문에 사용자 재개 요청 없이는 이를 수행하지 않는다.

### 다음 재개 순서

1. 사용자 명시적 재개 요청 확인, MCP 준비/대상/미저장 변경 확인.
2. 위 streaming snapshot/restore 수정 검토·적용, 기존 백업 보존. `FilmObservers` 복구가 정상/skip/예외/disable 모두에 적용되는지 확인.
3. B만 재출력하고 최종 프레임 재디코딩(하늘 노출 없는지 직접 확인). A/Opening은 이미 생성·디코딩 성공했으므로 불필요하게 다시 출력하지 않음.
4. OS 포커스를 확보할 수 있을 때 Esc·설정·빠른 넘김, 입력/커서 복구 및 2560×1440/작은 창 검증. 사용자 다른 창을 닫지 않기.
5. CPU 중단 규칙을 지키며 Windows 빌드/실행/별도 저장/재실행을 확인. 이전에 준비한 `ForestStoryFilmBuildCheck`는 이미 프로젝트에 설치되어 isolated-save 경로 연결까지 되어 있으나 실행 미검증. 일반 플레이에서 자동 실행 안 됨(Development Build + 명시적 옵션만).
6. 기존 save-failure 롤백, B/A 순서 등의 관련 체크는 보존. 전체 장시간 QA는 계속 제외.
7. 실제 완료 후 최종 보고와 이 문서/NEXT_TASK 갱신. 현재 상태를 완료라고 표시하지 않음.

### 보존 위치

- 이번 수정 직전 파일: `C:/Users/pkt10/forest-cinematics/resume-before-fixes/`.
- 이전 출력: `Verification/StoryFilms20261130/BeforeResume/`. 최신 출력과 스틸/디코더 증거는 상위 폴더.
- 현재 중단 시점 코드 스냅샷: `C:/Users/pkt10/forest-cinematics/cpu-stop-current/`, `cpu-stop-hashes.json`.
- 기존 `resume-current`는 재개 전 스냅샷이므로 원본 위에 복사하지 않는다.

---

# 오프닝·두 엔딩 연출 — 중단 및 재개 기록

2026-11-30 사용자 요청으로 여기서 중단. **완료 보고가 아니다.** 제작·검증을 다시 진행하려면 사용자가 재개를 요청해야 한다.

## 현재 상태

- 원본: `C:/work/forest`, Unity 6000.3.11f1, MCP `forest@88d9c3bf535d4dda`.
- 마지막 확인: `playing=False changing=False compiling=False game=Title`. Unity Play 모드 종료. Recorder 검증 runner `complete`, 출력 종료.
- 현재 실행 코드와 에셋은 원본 프로젝트에 적용되어 있다. 씬을 재생성하거나 역사적 설치 스크립트를 재실행하지 않는다.
- 유저 저장 대신 `Verification/StoryFilms20261130/film-save.json`을 사용했다. 광산 전체 자동 굴착이나 장시간 플레이 검증은 하지 않았다.

## 제작·적용된 것

- 기존 `ForestOpeningConversation`을 partial로 확장했다. 별도 카메라/입력 관리자를 만들지 않았다.
- `Assets/Game/Scripts/Story/ForestStoryFilmPlayer.cs`: Timeline 재생, 카메라 숏, 자막, 수동 다음, Esc 일시정지·기존 설정·건너뛰기, 카메라/주민/렌더러/조명 복구.
- `ForestStoryShot.cs`와 **별도 파일** `ForestStoryTrack.cs`: 숏 위치·렌즈·대사 참조. Track을 Shot 파일에 같이 두면 저장 후 m_Script가 비는 문제를 발견해 분리하고 세 에셋의 참조를 수정했다. 원래 GUID 유지.
- `Assets/Game/Resources/Story/Films/Opening.playable`: 8숏, 기본 36초.
- `EndingA.playable`: 10숏, 기본 43초, 「이 마을의 이웃」.
- `EndingB.playable`: 6숏, 기본 31초, 「주어진 목적 너머로」.
- 대사는 적용본 `ForestScenario.json`의 prologue / A105 / endingB를 직접 참조한다. 손가락으로 상자를 가리키는 오프닝 묘사 7번은 없는 모션을 만들지 않기 위해 영상에서 생략했다.
- 오프닝 마지막 숏은 실제 플레이 시작 시점으로 연결하며, 나루는 컷 사이에 원래 마을 위치로 복구한다. 종료 뒤 집·도구 상자 목표와 기존 Esc 조작법 안내로 연결.
- A는 완납 후 광장 서류에서 직접 정착, B는 최종 기록 완료 API 이후 진입. `ForestExpedition`의 동시 저장·실패 롤백·독립 플래그 로직은 수정하지 않았다.
- 통합 수정: `ForestNarrative`, `UI/ForestGameUI`, `ForestMenuUI`, `Player/ForestPlayerInput`, `Core/ForestSounds`. Success의 불투명 화면보다 먼저 필름을 그린다. 음향 duck와 환경 위치는 필름 카메라를 따른다.
- 설치 확인: Timeline 1.8.11 기존 사용. Recorder 5.1.8, Cinemachine 3.1.8 추가 설치. **실제 카메라는 기존 제어기를 사용하며 Cinemachine 카메라/Brain은 사용하지 않았다.** 유료 도구·에셋·새 모델 없음.
- 실제 집·창문·서류·주민·기록 책·지하 방을 사용. 버스/가족/도시/탈출/세계 붕괴/새 필수조건을 추가하지 않았다.

## 숏 개요

| 연출 | 대상·구도 / 기본 길이 / 대사 참조 |
|---|---|
| Opening | 집 창문 외경 3s(0), 나루 문턱 인사 4s(1), 방·빈자리 3s(2), 나루 소개 4s(3), 비용 6s(4), 문턱 질문 3s(5), 기한 약속 6s(6), 플레이 시작 시점 7s(8). 괄호는 prologue 인덱스. |
| A | 서류 5s(A105 전체 펼친 줄 1), 나루 5s(2), 도리 5s(3), 봄 5s(4), 피코 4s(5)·질문 2s(6)·응답 3s(7), 오프닝의 같은 집 5s(8)·돌아올 집 5s(9)·제목 4s(10). |
| B | 책과 방 정적 4s(0), 플레이어 질문 6s(1), 통로 5s(2), 익숙한 집 7s(3), 통로·다음 선택 5s(4), 제목 4s(5). 괄호는 endingB 인덱스. |

기존 BGM/환경음을 이어서 사용한다. 없는 성우·종이·노크음을 추가했다고 보고하지 않는다. 수동 감상은 장면 끝 읽기 대기 때문에 위 기본 길이보다 길어진다.

## 실제 확인한 것

- 원본 씬 Play, PC 품질, GameView 1920×1080에서 대표 나루, 주민, 집, 서류, 지하 책·통로 화면을 캡처하고 일부 직접 열어 검토했다.
- `Verification/StoryFilms20261130/checks.txt`: **37개 PASS**. 세 Timeline 진입, 작업 입력 차단, 각각 pause 시간 고정, 숏 샘플, 중복 skip, view/rotation/parent 복구, 기존 결과창, 저장 후 같은 월드에서 재생 반복 없이 계속하기, B 중도 닫기 비실행, 세 MP4 파일 생성.
- 이 검사는 실제 API를 실행하는 Editor helper이며 마우스로 전체 경로를 자연스럽게 플레이했다는 뜻은 아니다. B 마지막 페이지 UI 게이트 자체는 이번 helper에서 직접 클릭 검증하지 않았다.
- `Assets/Game/Editor/QA/ForestStoryFilmVerification.cs`가 현재 검증 원본이다. 첫 B 검증은 파지 않은 광산에 순간 배치되어 통로가 막혀 보였다. 현재 QA는 방에 도착한 조건을 흉내 내기 위해 **마지막 160~170z 통로만** Carve한다. 실제 컷신 코드는 광산을 파거나 상태를 바꾸지 않는다.
- `Editor/Story/ForestStoryFilmSetup.cs`는 최초 authoring용이다. 기존 Timeline이 있으면 예외로 중단하므로 덮어쓰지 않는다. 수정은 기존 Timeline 에셋에서 한다.
- 최종 컴파일 후 새 오류는 보이지 않았다. 기존 미사용 ready 경고와 MCP websocket 재연결 로그가 있었다. 새 EditMode 테스트는 아직 실행하지 않았다.

## 출력된 파일 — 검증 미완료

`C:/work/forest/Verification/StoryFilms20261130/`

- `Opening.mp4`: 19,713,333 bytes
- `EndingA.mp4`: 38,092,779 bytes
- `EndingB.mp4`: 20,194,052 bytes

Unity Recorder CoreEncoder MP4, High, GameView 1920×1080, 30fps, CaptureAudio=true로 생성. 같은 Timeline과 대사를 자동 진행해 촬영했다. **독립 플레이어로 디코딩·재생, 실제 메타데이터/길이/fps·음성 트랙·청취 검증은 아직 하지 않았다.** 실제 영상 길이를 36/43/31초로 확정 보고하지 않는다(프레임·페이드 포함 검증 필요).

## 재개 시 가장 먼저 할 일

1. AGENTS.md, PARTS.md, NEXT_TASK.md와 이 문서를 읽고 MCP 대상·준비 상태 확인. 원본 수정 전 백업/현재 스냅샷 유지. CPU 급증 규칙 그대로 준수. 사용자 Play 상태·미저장 씬을 임의 폐기하지 않는다.
2. **발견된 UI 스타일 버그**: `RenderFilm`에서 `ui.Label(21,...)`의 캐시된 GUIStyle을 제목 표시 시 fontSize=28/font=Serif/alignment=center로 직접 바꾸고 있다. 이후 일반 자막까지 그 스타일이 남을 수 있음(마지막 B 통로 캡처에서 글씨가 커짐). `new GUIStyle(ui.Label(...))` 등으로 지역 복사해 변경. 아직 고치지 않았다.
3. **B 통로 시각 품질 보완**: `EndingB-12.png`에 QA 국소 굴착으로 노출된 떠 있는 광석/획득물이 여러 개 보인다. 현재 MP4도 이 구도를 포함한다. 실제 플레이에서 방까지 도달하며 회수한 상황으로 검증하거나 기존 통로·목재 프레임이 읽히는 구도를 재선정한다. 영화용으로 보상·지형을 임의 바꾸지 않는다. 전체 광산 재생성/자동굴착 필요 없음.
4. 연속 같은 인물 숏은 작은 dolly 시작 위치가 초기화돼 미세한 점프가 있을 수 있다. 첫/끝 좌표 연속성 확인. 기존 1인칭 복귀 시 마지막 프레임과 실제 복귀 FOV/시점, 렌더러/표식 복구, 동적 주민/문 열림 상태를 더 확인한다.
5. 자막 출력 중 pause/settings 변경, reduced-motion, 실제 Enter/Space 길게 누름/빠른 입력, 중복 Begin, disable/예외, loading 중 시작을 실제 입력·UI로 확인한다. 현재 NextKey는 기존 held/debounce reader 사용. OnDisable은 film일 때 narrative.Finish로 복구하지만 별도 검증 미완료.
6. 기존 `ForestOpeningTests`, `ForestControlsHelpTests`와 새 숏 데이터 검사를 실행한다. 아래 staged 테스트를 리뷰·설치하기 전 asmdef의 Timeline 참조 필요 여부 확인.
7. 실제 Windows 빌드에서 세 연출 정상 끝·skip·계속하기·저장/재실행 검증. **아직 빌드하거나 배포 EXE를 갱신하지 않았다.** 기존 `Editor/Build/ForestPrototypeBuild` 참고. 장시간 플레이 검증 제외.
8. MP4를 실제 디코딩/재생·프레임·음향 검증하고 필요한 컷만 수정·재출력. 외부 ffmpeg 설치·실행부터 하지 말고 설치된 Recorder/Unity VideoPlayer 등 활용. 문서에 실제 길이·완료/미완료를 갱신한다.

## 준비만 해 둔 파일 — 아직 프로젝트에 설치하지 않음

- `C:/Users/pkt10/ForestStoryFilmTests.cs`: 세 Timeline 재로드·자막 높이·시간 연속성 검사 초안. QA asmdef가 Assembly-CSharp를 직접 참조하지 않으므로 reflection 사용. Timeline asmdef 참조 확인 필요.
- `C:/Users/pkt10/ForestStoryFilmBuildCheck.cs`: `-forest-film-qa` 개발 EXE 점검 초안. **현재 사용하면 안 됨**: 별도 저장 경로 연결이 아직 구현되지 않아 사용자 저장에 닿을 수 있다. 먼저 안전한 전용 checkpoint 경로를 연결하고 검토해야 함. 오류 시 runner 종료/로그도 보완 필요. 정상 게임에 기본 실행하지 않으며 Development Build+명시적 인자만 의도했다.

## 복구·재개 자료

- 수정 전 파일: `C:/Users/pkt10/forest-cinematics/before/`, 초기 해시 `original-hashes.json`.
- 이번 중단 시점 실행 파일 스냅샷: `C:/Users/pkt10/forest-cinematics/resume-current/`, `resume-hashes.json`.
- 로컬 MCP wrapper: `C:/Users/pkt10/forest_mcp_task_20261130.py`; Unity Python `C:/work/unity-tools/server-env/Scripts/python.exe`.
- 예: wrapper에 `.cs`를 주면 execute_code, `.json`은 tool/resource 요청. 기본 C# CodeDom C#6, 결과는 문자열 반환. 원래 unity_mcp와 같은 서버 연결이다.
- 재개 확인용: `forest_help_state.cs`, `forest_console_20261130.json`, `forest_film_status.cs`.
- `forest_film_run.cs`는 기존 QA+스틸 캡처, `forest_film_movies.cs`는 **세 영화 전체 재출력**이므로 필요한 경우에만 실행. 같은 월드 실제 사용자 세이브를 QA용으로 쓰지 않는다.
- `forest_film_apply.py`, `forest_film_fix1.py`~`fix4.py`, CUsers의 초기 stage 소스는 적용 이력이다. **이전 버전을 원본 위에 다시 설치하지 않는다.** 기준은 현재 Unity 프로젝트 코드다.

다음 사용자 메시지가 “오프닝과 엔딩 작업 이어서 해줘”라면 이 문서의 남은 항목부터 진행한다. 현재 결과물을 완성품으로 확정하지 않는다.
