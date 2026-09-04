# ECHO VAULT M7 완료 보고

- 완료일: 2026-09-04
- 상태: **M7-01~19, M6-10·M6-11 및 M7-H08 구현·자동·수동 검증 완료**
- 사용자 승인: 최종 화면 체감, 실제 Backend AI grounding, 장기 난이도 체감 모두 PASS

## 완료 결과

대표 임무는 최신 Baked Stage `Version_2daf03ebd0d444d09d9f434f4352a70b` 하나만 보존한다.
대표 임무를 처음 완료하면 Remix Run이 해금되고, 이후 Stage는 추가 Bake 없이
`Procedural + RuntimeBuild + StableV2 + RunSeed`로 매번 생성된다.

- Tier 0/1/2는 각각 8/10/12방을 목표로 하며 적·레이저·파괴물 압력이 단계적으로 증가한다.
- 필수 순서는 중계기 2개 → 코어 → 추출 → 최종 선택으로 고정된다.
- 같은 Run Descriptor 재시작은 seed, final Blueprint hash와 Stable ID 집합을 그대로 재현한다.
- 조건을 통과하지 못한 seed는 최대 6개 후보로 제한 재시도하고, 같은 Tier의 마지막 유효 descriptor 또는 대표 Stage로 fail-closed 복귀한다.
- 드론 카메라는 Stage의 셀·벽 높이로 안전 시야를 계산하고 실제 벽 가림이 남으면 오버헤드 보조 시점으로 전환한다.
- 중계기 위치 표시는 남은 거리와 화면 가장자리 8방향 화살표를 함께 표시한다. 벽을 관통하는 직선이나 오해하기 쉬운 바닥 선은 추가하지 않았다.

## 패키지 계약

랜덤 Stage를 소비자 Player에서 실행할 때 필요한 LevelMaker 패키지는
`com.dntlr2000.rogue-dungeon-lab.core@0.13.0` 하나다. `Lab`은 샘플 플레이어·HUD와 충돌하고
`Baking`은 Editor 전용이므로 이 프로젝트에 Import하지 않는다.

Core `0.13.0`에는 `IDungeonBlueprintPostprocessor`와 `DungeonLoadContext`가 추가됐다.
후처리는 절차 생성 직후, 검증과 Runtime Build 직전에 실행되며 반환된 Blueprint의 불변 메타데이터를
바꾸면 로드를 거부한다. LevelMaker가 생성한 Core와 소비자 임베디드 Core 130개 파일은 SHA-256까지 같다.

NORA는 `E:\Unity\AI_NPC`의 공식 AI Character Kit `v0.4.0`과 동일한 555개 UPM 파일을
프로젝트에 임베드해 사용한다. 이전의 임시 `gameContext` V3 포크는 제거했고, 공식
`BackendContext` V4의 `NpcContextCoordinator`, `NpcLoreProfile`, `INpcContextProvider`로 전환했다.
갱신된 reference Backend 40개 파일은
`Packages/com.aicharacterkit.framework/ReferenceBackend~`에도 동기화됐으며 Unity Player에는 포함되지 않는다.

## NORA 상황 인식

`CharacterProfile`은 NORA의 배경, 목표·가치, 8개 행동 규칙과 5개 대화 예시를 담는다.
`NpcLoreProfile`의 17개 lore fact는 ECHO VAULT 세계관, 임무 순서, 실제 조작법·적 대응법과
게임에 없는 장비·탄약·인벤토리·엄폐·점프를 명시한다.

`NoraRuntimeContextProvider`는 매 요청 직전 다음 권한 상태를 12개 observation으로 수집한다.

- 현재/최대 체력, 생존, 무기 열·과열, 대시·스캔 준비 상태
- Mission Phase, 실패 여부, 중계기 진행도, 다음 목표·Stable ID·거리
- 코어·비상문 상태, 대표/Remix 구분, Tier, RunSeed, final Blueprint hash
- 활성 포탑·오브·폭발 전력 셀 수와 NORA 제한 행동 남은 횟수

한 턴의 V4 snapshot은 총 29개 fact로 공식 32개/12KiB 제한 안에 있다. Backend 응답은
행동 결과로 덮어쓰지 않고 결과를 별도 배지에 표시한다. 요청 뒤 권한 상태가 바뀌면
`runtime_snapshot` fact와 현재 `snapshotId`를 비교해 오래된 행동을 거부한다. V4는 같은 요청에
Action trigger를 함께 담으므로 상황 대화와 의도 실행을 동시에 유지하며 실제 권한은 기존
`CanExecute`가 최종 결정한다.

