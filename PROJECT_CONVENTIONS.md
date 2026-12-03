# ECHO VAULT 프로토타입 규칙 v0.1

- 상태: M0 기준선
- 적용일: 2026-09-03
- 대상 프로젝트: `Codex_Remix1`
- 대상 엔진: Unity `6000.5.3f1`

## 1. 목적과 적용 원칙

이 문서는 M1·M2에서 이미 사용 중인 파일, 타입, 자산, Content Key와 Stable ID 관례를 기록한다.
새 코드와 새 자산은 이 규칙을 따르되, 기존 이름을 이 문서에 맞추기 위해 소급 변경하지 않는다.

- 기존 파일명, 클래스명, Content Key, Stable ID가 현재 기준선의 우선 출처다.
- 이름 변경이 필요하면 참조 자산, Baked Stage hash, 검증 시나리오에 미치는 영향을 먼저 기록한다.
- 외부 패키지와 LevelMaker 산출물의 타입·파일명·namespace는 소비자 프로젝트에서 임의 변경하지 않는다.
- Codex가 작성하거나 수정한 C# 메서드에는 기능을 요약한 짧은 한국어 주석을 둔다.

## 2. 폴더와 Assembly 경계

게임 코드는 `Assets/Game` 아래에서 책임별로 나눈다.

| 경로 | 책임 |
|---|---|
| `Core` | 임무 상태, 공통 계약, 체력·실패·재시작 |
| `Player` | 이동, 입력, 무기, 대시, 스캔, 상호작용 |
| `DungeonIntegration` | LevelMaker Stage 로드, 계약 검증, Content Binder |
| `Enemies` | 적의 개별 행동 |
| `Gimmicks` | 중계기, 코어, 문, 레이저, 전력 셀, 탈출구 |
| `Presentation` | 카메라, HUD, 환경·VFX·음향·엔딩 표현과 실행 단위 정지/옵션 |
| `Verification` | 실제 상태의 공개 검증 계약과 명령줄 옵션으로만 켜지는 스모크 시나리오 |
| `Editor` | Scene·Prefab 생성과 Player 빌드 도구 |
| `Tests/EditMode` | 순수 규칙, 자산 계약, 결정성 검증 |
| `Tests/PlayMode` | Scene 통합 흐름과 Clean Restart 검증 |
| `Scenes` | 직접 실행하고 Build Settings에 등록하는 장면 |
| `Generated/M{n}` | 해당 마일스톤의 Editor Builder가 생성한 자산 |
| `Art/M4` | M4 FBX, 고정 import 설정, URP 재질과 import 측정 보고서 |
| `Resources/HeroAssets/M4` | 기존 Stable 객체에 런타임 연결하는 M4 Model Prefab Variant |
| `Art/M5` | 생성 코드를 보존하는 원본 WAV와 공유 URP 연출 재질·입자 텍스처 |
| `Resources/Presentation/M5` | 공유 연출 프로필; Stage/Bake와 분리된 런타임 참조 |

Assembly와 namespace는 다음 경계를 유지한다.

| 용도 | Assembly | namespace |
|---|---|---|
| Runtime | `CodexRemix1.Game.Runtime` | `CodexRemix1.Game` |
| Editor | `CodexRemix1.Game.Editor` | `CodexRemix1.Game.Editor` |
| EditMode Test | `CodexRemix1.Game.EditModeTests` | `CodexRemix1.Game.Tests.EditMode` |
| PlayMode Test | `CodexRemix1.Game.PlayModeTests` | `CodexRemix1.Game.Tests.PlayMode` |

Runtime Assembly는 Editor 또는 Test Assembly를 참조하지 않는다. Editor와 Test 코드는 Runtime의 공개
게임플레이 API를 사용하며, Player 전용 빌드에는 포함하지 않는다.

## 3. C# 이름과 공개 계약

