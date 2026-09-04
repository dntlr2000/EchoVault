# ECHO VAULT M2 소비자 통합 인계서

- 재통합 완료일: 2026-09-03
- H-05 비상문 재배치 반영일: 2026-09-04
- 소비자 프로젝트: `E:\Unity\Codex_Remix1`
- 제작 프로젝트: `E:\Unity\LevelMaker`
- 통합 상태: seed `1124437154`와 기존 Blueprint를 보존한 비상문 재배치·물리·Player 검증, H-05 수동 승인과 M6-10 시야 보완 완료.

## 1. 반영 결과

2026-09-04 H-05 후속으로 기존 비상문 Override 하나를 `(20,9)`, yaw 90°로 옮기고 재Bake·재Import했다.
Blueprint 바이트·seed·recipe/catalog/source hash·다른 15개 배치·모든 식별자·재질·설정을 보존했다.
현재 대표 Bake version은 `Version_2daf03ebd0d444d09d9f434f4352a70b` 하나다. 이전 두 Bake는 M7 참조 검사 뒤 제거했다.
대표 Stage Definition/Override/고정 hash는 유지하고, 런타임 Binder/NORA/카메라는 대표와 절차 생성 Remix를 함께 지원하도록 확장했다.
최신 결과는 [M7 완료 보고](M7_COMPLETION.md), 재배치 이력은 [H-05 보고서](H05_EMERGENCY_GATE_RELOCATION.md)를 따른다.

LevelMaker Core `0.13.0`을 `Packages/com.dntlr2000.rogue-dungeon-lab.core`에 임베디드 패키지로 설치하고,
modular unitypackage의 ECHO VAULT Stage 자산만 `Assets/EchoVaultAuthoring`에 가져왔다. modular 배포물에는
Core, Editor, Tests assembly가 포함되지 않으므로 소비자 프로젝트의 런타임·에디터 경계를 유지한다.

대표 실행 씬은 `Assets/Game/Scenes/M2_EchoVault.unity`이며 Build Settings의 첫 장면이다.
`DungeonStageBootstrap`이 Baked Definition을 `RogueDungeonGenerator`에 전달하고, 생성 완료 후
`DungeonContentBinder`가 Content Key와 Stable ID를 M1 게임플레이 컴포넌트에 연결한다.

이번 재통합은 package SHA-256·sidecar 경로 31개·GUID 충돌을 먼저 검사하고, 승인된 자산과 `.meta`를
동일 바이트로 반영한 뒤 E:의 별도 Unity 사본에서 import/로드를 검증했다. 기존 자산 4개 갱신,
새 Bake 자산 4개 추가, 재질·카탈로그·Prefab 등 23개 동일 바이트 유지다. Stage ID, Core 버전,
9개 제품 Content Key와 16개 제품 Stable ID는 바꾸지 않았다.

`EchoVaultStageContract`의 seed와 source/override/final hash를 새 handoff 값으로 갱신했다.
기존 M2 Scene은 다시 생성하지 않고 경보등 4개의 위치만 변경해 M3 UI/Backend 직렬화 설정을 보존했다.
Scene Builder도 하드코딩된 이전 좌표 대신 최종 Blueprint의 Stable spawn에서 경보등 위치를 찾는다.

## 2. 원본과 소비자 자산

| 구분 | 경로 |
|---|---|
| 원본 Blueprint | `E:\Unity\LevelMaker\Assets\EchoVaultAuthoring\Blueprints\EchoVault_M2_Blueprint.asset` |
| 원본 Override | `E:\Unity\LevelMaker\Assets\EchoVaultAuthoring\Overrides\EchoVault_M2_Overrides.asset` |
| 원본 RuntimeBuild | `E:\Unity\LevelMaker\Assets\EchoVaultAuthoring\Stages\EchoVault_M2_RuntimeStage.asset` |
| 원본 Baked Definition | `E:\Unity\LevelMaker\Assets\EchoVaultAuthoring\Stages\EchoVault_M2_BakedStage.asset` |
| modular package | `E:\Unity\LevelMaker\Distribution\EchoVault\M2\rogue-dungeon-lab-stage-echo-vault-representative-v1.unitypackage` |
| 소비자 Definition | `Assets/EchoVaultAuthoring/Stages/EchoVault_M2_BakedStage.asset` |
| 소비자 Baked Prefab | `Assets/EchoVaultAuthoring/Stages/EchoVault_M2_BakedStage_Bake/Version_2daf03ebd0d444d09d9f434f4352a70b/Stage.prefab` |
| 소비자 통합 씬 | `Assets/Game/Scenes/M2_EchoVault.unity` |