성공한 `BackendContext` 경로는 로컬/Mock 문구를 사용하지 않는다. 로컬 문구는 명시적 Mock 모드나
Backend 실패가 표시된 OFFLINE 안전 응답에서만 남는다.

## 자동 검증

| 범위 | 결과 |
|---|---:|
| 소비자 게임 EditMode | 50/50 |
| 소비자 게임 PlayMode | 45/45 |
| M7 NORA 상황 컨텍스트 PlayMode | 4/4 |
| AI Character Kit V4 핵심 계약 EditMode | 16/16 |
| Reference Backend TypeScript/Vitest | build 성공, 95/95 |
| 공식 UPM source 동등성 | 555/555, 누락·내용 불일치 0 |
| LevelMaker Core 후처리 EditMode | 7/7 |
| LevelMaker UPM 배포 경계 EditMode | 4/4 |
| 최종 Mono 비개발 Player | 32/32, PNG 3/3, 오류 0, 경고 0, `PLAYER_VERIFIED` |

최종 Player 시나리오는 대표 임무 해금, Tier 0 생성, 동일 descriptor Clean Restart, 연속 4회 완료,
Tier `0→1→2→2` 상한, 동적 Content 수량·Stable ID·도달 가능성, 카메라·방향 표식과 NORA 컨텍스트를 검증했다.
`unity-player-verification` 영수증은 `E:\CodexValidation\EchoVaultM7_PlayerVerification\result.json`에 있다.
보존본 SHA-256은 `5fd7e83e2a0af7c8360b9936a61e195fc5044225dadf48615c60f2d2e1193ac1`이다.
Doctor에는 의도적인 로컬 임베디드 AI Character Kit `file:` 참조를 registry에서 해석하지 못한다는 승인 경고 1건만 있다.

2026-09-04 V4 갱신 검증에서 전체 패키지 EditMode 스캔은 236개 중 225개가 통과했다. 나머지 11개는
런타임 오류가 아니라 UPM의 `AI NPC Prototypes` 샘플을 `Assets`에 먼저 Import해야 하는 샘플 Scene 전제
테스트다. 소비자 50개와 샘플 설치를 요구하지 않는 V4 핵심 계약 16개는 각각 독립 실행해 전부 통과했다.
임베디드 reference Backend는 공식 서버 40개 파일을 동기화하고, 그중 V1/V2 fixture 테스트 두 파일만
임베디드 폴더 배치에 맞는 상대경로 어댑터를 유지한 상태로 자체 위치에서 95/95를 통과했다.

검증 뒤 세 격리 프로젝트·Library·Player Build 약 6.0GiB를 제거했다. 최종 결과, 빌드·시나리오 영수증,
핵심 로그와 PNG 3개만 `E:\CodexValidation\EchoVaultM7_PlayerVerification` 아래 11.03MiB로 보존했다.

## 사용자 수동 승인 결과 — M7-H08

다음 세 항목은 자동 결과와 구분해 사용자가 실제 플레이로 확인했으며 2026-09-04 모두 PASS로 승인했다.
구조화된 PC 사양이나 플레이 시간은 제공되지 않았으므로 추정해 기록하지 않는다.

1. [x] 대표와 여러 Remix 맵에서 카메라의 오버헤드 전환이 거슬리지 않고, 1280×720과 1920×1080에서 방향 표식이 충분히 읽힌다.
2. [x] 갱신된 `E:\Unity\AI_NPC\server` 또는 이 프로젝트의 `ReferenceBackend~`를 재시작하고
   `http://127.0.0.1:8787/v4/npc/respond`의 `BackendContext` 모드에 연결했다. 체력 저하·중계기
   0/2와 2/2·코어 회수 전후의 질문에 현재 상태와 AI 생성 답변이 일치함을 확인했다.
   패널의 `BACKEND CONTEXT V4` 연결 상태를 확인했으며 `OFFLINE 안전 응답`은 승인 근거로 사용하지 않았다.
3. [x] Tier 0→1→2를 실제 전투로 연속 플레이해 7~10분 목표, 압력 증가 폭과 Tier 2 반복 플레이의 재미를 평가했다.

이 승인으로 `M7-H08`을 닫았다. TTS/STT는 계획된 프로토타입의 선택 범위 밖으로 남겼다. 현재 음성 기능이
꺼져 있어도 채팅, 세 제한 행동, 대표 임무와 Remix 전체 진행은 동작한다.
