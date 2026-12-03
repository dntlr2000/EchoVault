# M9 — 에코 코어 회수 후 제한 시간 탈출

기준일: 2026-09-08. M0~M8 / `prototype-v0.1.0` 배포 이후의 추가 작업이다.
기존 ZIP·GitHub 릴리즈에는 M9가 포함되지 않는다. 이번 작업에서는 릴리즈하지 않는다.

## 설계와 적용 범위

대표 Baked Stage와 Runtime Remix Tier 0~2에 적용한다. Blueprint 없는 M1 장면은 기존 무제한 진행을 유지한다.
적 증원, 체크포인트, 재Bake, Content Key·Stable ID 변경, 패키지 갱신은 범위 밖이다.

`제한 시간 = max(45초, ceil((닫힌 비상문 복귀 거리 / 기본 이동 속도 × 1.6 + 15초) / 5초) × 5초)`

- Stage 준비에서 예산을 계산하고 코어 상호작용에 예고한다. 코어 회수 시 한 번만 시작한다.
- 대표: 267m / 6m/s → 90초. 열린 문 경로는 219m로 48m, 기본 속도 기준 8초를 절약한다.
- Remix도 같은 공식이다. Tier별 적 난이도는 유지하며 시간 계수는 추가로 줄이지 않는다.
- 대시·전투는 계산에서 제외한다. 문을 열거나 경로를 바꿔도 시간 예산은 변하지 않는다.
- NORA 편집·응답 대기는 실시간이다. 메뉴·포커스 상실은 기존 scaled simulation clock을 멈춘다. 포커스 복귀는 자동 재개하지 않는다.
- 남은 시간이 양수인 추출은 타이머를 멈추고 무제한 최종 선택으로 진행한다. 추출 API 자체가 마감을 검사해 같은 프레임의 0초 실패를 우선한다.
- 시간 초과는 체력을 변경하지 않고 `시설 봉쇄 — 추출 연결 차단`을 표시한다. 같은 임무·시드를 처음부터 재시작한다.

## 코드와 호환성

| 소유자 | 책임 |
|---|---|
| `EscapeCountdown` | 시간 공식·단일 시작·마감·경보 경계의 순수 계산 |
| `EscapeRouteService` | 최종 Blueprint 바닥 셀의 고정 순서 4방향 BFS와 필수 복귀 경로 검사 |
| `MissionEscapeController` | Stage 수명, 타이머·경보 단계·문 상태·현재 경로의 유일한 권한 |
| `MissionEscapeSnapshot` | HUD·음향·NORA·검증기가 공유하는 읽기 전용 상태 |
| `EscapeRoutePresenter` | 전용 재질과 두 런타임 MeshRenderer로 통로 점선/방향 화살표 표시 |
| `MissionDirector` | 기존 `FailMission()` 보존, 실패 원인 오버로드와 추출 마감 검사 |

`PlayerDroneController.BaseMoveSpeed`는 기본 속도의 읽기 전용 공개 값이다.
`MissionFailureReason`은 `None`, `DroneDestroyed`, `EscapeTimeout`을 구분한다. 기존 사망 호출자는 바뀌지 않는다.
새 서비스는 `GameFlowController` 및 제품 `DungeonStageBootstrap` 준비 절차에 붙인다.
필수 닫힌 문 복귀 경로나 비상문 Binder가 없으면 Stage 준비를 실패시킨다. Remix는 기존 6회 제한 후보·대표 대체 흐름을 따른다.
Scene 재시작/교체는 구독·Mesh·복제 재질·합성 음원을 해제하고 새 Stage에서 시계·경로를 초기화한다.
`GameVerificationFacade`의 기존 필드를 보존하며 탈출 상태 필드를 추가했다.

### 안내와 경보

