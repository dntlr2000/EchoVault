# H-05 비상문 재배치 결과

- 반영일: 2026-09-04
- 상태: **M6-09 재배치·Bake·소비자 자동 검증 및 H-05 사용자 승인 완료**
- 후속 상태: 당시 확인한 벽 가림은 M7의 `M6-10` 카메라 보완과 Mono Player 검증으로 해결했다.

## 현재 반영 결과

기존 Blueprint를 재생성하지 않고 비상문을 허브 동쪽 **`(20,9)`, yaw 90°**로 옮겼다.
LevelMaker Override 수정·재Bake·modular package/handoff 갱신과 소비자 Import까지 반영했다.
Stage-local 위치는 `(0,0,-31.5)`다. 문이 닫혔을 때는 하단 `room:6 → room:4` 경로로 우회하고,
경보 복귀 때 NORA로 직결 통로를 열 수 있다.

| 측정 | 이전 | 현재 |
|---|---|---|
| 코어→추출 바닥 최단 경로, 개방 | 73셀 / 219m | 73셀 / 219m |
| 코어→추출 바닥 최단 경로, 차단 | 75셀 / 225m | 89셀 / 267m |
| 개방 이득 | 2셀 / 6m | **16셀 / 48m** |
| 차단 후 연결 | 445셀 | 445셀과 다른 미션 배치 15개 모두 도달 |

실제 Player에서 같은 Collider·드론 반경을 적용한 경로 비교도 개방 72셀 / 차단 88셀로 48m 차이다.
물리 경로는 Blueprint exit `(32,32)`에서 시작하므로 코어 배치 `(33,32)`에서 시작하는 위 그래프와 한 셀 차이가 있다.
NORA GameObject 전체 제거 후 **88셀 / 264m** 하단 우회를 CharacterController로 이동하고 실제 추출 Trigger에 진입했다.
중간 Teleport는 없고 적 AI만 격리했으며 Collider는 유지했다. 전투 포함 완주 시간의 검증은 아니다.

### 보존과 호환성

- stageId, seed `1124437154`, StableV2 `2`, 41×40, 셀 3m, 벽 3.01m, 10방/446셀과 원본 Blueprint 바이트를 보존했다.
- `echo.gimmick.emergency_gate`, `override:v1:echo-vault-emergency-gate`, 다른 15개 배치와 모든 식별자·이름·재질·카탈로그를 보존했다.
- 기존 비상문 레코드의 cell·localPosition·yaw·파생 progression만 변경했다. Baked Prefab을 직접 이동하지 않았다.
- LevelMaker에 `Tools/Rogue Dungeon Lab/ECHO VAULT H-05 비상문만 재배치·재Bake` 메뉴를 추가했다.
  기존 생성 메뉴도 이 대표 Source에서 새 위치를 유지한다. 다른 맵의 선택 정책과 Core/Lab/Baking API는 변경하지 않았다.
- 배치 계획의 멱등성, 잘못된 Source/hash·중복/누락 ID·점유·잘못된 방향·단절·단축 이득 부족 거부를 검사했다.
- 소비자 문·Binder·NORA·드론·카메라 런타임 코드는 기존 바이트와 동일하다. 고정 hash와 방향 독립 물리 테스트만 갱신했다.
- 동일 시드라도 이전 final hash의 RunState는 기본 Reject 정책으로 거부한다. 저장 상태를 임의 삭제하거나 migration하지 않았다.
- 이전 Bake와 사용자 RC1 추출본은 보존했다. Unity 실행은 E: 외부 사본에서만 수행했다.

현재 Override는 `bc4d00f1bc792fa288480fd14de8c78f0bff85f9bc6a24c6552c14dd90f8a2da`,
Final은 `4878e1b4980801068957ee2a95813094a1fe59e7fa2f62609fc8605eb9ca2813`이다.
나머지 현재 고정값은 [M2 소비자 계약](ECHO_VAULT_M2_INTEGRATION.md)을 따른다.

## 자동 검증

증거 루트: `E:/CodexValidation/EchoVaultH05Relocation_20260904`.

| 검사 | 결과 | 근거 |
|---|---|---|
| LevelMaker 전체 EditMode / PlayMode | 112/112 · 11/11 | [Edit XML](E:/CodexValidation/EchoVaultH05Relocation_20260904/AuthoringEdit_01/Tests.xml) · [Play XML](E:/CodexValidation/EchoVaultH05Relocation_20260904/AuthoringPlay_01/Tests.xml) |
| 소비자 전체 EditMode / PlayMode | 33/33 · 37/37 | [Edit XML](E:/CodexValidation/EchoVaultH05Relocation_20260904/ConsumerEdit_01/Tests.xml) · [최종 Play XML](E:/CodexValidation/EchoVaultH05Relocation_20260904/ConsumerPlay_02/Tests.xml) |
| 지정 skill Mono Player | **111/111, PLAYER_VERIFIED**, 캡처 41/41 | [원본 result](E:/CodexValidation/EchoVaultH05Relocation_20260904/player/s-3c63ad58141641649364aede3b635b10/result.json) |
| 계측 Player / 비계측 RC2 빌드 | 각각 오류 0, 경고 0 | [Player 빌드](E:/CodexValidation/EchoVaultH05Relocation_20260904/player/s-3c63ad58141641649364aede3b635b10/build-report.json) · [후보 빌드](E:/CodexValidation/EchoVaultH05Relocation_20260904/Candidate_01/M6_CANDIDATE_BUILD.json) |