- 파일 하나에는 같은 이름의 주 공개 타입 하나를 둔다. 파일과 타입은 `PascalCase`를 사용한다.
- 클래스, 구조체, enum, 메서드, 프로퍼티, 이벤트와 상수는 `PascalCase`를 사용한다.
- 인터페이스는 `IInteractable`, `IDamageable`, `IStunnable`처럼 `I` 접두사를 사용한다.
- private 필드와 매개변수는 `camelCase`를 사용한다.
- Inspector 입력은 public 필드 대신 `[SerializeField] private` 필드를 사용한다.
  단, `GameVerificationSnapshot`, `PresentationOptions`, `MissionPresentationProfile`처럼 명시적인 직렬화
  데이터 스키마의 필드는 예외다. 이 데이터 필드로 임무 상태 변경 권한을 노출하지 않는다.
- 한 GameObject에 하나만 존재해야 하는 컴포넌트는 `[DisallowMultipleComponent]`를 사용한다.
- 자동 검증이 필요한 동작은 장치 입력을 흉내 내지 않고 공개 게임플레이 메서드를 통해 호출할 수 있게 한다.
- 임무 상태의 단일 소유자는 `MissionDirector`다. UI, 적, 기믹과 검증 코드는 상태 필드를 직접 덮어쓰지 않는다.

새 타입의 namespace는 폴더를 그대로 중첩하지 않는다. Runtime 타입은 현재 관례대로
`CodexRemix1.Game`을 공유하고, Editor와 Test만 별도 namespace로 분리한다.

## 4. Scene, Prefab과 ScriptableObject 이름

### 프로젝트 소유 자산

- 마일스톤 Scene: `M{마일스톤 번호}_{역할}.unity`
  - 예: `M1_Graybox.unity`, `M2_EchoVault.unity`
- 마일스톤 생성 Prefab: `M{마일스톤 번호}_{역할}.prefab`
  - 예: `M1_PlayerDrone.prefab`, `M1_SecurityTurret.prefab`, `M1_Relay.prefab`
- 새 프로젝트 전용 ScriptableObject: `EchoVault_{역할}.asset`
- 특정 마일스톤에 고정된 ScriptableObject: `EchoVault_M{번호}_{역할}.asset`
- 기존 M1 Editor Builder 자산은 `Assets/Game/Generated/M{번호}` 아래에 두고 수동으로 부분 수정하지 않는다.
- M4는 제작 원본 `ArtSource/M4`, Unity 파생 자산 `Assets/Game/Art/M4`, 런타임 Variant
  `Assets/Game/Resources/HeroAssets/M4`, 전달 ZIP `Distribution/M4`로 분리한다. Blender 원본은 Unity import 대상이 아니다.
- M4 시각은 `HeroAssetLibrary`가 기존 Stable 루트 아래에 연결한다. Stage/Bake, Content Key, Stable ID와
  기존 M1 Prefab은 그대로 보존하고, 회전·이동은 `CoreRotor`·`Head`·`Panel` 같은 의미 자식에만 적용한다.
- 비상문은 고정 문틀, solid Collider가 있는 `Panel`, Collider 없는 `ShutterVisual`로 분리한다.
  시각적 수납은 `ShutterVisual`에만 적용하며 Collider나 Stable 루트의 배율을 바꾸지 않는다.

### LevelMaker 산출물

- `EchoVault_M2_Blueprint.asset`, `EchoVault_M2_Overrides.asset`,
  `EchoVault_M2_BakedStage.asset`처럼 제작 프로젝트의 이름을 그대로 유지한다.
- Baked 폴더의 `Version_<BakeId>/Stage.prefab`, `BakeManifest.asset`, `Floor.asset`, `Walls.asset`은
  manifest와 hash가 가리키는 산출물이므로 소비자 프로젝트에서 이름을 바꾸지 않는다.
- LevelMaker 산출물을 갱신할 때는 기존 파일 위에 임의 병합하지 않고 modular package 계약에 따라 다시 가져온다.

## 5. Content Key 규칙

제품 Content Key는 다음 형식을 사용한다.

```text
echo.<category>.<content_name>
```

