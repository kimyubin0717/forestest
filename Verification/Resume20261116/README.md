# 재개 검증 · 2026-11-16

## 완료한 수정

- 원본 `C:/work/forest`, Unity 6000.3.11f1, `forest@88d9c3bf535d4dda` 실행 복구. 잠금 오류 없이 연결했고 시작 시 Console error 0개였다. 종료 시 원본 gameplay 씬/EditMode.
- **독립 실행 결함 수정:** 최초 헤드리스 실행에서 기본 도구의 `CollisionMeshData ... non-accessible` 오류14건 재현. `ForestToolContactLimiter.Bind`의 런타임 convex MeshCollider 생성에 필요한 CPU 데이터가 없었다. 도끼/괭이/망치 FBX의 ModelImporter Read/Write 및 곡괭이 머리 Mesh의 `m_IsReadable` 활성화. 드릴은 이미 readable 상태이며 미사용 삽·플레이어는 수정하지 않았다.
- **엔딩 문구 수정:** 두 줄 감사 문구의 실제 필요 높이38.26px보다 영역32px가 작았다. 56px로 확대하고 `ending-1280x720.png`에서 두 줄과 버튼 간격 확인.
- 원본 씬·플레이어 프리팹·승인 몸/팔 FBX·도구3개 FBX의 해시와 변경 자산 GUID를 보존했다. 곡괭이 머리 asset은 읽기 플래그 한 줄만 바뀌었다. `preservation.json` 참고. Unity가 FBX meta의 importer 직렬화 버전을 갱신한 것은 형상 변경이 아니다.

## 집중 검사

자동 테스트 총29개 통과. 별도 런타임 확인31개는 테스트 수와 합산하지 않는다.

| 범위 | 결과 | 증거 |
|---|---|---|
| 광산 PlayMode | 5/5: 국소 굴착, 실제 바닥/왕복, 청크 경계, 안전 귀환, 가방 포화 광석/지형 복원 | 첫 MCP job `567192b0908f4963ba3944829740a7e0` |
| 차량 | 13/13: 속도, 얇은 벽, 비정상 입력, 승차 해제 | `vehicle-playmode.xml` |
| 장비/깊이/저장 | 4/4 | MCP job `e73515a97c6e47a68189edf1a4ea662d` |
| 반복굴착 및 드릴 벽 분리 | 3/3 | `stress-and-drills.xml` |
| 도구 메시 읽기 설정 회귀 | 4/4 | `tool-readable-regressions.xml` |
| 원본 광산 추가 런타임 확인 | 19/19: 3/7/13/20m 전후, 장비 선택/등급, 파일 저장·읽기·적용 후 굴착/장비 유지 | `mining-live-checks.txt` |
| 엔딩 추가 런타임 확인 | 12/12: 빚 조건, 기록 취소/재열람, A→B/B→A, 이어하기, 저장 실패 롤백·재시도 | `ending-checks.txt` |

일부 검사에서 MCP 완료 콜백이 누락되어 Unity XML로 종료/통과를 확인하고 orphan job만 해제했다. 존재하지 않는 테스트 필터는 통과로 세지 않았다. 검사는 별도 임시 씬 또는 QA 런타임에서 수행했고 기존 사용자 세이브를 덮어쓰지 않았다. QA 저장 파일은 이 검증 폴더에 있다.

## 성능 및 독립 빌드

- 에디터 격리 월드에서192/192회 굴착. 브러시당 갱신 청크<=8, 누적 저장/복원 동일성 및 MeshCollider/렌더 메시 일치 확인.
- 굴착 중앙값23.3527ms, p95 33.7651ms, 최대51.274ms. 격리 프레임 p95 36.469ms.
- JSON355,029 bytes. 캡처+직렬화7.2111ms, 복원168.626ms. Unity 할당 메모리807,196,756→809,811,402 bytes. `measurements.json` 참고.
- 위 수초간 에디터 측정은 빌드 FPS·GPU 성능·장기 누수 보장이 아니다. 이 수치만으로 최적화 변경을 추가하지 않았다.
- 최종 Windows 개발 빌드: `C:/Users/pkt10/ForestBuildQA20261116/Forest.exe`, 456,542,265 bytes(435.39MiB), 증분18.2초, 오류0/경고485. `build-summary.txt` 참고. 경고는 주로 설치된 Sentis/ConvGeneric 셰이더 변형이며 패키지를 삭제하거나 바꾸지 않았다.
- 수정본 헤드리스 시작에서 동일 CollisionMeshData 오류0, 예외0 확인. 최초/수정본 로그는 `standalone-smoke.log`, `standalone-fixed-smoke.log`. GPU 화면이나 직접 플레이 통과 판정은 아니다. 실행한 QA 플레이어만 종료했다.

## 캐시 정리와 보존

사용 중인 Unity 프로세스의 프로젝트 경로와 링크 여부를 확인하고, 미사용 `C:/Users/pkt10/forest-approved-qa/Library` 및 `Logs`만 삭제했다. 43,784개 파일, 2,491,330,838 bytes(약2.49GB/2.32GiB). `cache-cleanup.json` 참고.

복사본의 Assets/Packages/ProjectSettings, Temp 복구 백업, 원본 Library, Blender 원본, 역사 기록, 저장 파일은 보존했다. 복사본을 다시 열면 Library가 재생성되어 첫 임포트가 오래 걸린다. 복사본과 원본의 게임 스크립트·패키지·프로젝트 설정은 최초 비교에서 일치했고 원본 복구 씬/Mobile_RPAsset 차이는 덮어쓰지 않았다(`source-comparison.json`).

## 남은 범위

광산 입구 화면은 확인했으나 사용자 창 포커스/입력이 감지되어 OS 입력 조작을 중단했다. 직접 제스처 플레이, 독립 빌드 대량 굴착·장시간 성능, 자연스러운 전체 엔딩 진행, 축제·후일담·크레딧/차량 시각 동작, 경제 진행 속도와 나머지 UI 해상도 검수는 미완료다. 전체 씬 재설치·모델 재생성·FBX 전체 재출력·전체 테스트는 실행하지 않았다.