- 출구 표식은 자동 공개한다. 중계기는 기존 NORA/스캔 공개 규칙을 유지한다.
- 셀 이동 또는 문 상태 변화 때 최대 4Hz로 경로와 Mesh를 갱신한다. 정지한 경로는 재생성하지 않는다.
- 닫힌 문을 우회하며 `VaultDoor.IsFullyOpen` 뒤에만 지름길을 사용한다. 벽을 가르는 대각선 연결은 없다.
- 청록 화살표 점선과 함께, 가려진 부분에는 절반 두께·낮은 알파의 보조 표시를 남긴다.
- 거리에는 `탈출 경로`를 명시한다. 경로가 유효하지 않으면 직선 거리를 대신 표기하지 않고 `확인 중`으로 표시한다.
- 상단 중앙 전용 타이머는 체력·목표·NORA 패널과 영역을 분리한다.

| 남은 비율/시간 | 경보 |
|---|---|
| 50% 초과 | 청록 카운트다운, 기존 경보 음악 |
| 50% 이하 | 황색 테두리·시스템 안내, 4초 간격의 낮은 경고 리듬 |
| 20% 이하 | 적색 최종 경고, 2초 간격 리듬, 제한적인 화면 가장자리 효과 |
| 마지막 10초 | 초 단위 경고음; 중복 리듬은 겹치지 않음 |

경보음은 0.22초/24kHz 합성 클립 하나를 기존 효과음 풀에서 재사용한다. M5 저작 음원 19개는 보존한다.
기존 음악 혼합 예산 안에서 경보 비중을 높이며 Master/Music/Effects 음량, 효과 강도·광량 변화 줄이기를 따른다.
추격 증원을 발생시키거나 발생했다고 안내하지 않는다.

## NORA V4 계약

- 요청 직전 snapshot에 탈출 준비/활성, 전체/남은 초, 경보 단계, 경로 유효성/거리, 실패 원인을 담는다.
- `escape_status` 관찰과 `escape_lockdown` Lore를 추가한다. 공식 V4 사실 31개, 한 사실 최대 512 UTF-8 바이트 계약을 지킨다.
- 시간·거리는 **질문 시점 관찰**이다. 실제 Backend 생성 대사는 유지하며 매초 요청하거나 고정 Mock 대사로 대체하지 않는다.
- 연속 감소하는 초·거리·경보 단계는 소비자 신선도 해시에서 제외한다. 임무 단계·실패 원인·탈출 활성·문 등 권한 상태는 계속 검사한다.
- 시간만 경과한 응답은 허용하고 실패/추출 후 늦게 도착한 대사·행동은 거부한다. 필수 경고는 시설 HUD·음향에서 즉시 전달한다.
- 편집 안내는 `통신 중에도 탈출 시간 진행`을 명시한다.
- 게임 지식·Lore·`M3NoraSceneFactory` 기본 생성 문구를 함께 갱신했다. 기존 OFFLINE 안전 응답 정책은 유지한다.

## 자동 검증

원본을 Unity로 열지 않고 E: 외부 사본에서 검증한다. 최종 실행 결과를 아래에 기록한다.

- EditMode: 시간 공식·올림·최소값, 단일 시작/실패, 경보 경계, 대표 267m/219m, 경로 단절 거부, V4 용량·합성 음원.
- Remix: Tier마다 고정 10개 런을 두 번 실제 RuntimeBuild로 생성해 경로·시간 재현성을 비교한다(총 30개 런).
- PlayMode: 회수 전후, 0초 추출 경쟁, 실제 사망, 체력 보존 시간 초과, 정지/포커스/채팅, 동일 대표·Remix 재시작, 두 최종 선택, NORA 지연 대사·행동.
- Windows: 지정 `$unity-player-verification`의 `INSTRUMENTED_STANDALONE / Mono`, 소스 전용 공개 API/Player 내부 입력 시나리오. 원본 `result.json`이 최종 판정이다.
- 정적 검사: 대표 바닥 446셀의 독립 BFS 267m/219m/90초, 새 메타 GUID·참조, 기존 Bake/Packages/ProjectSettings 변경 없음.