- 모든 문자는 ASCII 소문자를 사용한다.
- 단어 구분은 `snake_case`를 사용한다.
- 현재 category는 `gimmick`, `enemy`, `destructible`, `prop`이다.
- 비교는 `StringComparer.Ordinal`과 동일한 대소문자 구분 비교를 사용한다.
- 소비자 코드에서 소문자 변환, trim, alias 또는 부분 일치로 보정하지 않는다.
- `builtin/` 접두사는 LevelMaker 소유 marker에만 사용하며 제품 Content Key로 새로 만들지 않는다.

현재 제품 Content Key는 다음과 같으며 이름을 변경하지 않는다.

| category | Content Key |
|---|---|
| gimmick | `echo.gimmick.relay` |
| gimmick | `echo.gimmick.vault_core` |
| gimmick | `echo.gimmick.extraction` |
| gimmick | `echo.gimmick.emergency_gate` |
| gimmick | `echo.gimmick.laser_grid` |
| enemy | `echo.enemy.turret` |
| enemy | `echo.enemy.patrol_orb` |
| destructible | `echo.destructible.power_cell` |
| prop | `echo.prop.data_cache` |

Content Key를 추가할 때는 LevelMaker catalog, `EchoVaultStageContract`, Binder 예상 수량, Baked hash와
EditMode·PlayMode·Player 검증을 같은 변경으로 갱신한다. 알 수 없는 제품 Content Key는 무시하지 않고
Stage 통합 실패로 처리한다.

## 6. Stable ID 규칙

수동 Override 배치의 Stable ID는 다음 형식을 사용한다.

```text
override:v1:echo-vault-<semantic-id>
```

- `<semantic-id>`는 ASCII 소문자 `kebab-case`를 사용한다.
- 동일 Stage 안에서 모든 Stable ID는 고유해야 한다.
- 역할이 같은 복수 배치는 `-a`, `-b` 또는 의미 있는 위치 접미사를 사용한다.
  - 예: `override:v1:echo-vault-relay-a`, `override:v1:echo-vault-turret-vault`
- Transform 위치, hierarchy 순번, 런타임 Instance ID에서 Stable ID를 다시 만들지 않는다.
- 저장 상태, relay 활성화와 spawn 제거 기록에는 원본 Stable ID 문자열을 그대로 전달한다.
- Enemy와 Destructible 제거는 Stable ID별 정확히 한 번만 기록한다.
- 기존 Stable ID 변경은 저장 호환과 Baked hash 변경이므로 새 Stage 버전 작업으로 취급한다.
- LevelMaker가 생성하는 built-in Stable ID는 제작 도구의 소유이며 소비자 코드에서 형식을 추정하지 않는다.

## 7. Input Actions 규칙

프로젝트 전역 Action Asset은 기존 파일과 GUID를 유지하는 `Assets/InputSystem_Actions.inputactions`다.
런타임 코드는 `Keyboard.current`, `Mouse.current` 같은 직접 장치 폴링 대신 `InputSystem.actions`에서
Action을 찾는다.

| Map | Action | 기본 바인딩 |
|---|---|---|
| Gameplay | `Move` | WASD |
| Gameplay | `Aim` | Mouse Position |
| Gameplay | `Fire` | Left Mouse Button |
| Gameplay | `Dash` | Space |
| Gameplay | `Scan` | Q |
| Gameplay | `Interact` | E |
| Gameplay | `Communicate` | T |
| Gameplay | `Pause` | Esc |
| UI | `Navigate`, `Submit`, `Cancel` | WASD, Submit, Cancel |
| UI | `Point`, `Click`, `MiddleClick`, `RightClick`, `ScrollWheel` | Mouse |

입력을 받아도 `MissionDirector`의 진행 조건을 건너뛰지 않는다. 게임 규칙 자동 검증은 Action 입력에 의존하지 않고
같은 공개 게임플레이 API를 호출해 규칙과 입력 장치 문제를 분리한다. UI 입력 회귀는 별도로 Player 내부의
가상 Input System 장치를 사용해 실제 Action과 클릭·포커스 경로를 검사한다. OS 한글 IME 조합은 수동 검사로 구분한다.