지정된 `unity-player-verification`의 `INSTRUMENTED_STANDALONE`, Mono, `BuildOptions.None`을 사용했다.
원본 stdout/result/receipt를 수정하지 않았고 원본 프로젝트 입력·`.git` 보존 판정도 `UNCHANGED`다.
닫힌 문 양방향 이동·대시 차단, 열린 문 실제 키 입력 양방향 통과, 고정 문틀·수납 셔터,
NORA 경보 단계·8m·1회 조건, 기존 M1~M6 진행·입력·두 엔딩·Clean Restart를 검사했다.

최초 소비자 PlayMode는 개방 문 검사 ray가 플레이어 자신을 맞혀 36/37이었다. 테스트에서 자기 Collider를
제외하고 37/37을 재확인했다. 게임 충돌을 완화하거나 실패 XML을 수정하지 않았다.
첫 Player 시도는 다른 검증용 Unity 빌드가 실행 중이어서 차단됐다. 종료 후 순차 재실행했고 차단 영수증도 보존했다.

## 후속 처리: 시야와 사람 승인

**`M6-10`: 새 가로 통로의 앞쪽 벽이 드론 대부분을 가렸다.** 닫힘·열림과 양쪽 접근 화면에서 확인한 뒤,
Stage 셀·벽 높이 기반 안전 시야와 실제 가림 시 오버헤드 보조 시점을 고정/랜덤 맵 공통 카메라에 적용했다.
사용자는 H-05 이동·권한·우회 기능을 통과로 승인했고, 후속 카메라 동작은 M7 Mono Player에서도 통과했다.

[닫힌 문 화면](E:/CodexValidation/EchoVaultH05Relocation_20260904/player/s-3c63ad58141641649364aede3b635b10/screenshots/m4-emergency-gate-closed.png) ·
[열린 문 복귀 화면](E:/CodexValidation/EchoVaultH05Relocation_20260904/player/s-3c63ad58141641649364aede3b635b10/screenshots/h05-gate-open-return.png) ·
[화면 검수 기록](E:/CodexValidation/EchoVaultH05Relocation_20260904/VISUAL_QA.md).

당시 자동 통과는 가림 해결이나 H-05 승인을 뜻하지 않았으나, 이후 사용자가 단축 체감·전투 완주·OS IME·음향·성능을
[수동 체크리스트](M6_MANUAL_ACCEPTANCE.md)에서 모두 통과로 확인했다. 후속 시야 구현의 최종 주관적 체감은
[M7 완료 보고](M7_COMPLETION.md)에 별도로 남긴다.
새 [RC2 ZIP](Distribution/M6/EchoVault_M6_Windows_RC2.zip)과 [manifest](Distribution/M6/EchoVault_M6_Windows_RC2.manifest.json)는
알려진 시야 문제를 명시한 재배치 검수용이다. 비계측 EXE 자체를 자동 실행한 것은 아니며 출시 승인이 아니다.

검증 후 이번 작업 소유 외부 사본·중복 빌드·캐시만 정리한다. 실제 용량은 `CLEANUP_RECEIPT.json`에 기록하며
로그/XML/JSON/PNG/시나리오/롤백·반영 파일 사본/RC2와 원본 프로젝트 Library는 보존한다.

## 이전 조사 기록 — 아래는 재배치 전 이력

이하 내용의 현재/제안/미완료 표현은 2026-09-03 조사 당시 상태다. 최신 반영·검증 결과는 위 내용을 따른다.

### 관찰과 원인

사용자는 현재 비상문이 두 방을 연결하는 통로에 있지만 바로 옆에도 같은 방을 잇는 통로가 있어
개방의 이점이 작다고 보고했다. 현재 `(32,20)`은 금고 `room:7`과 중계기 B `room:8` 쪽의
나란한 연결에 있다. 코어→추출 바닥 최단 경로는 개방 73셀, 차단 75셀로 2셀/6m만 달라진다.

LevelMaker `EchoVaultM2Authoring.BuildMissionPlacements`는 허브→금고 최단 경로의 약 74% 지점에서
통로·비점유 조건을 선호한다. `ReservePathCell`의 점수는 목표 인덱스와의 거리·방 여부이며,
우회 이득이나 유사한 평행 통로를 평가하지 않는다.
기존 자동 검증의 도달 가능성·충돌·NORA 권한 통과와, 이 문을 열고 싶은 이유가 충분한지는 별개다.

### 당시 추천 위치