## 3. 현재 고정 Stage 계약

| 항목 | 값 |
|---|---|
| `stageId` | `echo-vault-representative-v1` |
| seed / generator | `1124437154` / StableV2 `2` |
| 크기 / 셀 / 벽 | `41×40` / `3m` / `3.01m` |
| 방 / 바닥 | `10`개 / `446`셀 |
| recipe | `16b088db368ae8f8fe408554485e06e940e0a4c48e04a01431fbb446799f63e7` |
| catalog | `26bb0ffa1feac6845846d9275fbb75536df66cc2faeeb1fc27d10d1a22cf9c2c` |
| source | `b9bdb97495d4106c65166cfe3e2edab8531eff8f5c937957739aac7aca25240f` |
| override | `bc4d00f1bc792fa288480fd14de8c78f0bff85f9bc6a24c6552c14dd90f8a2da` |
| final | `4878e1b4980801068957ee2a95813094a1fe59e7fa2f62609fc8605eb9ca2813` |
| package SHA-256 | `0cf9f46181f3bc5c24f57ebfa431067b4b912668a196b084a3da9939e2a18fb7` |

Bootstrap은 Stage ID, seed, generator version, source·override·final hash를 모두 검사한다. 하나라도 다르거나
Saved Blueprint/Baked 모드가 아니면 바인딩을 계속하지 않고 오류를 보고한다.

이전 seed `42639`의 RunState는 새 Stage와 호환되지 않는다. 같은 Stable ID가 있더라도 이전 제거 상태나
플레이어 위치를 옮기지 않는다. Core의 기본 `Reject` 정책으로 이전 seed/hash의 상태 로드를 거부하는
EditMode 및 실제 Player 검증을 추가했다. 기존 저장 파일을 임의 삭제하거나 migration하지 않았다.
H-05 후에는 동일 seed `1124437154`의 이전 final hash `1b4e8c99951d0f1014d8f88549d583cb6fc6dc34a68d04adae36ddc3ad9862c9`도 거부한다.

## 4. Content Binder 계약

Content Key는 대소문자를 포함해 정확히 비교한다. 총 16개의 게임 배치와 16개의 Stable ID가 모두
고유해야 하며, 예상 수량 불일치·중복 ID·알 수 없는 Content Key는 실패다.

| Content Key | 수량 | 소비자 연결 |
|---|---:|---|
| `echo.gimmick.relay` | 2 | `RelayGimmick`, `ScanTarget`; Stable ID를 relay ID로 사용 |
| `echo.gimmick.vault_core` | 1 | `VaultCoreObjective`, `ScanTarget` |
| `echo.gimmick.extraction` | 1 | `ExtractionZone`, trigger collider |
| `echo.gimmick.emergency_gate` | 1 | 고정 M4 문틀·solid Panel, `VaultDoor.ConfigureAsEmergencyGate`, `ScanTarget`; M3 action 연결 유지 |
| `echo.gimmick.laser_grid` | 2 | `LaserGrid`, `ScanTarget`, trigger collider |
| `echo.enemy.turret` | 3 | `SecurityTurret`, `DamageReceiver`, `ScanTarget`, 제거 수명주기 |
| `echo.enemy.patrol_orb` | 2 | `PatrolOrb`, `DamageReceiver`, `ScanTarget`, 제거 수명주기 |
| `echo.destructible.power_cell` | 3 | `ExplosivePowerCell`, `DamageReceiver`, `ScanTarget`, 제거 수명주기 |
| `echo.prop.data_cache` | 1 | `NoraDataCache`, `ScanTarget`; 기존 선택 회수 연결 유지 |

Enemy와 Destructible은 파괴될 때 `RogueDungeonGenerator.RecordSpawnRemoved`를 Stable ID별 정확히 한 번
호출한다. 재시작은 Baked Stage를 새로 로드해 제거 목록과 목표 진행 상태를 초기화한다.

핵심 배치는 다음과 같다. 16개 전체 배치는 [최신 AUTHORING_HANDOFF.json](E:/CodexValidation/EchoVaultH05Relocation_20260904/AUTHORING_HANDOFF.json)과 EditMode 테스트에서 확인한다.

