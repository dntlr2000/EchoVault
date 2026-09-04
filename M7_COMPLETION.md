# ECHO VAULT M7 완료 보고

- 완료일: 2026-09-04
- 상태: **M7-01~18 및 M6-10·M6-11 구현·자동 검증 완료, 실제 Backend grounding 재검증 대기**
- 사람 확인만 남은 범위: 최종 화면 체감, 실제 Backend AI grounding, 장기 난이도 체감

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

NORA는 공개 AI Character Kit `0.3.0`을 기반으로 한 프로젝트 임베디드 호환 포크 `0.4.0`을 사용한다.
이 포크는 사용자 문장/세션 기억과 분리된 최대 16KiB `gameContext`, 취소·시간 제한·진단 상태를 추가한다.
Reference Backend는 `Packages/com.aicharacterkit.framework/ReferenceBackend~`에 있으며 Unity Player에는 포함되지 않는다.

## NORA 상황 인식

매 사용자 턴 직전에 `NoraGameContextSnapshot`이 다음 권한 상태를 수집한다.

- 현재/최대 체력, 생존, 무기 열·과열, 대시·스캔 준비 상태
- Mission Phase, 실패 여부, 중계기 진행도, 다음 목표·Stable ID·거리
- 코어와 비상문 상태
- 대표/Remix 구분, Tier, RunSeed, final Blueprint hash
- 음성 입력·출력 사용 여부

`NoraGameKnowledgeProfile`에는 실제 좌클릭 펄스 공격, Space 대시, Q 스캔, E 상호작용과 적 대응법을 기록하고
게임에 없는 장비 장착·탄약·인벤토리·엄폐 시스템을 명시적으로 제외했다. Backend 응답은 행동 결과로
덮어쓰지 않으며 결과는 별도 배지에 표시한다. 요청 뒤 상태가 바뀌면 `snapshotId`가 오래된 대사와 행동을 막는다.
Backend 실패 시 사용자가 선택한 BackendActions 모드를 몰래 바꾸지 않고, 초안을 복구한 채 현재 상태 기반
OFFLINE 안전 응답을 표시한다.

실제 모델이 원시 JSON을 무시할 수 있던 문제를 보완해, 질문마다 `responseGrounding`이 관련 필수 사실을 선별한다.
Backend는 이를 고정 대사로 반환하지 않고 추론 강도 `low`에서 NORA의 새 문장을 생성한다. 성공한
BackendActions 경로는 `TryCreateLocalAnswer`를 사용하지 않으며, 로컬 문구는 연결 실패가 명시된 OFFLINE 안전 응답에만 남는다.
이 프로젝트의 호환 서버는 `Packages/com.aicharacterkit.framework/ReferenceBackend~`다.
현재 `E:\Unity\AI_NPC\server` 복사본에는 `gameContext` 계약이 없어 상황 인식 검증에 사용할 수 없다.

## 자동 검증

| 범위 | 결과 |
|---|---:|
| 소비자 게임 EditMode | 50/50 |
| 소비자 게임 PlayMode | 45/45 |
| M7 NORA 상황 컨텍스트 PlayMode | 4/4 |
| AI Character Kit 0.4 변경 계약 EditMode | 23/23 |
| Reference Backend Vitest | 87/87 |
| LevelMaker Core 후처리 EditMode | 7/7 |
| LevelMaker UPM 배포 경계 EditMode | 4/4 |
| 최종 Mono 비개발 Player | 32/32, PNG 3/3, 오류 0, 경고 0, `PLAYER_VERIFIED` |

최종 Player 시나리오는 대표 임무 해금, Tier 0 생성, 동일 descriptor Clean Restart, 연속 4회 완료,
Tier `0→1→2→2` 상한, 동적 Content 수량·Stable ID·도달 가능성, 카메라·방향 표식과 NORA 컨텍스트를 검증했다.
`unity-player-verification` 영수증은 `E:\CodexValidation\EchoVaultM7_PlayerVerification\result.json`에 있다.
보존본 SHA-256은 `5fd7e83e2a0af7c8360b9936a61e195fc5044225dadf48615c60f2d2e1193ac1`이다.
Doctor에는 의도적인 로컬 임베디드 AI Character Kit `file:` 참조를 registry에서 해석하지 못한다는 승인 경고 1건만 있다.

검증 뒤 세 격리 프로젝트·Library·Player Build 약 6.0GiB를 제거했다. 최종 결과, 빌드·시나리오 영수증,
핵심 로그와 PNG 3개만 `E:\CodexValidation\EchoVaultM7_PlayerVerification` 아래 11.03MiB로 보존했다.

## 사람만 확인할 항목

다음 세 항목은 자동 완료 게이트를 다시 여는 구현 누락이 아니라 주관적 제품 판단이다.

1. 대표와 여러 Remix 맵에서 카메라의 오버헤드 전환이 거슬리지 않고, 1280×720과 1920×1080에서 방향 표식이 충분히 읽히는지 확인한다.
2. 기존 8787 서버를 종료하고 이 프로젝트의 `ReferenceBackend~`에서 `npm run dev`를 다시 실행한 뒤,
   `http://127.0.0.1:8787/v3/npc/respond`에 연결한다. 체력 저하·중계기 0/2와 2/2·코어 회수 전후에 같은 질문을 해
   현재 상태와 AI 생성 답변이 일치하는지 확인한다. 패널에 `BACKEND 연결 확인`이 표시되어야 하며 `OFFLINE 안전 응답`은 통과로 보지 않는다.
3. Tier 0→1→2를 실제 전투로 연속 플레이해 7~10분 목표, 압력 증가 폭과 Tier 2 반복 플레이의 재미를 평가한다.

TTS/STT는 선택 범위로 남겼다. 현재 음성 기능이 꺼져 있어도 채팅, 세 제한 행동, 대표 임무와 Remix 전체 진행은 동작한다.