**허브(room:2) 동쪽의 가로 통로 `(20,9)`**를 추천한다. 이 통로는 동쪽 중앙 분기와 허브를 연결하고,
닫혔을 때는 하단의 `room:6 → room:4` 경로를 이용할 수 있다.

| 항목 | 현재 | 재배치안 |
|---|---|---|
| cell | `(32,20)` | `(20,9)` |
| stage-local 위치 | `(36,0,1.5)` | `(0,0,-31.5)` |
| yaw | `0°` | `90°` — 동서 통로를 가로막는 방향 |
| 코어→추출 개방 | 73셀 / 219m | 73셀 / 219m |
| 코어→추출 차단 | 75셀 / 225m | 89셀 / 267m |
| 개방 이득 | 2셀 / 6m | 16셀 / 48m |
| 차단 후 연결 | 445셀 | 445셀, 나머지 미션 배치 15개 모두 도달 |

총 69개의 미점유 직선 1셀 통로 후보를 비교했다. 새 후보는 문이 닫혀도 모든 남은 바닥·목표가 연결된다.
같은 최대 16셀 이득을 주는 `(17,9)`~`(22,9)` 중 통로 중간인 `(20,9)`를 제안한다.
처음 탐사할 때는 하단 방을 우회하고, 경보 복귀 때 NORA로 직결 통로를 여는 용도가 명확해진다.

수치는 기존 문을 제거하고 새 후보 셀 하나만 차단한 **4방향 바닥 그래프 분석**이다.
새 방향 문틀·드론 반경·적 Collider를 반영한 물리 검증이나 실제 조작감 검수는 아직 하지 않았다.
[분석 원본](E:/CodexValidation/EchoVaultH05GatePlacement_20260903/PLACEMENT_ANALYSIS.json) ·
[입력 파일 SHA-256](E:/CodexValidation/EchoVaultH05GatePlacement_20260903/INPUT_HASHES.json).

### 당시 반영 작업 계획

맵 재생성은 필요하지 않다. **기존 Blueprint와 시드를 유지한 Override 수정 → 재Bake → 재Import**가 필요하다.

1. LevelMaker의 `EchoVault_M2_Overrides.asset`에서 기존 비상문 추가 레코드 하나의 cell·localPosition·yaw와
   파생 progression을 새 배치로 갱신한다. Transform Override만 바꾸면 논리 cell은 남으므로 그것만 적용하지 않는다.
2. `stageId`, `echo.gimmick.emergency_gate`, `override:v1:echo-vault-emergency-gate`, 다른 15개 배치와
   모든 기존 Stable ID·이름을 유지한다. seed `1124437154`, 41×40, 3m, 벽 3.01m, 10방/446셀도 보존한다.
3. 생성 메뉴를 다시 실행해도 현재의 74% 선택으로 돌아가지 않도록 대표 Stage의 확정 배치를 보존하거나,
   닫힘 연결성·실제 단축 이득을 검증하는 결정적 선택 규칙을 저작 코드에 반영한다. Core API는 바꾸지 않는다.
4. 기존 설정·재질과 Stage 원본을 보존한 채 새 Bake와 modular package/sidecar/handoff를 생성한다.
   source Blueprint/recipe/catalog planning hash는 그대로여야 하며, override/final/Bake/package hash는 다시 계산한다.
5. Codex_Remix1에서 새 패키지를 가져오고 `EchoVaultStageContract` 및 고정 좌표·해시 기대값을 새 handoff로 갱신한다.
   소비자 Transform만 옮기거나 Baked Prefab을 직접 수정하지 않는다.
6. 문 방향이 90°로 바뀌므로 기존 Z축/W 고정 물리 테스트를 문 로컬 축 기준으로 수정한다.
   폐쇄 이동·대시 차단, 개방 양방향 통과, NORA 8m/경보/1회 조건, NORA 없는 실제 우회와 Clean Restart를 검사한다.
7. 지정된 Mono Player 검증 후 새 후보를 만들고 H-05를 다시 직접 검수한다. 소유 임시 사본·빌드·캐시만 정리한다.

배치 수정은 LevelMaker 저작 프로젝트 작업을 수반한다. 이 문서는 변경안이며 새 Bake나 새 후보의 완료 보고가 아니다.
현재 RC1은 옛 위치를 포함한 이전 자동 검증 기준선으로 보존한다. 출시 후보 승인은 계속 보류한다.

### 이전 조사 검증

게임 소스 Assets/Packages/ProjectSettings 608파일은 기존 RC1의 기록과 동일하고 `git diff --check`도 통과했다.
이번에는 분석·문서만 작성했으며 Unity 실행, Stage 변경, Bake, ZIP 생성·삭제를 하지 않았다.
다만 조사 종료 시 기존 `Distribution/M6/EchoVault_M6_Windows_RC1.zip`은 해당 경로에 없고 manifest만 남아 있다.
ZIP의 현재 해시는 재확인할 수 없으며 이동·삭제 원인은 확인하지 않았다. 기존 자동 검증 증거는 보존돼 있다.