제품 전체 EditMode **77/77**, PlayMode **56/56**, 실패·스킵 0으로 통과했다.
최종 Windows Player 원본 판정은 **`PLAYER_VERIFIED`**다. `INSTRUMENTED_STANDALONE / Mono`,
37/37 assertion, 요청한 캡처 6/6, 빌드 오류·경고 0, Player 종료 코드 0이다. 원본 프로젝트와 `.git`은 검증 중 `UNCHANGED`였다.
이 모드는 Standalone 시나리오 검증이며 Test Player NUnit 실행 성공으로 확대 해석하지 않는다.

- [EditMode 원본 XML](E:/CodexValidation/EV9/Evidence/EditMode.xml) · [PlayMode 원본 XML](E:/CodexValidation/EV9/Evidence/PlayMode.xml)
- [최종 Player 판정](E:/CodexValidation/EV9P/s-818beda63b1149c09b474d6682eed26c/result.json) · [시나리오 상세](E:/CodexValidation/EV9P/s-818beda63b1149c09b474d6682eed26c/scenario-result.json)
- [Player 로그](E:/CodexValidation/EV9P/s-818beda63b1149c09b474d6682eed26c/player-runtime.log) · [빌드 보고서](E:/CodexValidation/EV9P/s-818beda63b1149c09b474d6682eed26c/build-report.json)
- [정적 자산·거리 검사](E:/CodexValidation/EV9/Evidence/StaticData-Final.json) · [재현 시나리오](E:/CodexValidation/EV9/Scenario/M9EscapeScenario.cs)

최종 `result.json` SHA-256: `fc26b851131e56a0fc772bb9f96d8e8ce2c81dca9d272c0ea4e72d1b8531b040`.
Player에서 90초를 가속 없이 기다려 체력 100을 유지한 시간 초과 실패를 확인했다. 닫힌 문 충돌·대시 차단,
완전 개방 후 통과, 기본 속도 CharacterController 이동과 실제 추출 Trigger, 동일 시드 재시작, Tier 0~2,
두 최종 선택, M1 무제한 진행도 확인했다. 시간 테스트 중 적은 경직시켰지만 벽·문·캐릭터 Collider는 보존했다.
전투 난이도나 실제 Backend 대사의 품질을 이 결과로 승인하지 않는다.

Tier별 10개 결정적 RuntimeBuild 런의 제한 시간 범위는 Tier 0: 50~80초, Tier 1: 45~70초, Tier 2: 50~80초였다.
6개 캡처를 별도로 육안 확인해 상단 타이머·청록 경로·가림 보조선·실패/최종 선택 표시를 검사했다.
최종 경고 배너의 줄바꿈 잘림을 발견해 한 줄로 줄였고 타이머는 28pt로 키운 뒤 다시 전체 검증했다.
[최종 경고 캡처](E:/CodexValidation/EV9P/s-818beda63b1149c09b474d6682eed26c/screenshots/escape_critical.png)는
1280×720에서 잘림이 없는 증거이며, 여러 해상도와 실제 움직임의 가독성 승인은 수동으로 남긴다.

### 실패·차단 시도 이력

초기 시나리오의 assembly 참조 누락과 제품 16개/내장 marker 포함 18개 구분 오류를 수정했다.
검증기 Windows PowerShell 실행 전제와 다른 Unity 프로세스가 없는 순차 실행 조건도 맞췄다.
중간 두 번은 플레이 종료 시 `D3D12Core.dll` 접근 위반(`0xc0000005`)으로 원본 판정이 `VERIFICATION_BLOCKED`였다.
[Windows 오류 기록](E:/CodexValidation/EV9/Evidence/Windows-PlayerExit-Events.json)과 각 시도의 원본 판정을 보존한다.
최종 재실행은 정상 종료했지만 그 사실만으로 앞선 예외의 근본 원인이 해결됐다고 단정하지 않는다.
그래픽 설정·Unity·패키지를 변경하거나 임의 실행 인자로 우회하지 않았다. 수동 검수 중 재발하면 종료 로그를 함께 남긴다.

