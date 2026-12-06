# Arena06 강의 기반 광산 최적화 · 2026-12-01

## 적용 범위와 근거

`Arena06_강의자료_v1.7.1.pdf`의 4~6쪽(작업·대기·할당을 구분하고 동일 조건 비교), 7~11쪽(재사용과 게임 규칙 보존)을 광산 파트에 적용했다. 12~19쪽의 배칭·인스턴싱·컬링은 렌더 병목을 먼저 확인해야 하므로 이번 코드 변경 범위에 포함하지 않았다.

실제 프로젝트 `C:/work/forest`, Unity `6000.3.11f1`, MCP 인스턴스 `forest@88d9c3bf535d4dda`에서 확인했다. 직전 GitHub 업데이트 `22ada25`의 연출·굴착 수정 위에 적용했다.

## 변경

- `Assets/Game/Scripts/Mining/ForestVoxelWorld.cs`: 광석 노출 검사의 6방향 배열 공유, 같은 갱신의 노출 검사 중복 제거, 관찰자 좌표 1회 계산.
- 스트리밍의 전체 키 배열 복사 대신 제거할 키만 재사용 목록에 수집. 순회 후 제거하므로 딕셔너리 순회 중 변경하지 않는다.
- 셰이딩 후처리의 임시 목록 재사용. 스트리밍 타이머는 객체 생성 대신 타임스탬프 사용.
- 광산 컴포넌트가 없는 구역에서 `TryGetComponent`를 사용해 에디터의 누락 컴포넌트 조회 할당 방지.
- Profiler 마커 `Forest.Mining.Stream`, `Forest.Mining.RefreshOres` 추가.
- 기존 `.meta` GUID 유지. 새 집중 검사 `ForestMiningAllocationTests` 추가.

채굴 등급·내구도·보상·자동 회수·저장 형식, 스트리밍 거리·입구 사전 로딩·귀환 바닥 준비·5ms 생성 예산은 유지했다. 오프스크린이라는 이유로 판정이나 보상을 중단하지 않는다.

## 같은 조건에서 측정한 결과

에디터의 임시 Preview Scene, 16×16×16 셀, 간격 1m, 로드 거리 100m, 묻힌 광석 128개. 각 작업 8회 준비 후 32회 호출을 세 차례 측정했다. 생성·리로드 시간을 제외한 이미 안정된 상태의 비용이다. 원본 씬을 편집하거나 저장하지 않았다.

| 작업 | 수정 전 할당 횟수/32회 | 수정 후 | 수정 전 중앙 시간/32회 | 수정 후 |
|---|---:|---:|---:|---:|
| 광석 갱신 | 8,192 | 0 | 19.1311ms | 9.8653ms |
| 안정된 스트리밍 | 96 | 0 | 0.1275ms | 0.0465ms |

광석 갱신의 측정 구간 실행 시간 약 48.4% 감소. 전체 프레임이나 실제 플레이 FPS의 개선 비율이 아니다. 스트리밍의 절대 시간은 작으므로 전체 게임 성능 개선으로 과장하지 않는다. CPU/GPU 프레임 시간·드로우 콜·빌드 FPS는 이번 측정에 포함하지 않았다.

수정 전 각 시행 시간(ms): 광석 19.0911/19.1311/19.4688, 스트리밍 0.1058/0.1282/0.1275. 수정 후: 광석 9.4948/9.8653/9.9756, 스트리밍 0.0671/0.0462/0.0465.

할당 **횟수**는 `GC.Alloc` ProfilerRecorder의 sample.Count로 수집했다. sample.Value는 할당 바이트로 사용하지 않았다. 해당 에디터에서 `GC.GetAllocatedBytesForCurrentThread()`는 기존 배열 생성에도 0을 반환했으므로 근거에서 제외했다. 메인 스레드만 기록하고 호출이 끝나면 recorder를 중지·해제한다. [Unity 공식 수집 예제](https://docs.unity.com/en-us/engine/6000.0/script-reference/unity/profiling/profilerrecorderoptions/sumallsamplesinframe).

## 검증과 재현

`Assets/Game/Tests/QA/Editor/ForestMiningAllocationTests.cs`의 다음 세 NUnit 검사 메서드를 Unity MCP `execute_code`로 직접 호출했다. 각 메서드마다 Setup/TearDown을 실행해 Preview Scene을 정리했다.

- PASS: `BuriedOreRefreshDoesNotAllocateOrChangeState` — 128개 광석 반복 갱신 32회의 할당 0, 전후 직렬화 상태 동일.
- PASS: `SettledStreamingReusesMemoryAndReloadsCollidersWithoutChangingState` — 반복 할당 0, 먼 거리 이동 시 청크 제거, 복귀 시 콜라이더 개수 복원, 직렬화 상태 동일.
- PASS: `AllSixExposureDirectionsPreserveTierAndHitRules` — 여섯 방향 노출, 낮은 등급 거부, 정상 타격 1회 증가, 남은 수량 유지.

Unity 테스트 러너는 시작 단계에서 시간 초과되어 테스트를 시작하지 못했다. 러너 통과로 기록하지 않으며, 동일한 검사 코드의 직접 실행 결과다. Unity 컴파일 후 Console 오류 0개 확인.

측정 코드: `Tools/Checks/MiningAllocationSample.cs`. Unity MCP `execute_code`에 이 파일 내용을 전달하면 같은 격리 조건을 재현한다. 에디터 상태가 준비됐고 다른 테스트가 돌지 않는지 먼저 확인한다. 비용을 줄이기 위해 전체 QA·전체 씬 생성·에셋 재출력·장시간 반복은 실행하지 않았다.

## 남은 확인

독립 EXE/ZIP 재빌드, 목표 기기에서의 CPU/GPU 프레임 캡처, 자연스러운 실제 광산 플레이, 렌더링 병목 및 필요에 따른 풀링·인스턴싱·오클루전 비교는 미실행이다. CPU 급증이 의심되면 관련 작업을 중단하는 기존 규칙을 유지한다.

백업과 원시 실행 결과: `C:/Users/pkt10/ForestArena0620261201`. 런타임 파일의 최적화 전 백업과 기존 `.meta`가 있다.