NORA 패널 표시와 텍스트 편집 포커스는 별개다. 입력창을 직접 클릭할 때만 편집을 시작하고,
WASD·방향키·Space·Enter·Tab 또는 패널/문서 재활성화로 자동 진입하지 않는다. 내부 TextField 편집 요소의
기본 포커스 위임은 보존한다. Escape·창 밖 클릭·전송·패널 닫기는 초안을 보존하며 편집을 해제하고,
해제된 바로 그 프레임의 입력은 게임 동작으로 재사용하지 않는다.

`NoraUiInputBridge`는 기존 EventSystem이 없을 때만 포인터 전용 EventSystem을 소유한다.
기존 UI Point/Click/RightClick/ScrollWheel을 참조하고 navigation/submit/cancel 액션을 연결하지 않는다.
Runtime의 `Unity.ugui` 참조는 이미 설치된 패키지를 사용하며 버전은 변경하지 않는다.
배치 Editor 가상 입력 검사는 `EditorInputTestScope` 안에서만 Game View 입력 정책·백그라운드 정책을 바꾸고
즉시 복원한다. 이는 게임 설정 자산 변경이나 실패 테스트 skip의 대체 수단이 아니다.

M5 이후 HUD와 UI Toolkit은 `MissionUiLayout`의 같은 배율을 사용한다. UI Toolkit은 런타임 복제
PanelSettings만 조정하며 원본 설정 자산을 덮어쓰지 않는다. 정지·최종 선택·실패·완료에서는 게임
동작과 늦게 도착한 NORA 행동을 거부한다. 정지 해제 프레임의 입력도 재사용하지 않는다.
`GameSessionController`가 소유한 시간·음향 정지는 Scene 교체 전에 복원하고, 옵션은 실행 중 메모리에만 둔다.

## 8. Player 검증 규칙

- Player Verification Pipeline은 프로젝트 UPM 의존성으로 복사하지 않고 Codex 세션 skill을 우선 사용한다.
- 해당 skill이 현재 세션에 노출되지 않으면 기존 `M1PlayerSmokeRunner`와 `M2PlayerSmokeRunner`를
  명령줄 fallback으로 사용한다.
- 일반 Windows64 스모크 Player는 `Mono2x` 스크립팅 백엔드와 Development 옵션으로 빌드한다.
  명시적으로 지정한 skill의 `INSTRUMENTED_STANDALONE` 모드는 검증기의 고정 `BuildOptions.None`
  비개발 빌드 계약을 따른다. 이 경우에도 backend는 Mono로 지정하고 실제 모드·옵션을 보고한다.
- M1은 `-m1Smoke`, M2는 `-m2Smoke` 인자가 있을 때만 자동 시나리오를 실행한다.
- 검증 공개 표면은 `GameFlowController`의 시작·재시작, `MissionDirector`의 상태·명령,
  `DungeonStageBootstrap`의 `IsReady`·`FailureMessage`·Stage 이벤트와 각 게임플레이 컴포넌트의
  명시적 동작 메서드다.
- M6 `GameVerificationFacade.Capture`는 필수 서비스·자산·식별자를 실제로 읽고 누락 시 예외로 실패한다.
  외부 시나리오는 이 계약과 기존 공개 동작, Player 내부 가상 입력만 사용하며 private 상태를 덮어쓰지 않는다.
- 최종 로컬 후보는 `M6CandidateBuilder`로 외부 사본에서 Windows64 Mono/None으로 빌드한다.
  Editor·NUnit·TestRunner·검증 하네스가 들어가면 실패한다. 같은 소스의 계측 Player 판정과
  비계측 후보 EXE의 수동 실행 승인은 서로 다른 증거다.