패키지 테스트까지 포함한 최초 광범위 EditMode 실행은 262건 중 249 통과/13 실패였다. 그중 제품의 옛 음원/Lore 개수 기대값 2건은
새 합성 음원과 V4 사실 계약을 검사하도록 보완하여 위 제품 전체 재실행에서 통과했다. 나머지 11건은 AI Character Kit의 미설치
선택형 Sample Scene/Prefab fixture를 요구하는 SDK 테스트다. 패키지·제품 자산을 추가 Import하거나 결과를 성공으로 고치지 않았으며
원본은 `Evidence/EditMode-All-Initial.xml`과 로그에 보존한다. 기존 승인이나 정적 컴파일을 M9 Player 성공으로 대체하지 않는다.
검증 루트 `E:/CodexValidation/EV9`, Player 영수증 루트 `E:/CodexValidation/EV9P`.

## 수동 승인 — 미완료

현재 프로젝트의 `Assets/Game/Scenes/M2_EchoVault.unity`를 열어 Play한다. 대표 임무를 완료한 뒤
`다음 Remix Run`으로 Tier 0~2를 확인할 수 있다. 기존 `v0.1.0` 배포 ZIP에는 M9가 없으므로 검수에 사용하지 않는다.

| ID | 절차·승인 기준 |
|---|---|
| M9-H01 | 대표 90초 예고를 읽고 일반 전투·대시를 섞어 복귀한다. 압박감과 납득 가능한 여유, 문 개방 48m 절약 체감을 비교한다. |
| M9-H02 | Tier 0/1/2에서 여러 Remix를 완주한다. 거리별 예산과 적 난이도 조합, 같은 시드 실패 재시작을 확인한다. |
| M9-H03 | 1280×720/1920×1080에서 코너·복도·벽 가림의 청록선, 방향, 상단 타이머와 기존 UI 겹침을 확인한다. 플레이어·적 가독성도 본다. Player 종료 예외가 재발하면 로그를 보존한다. |
| M9-H04 | 50%/20%/마지막 10초 경고음 부담을 평가한다. 효과음 0, 낮은 Master, 효과 강도 0, 광량 변화 줄이기 조합도 확인한다. |
| M9-H05 | 실제 V4 Backend에서 '남은 시간?', '다음 목표?', '문을 열면 시간이 늘어?'를 묻는다. 질문 당시 상태를 자연스럽게 말하는지, 편집/대기 중 시간 진행, 늦은 응답 거부, 실제 한글 IME·편집 종료 후 조작감을 확인한다. |

## 증거 보존과 정리

작업 종료 시 소유한 검증 복제본·빌드·Library·임시 컴파일 DLL·중간 산출물을 제거한다.
최종 판정 원본 JSON, 필수 로그·XML, 선별 캡처, 재현용 시나리오 소스, 정리 영수증은 보존한다.
실패 시도의 로그·판정도 성공과 구분해 남긴다. 원본 소스·기존 릴리즈·사용자 진행 자료·다른 작업 폴더는 정리하지 않는다.

2026-09-08 정리 완료: 소유한 복제 프로젝트·빌드·캐시 등 **11개 경로, 10,940,913,280바이트(10.19 GiB)**를 제거했다.
7회 검증의 원본 `result.json` SHA-256은 제거 전후 동일하다. 필수 로그·XML·6개 상태의 선별 캡처와 재현 시나리오는 보존했다.
[정리 영수증](E:/CodexValidation/EV9/Evidence/Cleanup-Receipt.json)에 정확한 경로·크기·보존 판정 해시를 기록했다.
삭제한 생성물은 소스에서 재생성 가능하며, 원본 프로젝트의 `Library`는 만들지 않았다.