| 대상 | 기존 Stable ID 접미사 | room / cell |
|---|---|---|
| 중계기 A | `relay-a` | `room:5` / `(22,28)` |
| 중계기 B | `relay-b` | `room:8` / `(36,15)` |
| 코어 | `vault-core` | `room:7` / `(33,32)` |
| 추출 | `extraction` | `room:0` / `(14,26)` |
| 비상문 | `emergency-gate` | corridor / `(20,9)`, yaw `90°` |
| 데이터 캐시 | `data-cache` | `room:3` / `(7,26)` |

표의 Stable ID 접두사는 기존 `override:v1:echo-vault-`, room 접두사는 `stable-v2:`다.
경보등은 extraction, hub patrol orb, vault core, relay B의 현재 배치보다 5m 위에 위치한다.

## 5. M2 재통합 당시 검증 결과

| 검증 | 결과 | 근거 |
|---|---|---|
| 소비자 EditMode | `15/15` | `EditMode.xml` |
| 소비자 M2 PlayMode | `5/5` | `PlayMode.xml.initial`의 `M2EchoVaultPlayModeTests` |
| 전체 Editor PlayMode | `17/20`, NORA 클릭 포커스 3개 실패 | `PlayMode.xml.initial` |
| Windows64 Mono build | 성공, 오류 `0`, 외부 시나리오 deprecated API 경고 `2` | `build-report.json` |
| `unity-player-verification` | `INSTRUMENTED_STANDALONE`, `PLAYER_VERIFIED`, assertion `31/31` | `result.json`, `scenario-result.json` |
| Player 캡처 | 정상 입구·한글 입력·경보 금고·비상문 4장 확인 | `screenshots` |

증거 루트는 `E:\CodexValidation\M2Reimport1124437154_20260903`이며, 최종 Player 세션은
`player\s-f84ed6ef2bef492f9b9b5a8d222fbdd6`이다. Player JSON은 검증기 원본 그대로 보존한다.
이 모드는 skill 계약에 따라 `BuildOptions.None`의 비개발 Mono 빌드다. 일반 Development 스모크와 혼동하지 않는다.

실제 Player에서 새 hash·16개 바인딩·경보등 좌표, 가상 키보드 이동, 확정 한글 입력/응답 중 편집/문서 재연결,
relay→core→alarm→extraction→두 엔딩, Stable ID 제거 기록, Clean Restart, NORA 제거 후 진행을 검증했다.
전체 미션 상태 전이는 공개 API와 필요한 지점의 Teleport를 사용했다. 7~10분 실제 이동 완주나 OS IME 조합 검증을
대신하지 않는다. PNG는 육안 확인 증거이며 skill의 JSON 판정을 수정하지 않았다.

Editor에서 실패한 3개는 `ChatInput_ReceivesPointerFocusAndTextEvents`,
`BusyChat_KeepsDraftEditableAndRecoversSendButton`, `ReopenedChat_RebuildsDetachedDocumentAndPreservesDraft`다.
동일한 클릭·편집·재연결 경로는 위 Mono Player에서 통과했다. 재통합 당시 Editor 배치 환경의 원인 분리는 미완료였으며 실패를
성공/skip으로 바꾸지 않았다. 시도한 테스트 전용 입력 설정 변경은 효과가 없어 원복했고 M3 파일 hash도 확인했다.

패키지 반영 전 파일은 증거 루트의 `rollback`에 보존하고 이전 Bake 폴더도 삭제하지 않았다.
검증용 프로젝트·Player 빌드·이 작업 전용 임시 캐시 6,366,996,929바이트(약 5.93 GiB)를 정리했다.
JSON/XML/로그/캡처/시나리오/복원 자료와 재현 스크립트는 남겼으며 상세 내역은 `CLEANUP_REPORT.json`에 기록했다.
삭제한 검증 사본과 실행 파일은 휴지통 복원 대상이 아니라 보존된 소스로 재생성하는 산출물이다.

## 6. 비상문 배치와 검증 이력

### H-05 현재 배치 (2026-09-04)

비상문 `(20,9)`을 차단해도 나머지 445셀과 미션 배치 15개가 모두 연결된다. 코어→추출 바닥 최단 경로는
개방 73셀/219m, 차단 89셀/267m로 **48m 단축**이다. 물리 Collider·드론 반경을 적용해 Blueprint exit에서
비교한 경로도 개방 72셀/216m, 차단 88셀/264m로 48m 차이다. 시작 위치가 코어보다 한 셀 가까워 측정값이 다르다.
NORA 제거 후 하단 방을 통한 실제 CharacterController 88셀/264m 이동·추출과, 문 로컬 축 기준 폐쇄 이동/대시 차단·개방 양방향 통과를 확인했다.