- skill 실행의 최종 성공은 도구가 생성한 원본 JSON 판정으로만 보고한다. 로그·프로세스·스크린샷은 보조 증거이며
  실패 판정을 변경하지 않는다. fallback 스모크는 로그 marker, 프로세스 종료 코드와 결과 상태를 함께 확인한다.
- EditMode·PlayMode 성공만으로 Player 성공을 대체하지 않으며, 자동 Player 성공도 조작감 수동 승인을 대체하지 않는다.
- 검증 도구가 native Player 로그와 부가 성능 결과까지 E:로 출력하는지 먼저 확인한다. `0.4.0 TEST_PLAYER`의
  C: 중복 출력 문제와 후속 실행 제한은 `NORA_M3_OFFLINE_MODE.md`의 출력 경로 주의를 따른다.
- `INSTRUMENTED_STANDALONE`의 E: Player 로그 지원을 확인한 경우 해당 모드를 사용할 수 있다.
  Editor 배치 UI 테스트의 실패는 실제 Player의 대응 시나리오 통과와 별도로 기록하고 숨기거나 skip으로 바꾸지 않는다.
- 검증 루트는 `E:/CodexValidation`, 임시 루트와 `TEMP`/`TMP`는 `E:/CodexTemp`다. C:에 검증 복제본·빌드·캐시·로그를 만들지 않는다.
- 작업 종료 시 **이번 작업이 소유한** 복제 프로젝트·Player build·Library/Intermediate·임시 컴파일·중간 산출물을 제거한다.
  삭제 전 절대 경로·소유권·실행 중 프로세스/참조가 없음을 확인하며 루트나 다른 작업 폴더를 재귀 정리하지 않는다.
- 원본 판정 JSON, 필수 Editor/Player 로그·XML, 선별 캡처와 재현에 필요한 시나리오/영수증을 먼저 보존한다.
  실패 시도도 최종 성공과 구분해 남기며, 제거 경로·바이트 수·보존 파일·판정 해시를 정리 영수증에 기록한다.
- 원본 소스·저작 자산·기존 배포물·사용자 파일·rollback 자료는 임시 산출물로 취급하지 않는다. skill 원본 판정은 수정하지 않는다.
- 지정 Player skill이 다른 Unity 프로세스 실행을 거부하면 Editor 테스트와 순차 실행한다. Windows PowerShell 호스트 등
  검증기의 실행 전제를 따르며, 실행 환경 차단을 다른 모드의 성공으로 덮어쓰지 않는다.

### M9 탈출 상태 계약

`MissionEscapeController`만 제한 시간·경보 단계를 소유한다. UI·음향·NORA·검증기는 같은 읽기 전용 snapshot을 쓴다.
실제 바닥 경로로 예산을 계산하고 문 완전 개방 뒤 안내만 단축한다. 시간 초과는 기체 파괴와 별도 원인이며 체력을 변경하지 않는다.
NORA의 연속 시간·거리 값은 요청 당시 관찰이지 응답 폐기용 권한 해시가 아니다. 종료/실패/Stage 상태 변경은 계속 검사한다.
설계값·검증·수동 승인은 [M9_ESCAPE_PRESSURE.md](M9_ESCAPE_PRESSURE.md)를 따른다.

## 9. 규칙 변경 절차

프로토타입 규칙을 변경할 때는 다음을 한 변경 단위로 처리한다.

1. 변경 이유와 호환성 영향을 문서에 기록한다.
2. 기존 자산을 소급 변경해야 한다면 대상 참조와 rollback 방법을 먼저 확인한다.
3. 관련 계약 테스트를 추가하거나 갱신한다.
4. EditMode, PlayMode와 Mono Windows Player 검증을 실행한다.
5. `ROADMAP.md`와 해당 마일스톤 인계서를 갱신한다.

`v0.1`은 M1·M2 기준선을 설명하는 프로토타입 규칙이다. 정식 제작 규칙으로 승격할 때는 기존 이름을
자동 정리하지 않고 별도 버전에서 migration 범위를 승인한다.