LevelMaker EditMode 112/112, PlayMode 11/11; 소비자 EditMode 33/33, PlayMode 37/37;
지정 Mono `INSTRUMENTED_STANDALONE` 111/111, `PLAYER_VERIFIED`, 캡처 41/41, 빌드 오류/경고 0이다.
새 가로 통로의 벽 가림은 M7의 `M6-10` 카메라 보완으로 해결했고 H-05 사용자 승인도 완료했다.

### 이전 M3/M4 배치·검증 (재배치 전 이력)

새 Blueprint의 446개 바닥 셀이 모두 입구에서 연결된다. 비상문 `(32,20)` 셀을 차단한 4방향 바닥 그래프에서도
나머지 445셀과 모든 필수 목표에 도달한다. 코어→추출 최단 거리는 개방 가정 `73셀(219m)`, 차단 가정
`75셀(225m)`이다. 이전의 유일 통로 문제와 달리 대체 경로가 있으며, 단축 효과는 현재 `2셀(6m)`다.

위 숫자는 셀 연결 검사다. 패키지 원본에는 비상문 문짝 `Panel`이 없으며 원본은 그대로 보존했다.
후속 M3/M4에서 소비자 Binder가 `M4_EmergencyGate` Variant를 붙여 고정 문틀과 solid Panel을 분리했다.
Panel은 위로 2.9m 이동하고 자식 `ShutterVisual`만 하우징 안으로 접힌다. Stable 루트·문틀·Collider 배율은 변하지 않는다.
양면·상단 신호는 잠금 황색에서 개방 녹색으로 바뀐다.

닫힌 문에 대한 실제 이동·대시 차단과 열린 문 통과를 Editor와 Mono Player에서 검증했다.
NORA 전체 제거 후에는 Collider/드론 반경 기반의 별도 대체 경로 80셀/240m를 중간 Teleport 없이
CharacterController로 이동하고 실제 추출 Trigger에 진입했다. 이 경로는 시설·적 Collider를 포함하므로
위 단순 바닥 최단 거리와 같은 측정이 아니다. 전투 AI는 동선 검사 중만 격리했고 전투 밸런스는 M6에 남긴다.

### M3/M4 당시 소비자 회귀 기준

- EditMode `23/23`, PlayMode `27/27`, Mono `INSTRUMENTED_STANDALONE` `60/60`, `PLAYER_VERIFIED`.
- 비개발 `BuildOptions.None`, 빌드 오류·경고 `0`; 실제 Player 17장과 M4 Blender 14장 화면 검수.
- 기존 NORA 클릭 회귀 3개는 입력 전달·테스트 격리 보완 후 통과. 과거 실패 XML/JSON은 수정하지 않았다.
- M2 Scene, Stage/Bake/배치, Content Key·Stable ID, `EchoVaultStageContract`와 패키지 버전은 유지했다.
- M4 시각은 Play 시 런타임 연결된다. 기존 Baked Prefab의 정적 Scene View가 회색 상자인 것은 정상이며
  정적 아트 검수에는 `Assets/Game/Scenes/M4_HeroAssetGallery.unity`를 사용한다. 맵을 다시 Bake할 필요가 없다.
- 당시 증거·전달 자료: [M3_M4_COMPLETION.md](M3_M4_COMPLETION.md). 최신 H-05 기준은 위 절을 따른다.

## 7. 리믹스 후보와 다음 작업

다음 두 개는 이전 7방 설정에서 선별했던 이력이다. 새 10방 Recipe에 대한 검증된 후보로 재사용하지 않는다.

- seed `42448`, hash `a3caaff7f4ec9a3858c39ef94e7c12c33fee9da4cd6f3233ec98e06d378b74d4`
- seed `43318`, hash `5e67cf51db978e9d900cd3609b99d9b2b34fb5144362969b8c16a14f3b5ee7d8`

M3/M4, M5/M6, H-05 사용자 승인과 M7 구현·자동 검증까지 완료했다. 대표 Bake는 이 문서의 고정 계약으로 남고,
추가 런은 Core `0.13.0`의 Runtime Remix가 생성한다. 현재 사람 확인은 변경된 카메라·방향 표식 체감,
실제 Backend 상황 대화와 Tier 난이도 곡선뿐이며 [M7 완료 보고](M7_COMPLETION.md)를 따른다.
