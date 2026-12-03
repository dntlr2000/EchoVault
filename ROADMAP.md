# ECHO VAULT: 마지막 회수 — 개발 로드맵

> 3D 탑다운 마이크로 익스트랙션 액션 프로토타입

- 기준일: 2026-09-08
- 대상 프로젝트: `Codex_Remix1`
- 기준 엔진: Unity `6000.5.3f1`
- 기준 플랫폼: Windows PC
- 렌더 파이프라인: URP `17.5.0`
- 기획 출처: ChatGPT 대화 `게임 기획 작성`
- 로드맵 방식: 달력 일정보다 검증 가능한 완료 게이트를 우선한다.

## 1. 제품 목표

플레이어가 소형 원격 탐사 드론을 조종해 폐쇄된 연구시설에 진입하고,
두 개의 전력 중계기를 활성화한 뒤 에코 코어를 회수하고 탈출하는
7~10분 분량의 완결된 임무를 만든다.

핵심 경험은 다음 한 줄로 고정한다.

> 침투 중 탐색한 동일한 공간이 코어 회수 후 경보 탈출 공간으로 변하며,
> 플레이어는 마지막에 NORA를 해방할지 폐기할지 선택한다.

### 프로토타입 완료 정의

아래 조건을 모두 만족해야 첫 프로토타입이 완료된 것으로 본다.

- 처음 실행한 플레이어가 별도 설명 없이 임무를 시작하고 완료할 수 있다.
- `Briefing → ActivatingRelays → VaultUnlocked → CoreAcquired → AlarmEscape → FinalChoice → Completed` 흐름이 끊기지 않는다.
- 두 중계기 활성화, 코어 회수, 탈출, 최종 선택 두 가지가 모두 작동한다.
- 드론 파괴 후 같은 임무를 깨끗한 상태로 다시 시작할 수 있다.
- 네트워크와 AI 백엔드가 없어도 NORA의 안정 모드로 전체 게임을 완료할 수 있다.
- 대표 임무는 고정된 Blueprint/Baked 결과로 반복 로드해도 동일하게 동작한다.
- Windows Player에서 핵심 시나리오가 통과한다.
- C# 컴파일 오류, Missing Script, 진행 불가 상태가 없다.

M7은 위 P0 완료 정의를 변경하지 않는 확장 단계다. 대표 임무 완료 뒤 해금되는 Remix Run은
기록된 `RunSeed`로 재현 가능해야 하며, 난이도가 상승해도 같은 임무 진행 규칙을 보존한다.
M8은 그 두 Stage 모드에 같은 시각 언어를 적용하되 Blueprint·Content 계약을 바꾸지 않는 환경 아트 단계다.

## 2. 현재 기준선

M0~M8 배포·사용자 승인은 기존 완료 상태로 보존한다. 이후 승인된 **M9 제한 시간 탈출**을 추가했다.
M9 구현·자동 검증·수동 승인 상태는 아래 M9 절과 [M9 설계/검증](M9_ESCAPE_PRESSURE.md)을 따른다.
기존 `prototype-v0.1.0` 릴리즈를 M9 빌드로 덮어쓰지 않는다.

### 완료된 기반

- [x] Unity `6000.5.3f1` 프로젝트 생성
- [x] URP `17.5.0` 구성
- [x] Input System `1.19.0` 설치 및 기본 Player/UI 액션 맵 생성
- [x] PC/Mobile URP 품질 프로파일 생성
- [x] `SampleScene`이 Build Settings에 등록됨
- [x] 기존 에디터 로그에서 C# 컴파일 오류가 발견되지 않음
- [x] `Assets/Game` 런타임·에디터·테스트 Assembly Definition 경계 구성
- [x] M1 회색 상자 장면, 게임플레이 Prefab과 전체 임무 흐름 구현
- [x] M1 EditMode·PlayMode·Windows Player 자동 검증 구성
- [x] Git 저장소와 Unity용 ignore 기준선 구성
- [x] LevelMaker Core `0.13.0` 임베디드 패키지 및 ECHO VAULT modular Stage 통합
- [x] M2 Baked 대표 임무, Content Binder, 결정성·Clean Restart 검증 구성
- [x] M2 EditMode·PlayMode·Windows Player 전체 흐름 자동 검증 구성
- [x] 새 seed `1124437154`, 10방/446셀 Baked Stage 재통합 및 소비자 시드·해시·경보등 계약 갱신
- [x] 공식 AI Character Kit `0.4.0` 임베디드 패키지와 V4 BackendContext/Lore/Runtime Provider 통합
- [x] M3 제한 행동 3종, 통신 패널, 선택 data cache와 안전 경로 구현
- [x] M3 Mono Windows Test Player 전체 PlayMode 검증 구성
- [x] M3 비상문 실물 차단·독립 셔터·NORA 없는 실제 우회 이동 및 채팅 포커스 소유권 보완
- [x] M4 영웅 자산 6세트/7모델, URP 재질, Model Prefab Variant와 portable ZIP 제작
- [x] M5 정상·구역 복구·경보 조명, 고정 풀 VFX, 음악 2레이어·효과음 19종, HUD·옵션·24초 엔딩 구현
- [x] M6 공개 검증 계약과 최신 EditMode `33/33`, PlayMode `37/37`, Mono Standalone `111/111` 검증
- [x] H-05 비상문 `(20,9)`, yaw 90° 재배치·Override 재Bake·재Import, 48m 단축 이득과 양방향 물리 회귀 검증
- [x] 하네스 없는 Windows RC2 빌드, ZIP 전수 해시 검증 및 알려진 시야 문제를 포함한 수동 검수 자료 준비
- [x] 사용자 수동 검수 `H-01`~`H-07` 전체 통과 — 무설명 완주, 실제 한글 IME, 창 전환, 전투, 음향, 대상 장비 포함
- [x] 수동 BackendActions 연결에서 NORA 의미 기반 행동 선택과 소비자 Handler 실행 확인
- [x] `M6-10` 벽 가림 보완과 `M6-11` 거리·화면 가장자리 방향 표식/안내 문구 일치
- [x] `M7` 대표 Bake 1개 보존, 결정적 Runtime Remix Tier 진행과 상황 인식 NORA 구현·Mono Player 검증
- [x] `M8` 3m 모듈 환경 자산 7종, 타일 표면과 대표/Remix 공통 결정적 시각 장식 구현·자동 검증
- [x] `M7-H08` 갱신된 V4 Backend 재시작 후 AI 생성 대사의 체력·목표·전투·세계관 grounding 수동 재검증
- [x] `M8-H01` 대표 및 여러 Remix Run에서 환경 장식의 색감·반복감·가독성·성능을 실제 플레이로 승인

### 현재 상태

- [x] 고정/절차 생성 벽 모두에 안전 시야 클램프와 실제 가림 시 오버헤드 보조 시점 적용
- [x] 중계기 표시를 거리+8방향 화면 가장자리 표식으로 구현하고 NORA 안내를 실제 기능과 일치시킴
- [x] 대표 완료 후 해금되는 Remix Run, Tier 0~2, Run Descriptor, Clean Restart와 fail-closed 대체 구현
- [x] 공식 V4 Grounding으로 매 턴 실제 게임 상태·세계관·캐릭터 canon, 응답 신선도와 오프라인 안전 응답 구현
- [x] 대표 Baked Stage와 Runtime Remix에 같은 M8 표면·결정적 장식 프로필을 적용하고 gameplay 여유 공간 보존
- [x] 실제 Backend AI가 V4 canon·Lore·현재 observation을 자연스럽고 정확하게 사용하는지 `M7-H08` 승인
- [x] 실제 모니터와 여러 seed에서 새 환경 아트의 밝기·반복감·프레임 체감을 `M8-H01`로 승인
- [x] 현재 소스 기준 Mono 비개발 Windows 빌드와 실제 EXE 대표 임무 스모크 완료

H-05 재배치와 사용자 수동 검수 `H-01`~`H-07`은 완료했다. 이후 발견한 드론 벽 가림과 목표 안내 불일치도
고정·랜덤 Stage 공통 런타임 보완으로 닫았다. M7 자동 완료 게이트는 Mono 비개발 Player의 대표 해금,
Remix 재시작·연속 클리어, Tier 상한과 NORA 컨텍스트를 포함한 `32/32` 단언으로 통과했다.
사용자는 `M7-H08`과 `M8-H01`까지 모두 PASS로 승인했으므로 계획된 M0~M8 프로토타입 범위는 완료 상태다.
최신 증거는 [H05_EMERGENCY_GATE_RELOCATION.md](H05_EMERGENCY_GATE_RELOCATION.md), RC1 이력은
[M5_M6_COMPLETION.md](M5_M6_COMPLETION.md), 수동 승인 항목은
[M6_MANUAL_ACCEPTANCE.md](M6_MANUAL_ACCEPTANCE.md), M7 결과와 사용자 승인은
[M7_COMPLETION.md](M7_COMPLETION.md), M8 결과는 [M8_ENVIRONMENT_ART.md](M8_ENVIRONMENT_ART.md)를 따른다.
M3/M4 이력은 기존 완료 보고서에 보존한다.

## 3. 범위와 우선순위

### P0 — 첫 프로토타입 필수

| 항목 | 예산 |
|---|---:|
| 환경 테마 | 1개 |
| 대표 임무 | 1개 |
| 플레이어 | 드론 1종 |
| AI 오퍼레이터 | NORA 1명 |
| 적 | 감시 포탑, 순찰 감시구 2종 |
| 핵심 기믹 | 전력 중계기, 레이저 격자, 전력 셀 3종 |
| 최종 선택 | NORA 해방 / 코어 폐기 2종 |
| 영웅 자산 | 6종 |
| 음악 | 탐사·경보 2레이어 |
| 주요 VFX | 약 8종 |
| 목표 플레이 시간 | 7~10분 |

### P1 — P0 안정화 뒤 포함

- 대표 임무 완료 뒤 해금되는 런타임 절차 생성 Remix Run
- Remix Run 연속 클리어에 따른 상한 있는 난이도 단계
- 점수 및 결과 등급
- 현재 게임 지식과 실시간 상태를 전달받는 선택형 로컬 AI 대화 모드
- 선택적 TTS/STT
- NORA 홀로그램 송수신기 자산

P1 기능은 P0의 안정 모드와 대표 임무를 깨뜨리지 않는 경우에만 병합한다.

### 첫 프로토타입 제외 범위

- 인간형 캐릭터, 리깅, 스키닝, 본 애니메이션
- 다수의 AI NPC, 장기 기억, 관계 수치
- AI가 결정하는 핵심 임무 상태 또는 절차 생성 스토리
- 인벤토리, 장비 등급, 제작, 영구 성장
- 보스전, 여러 환경 테마, 여러 층의 던전
- 런 저장 및 중도 복원
- 멀티플레이와 모바일 출시
- 검증 규칙·재현 Seed·난이도 상한이 없는 무제한 랜덤 런
- 실시간 음성을 필수 진행 조건으로 사용하는 기능
- 실험 상태의 Blender AQ v2 경로

## 4. 전체 전달 순서

```text
M0 개발 기반 고정
  ↓
M1 회색 상자 완주 루프
  ↓
M2 LevelMaker 대표 임무 고정
  ↓
M3 NORA 오프라인 안정 모드
  ↓
M4 영웅 자산 교체
  ↓
M5 조명·VFX·음향·UI 폴리시
  ↓
M6 Windows Player 검증 및 프로토타입 후보
  ↓
M7 리믹스·선택형 AI 확장
  ↓
M8 결정적 환경 아트 패스
```

M1에서 처음부터 끝까지 플레이할 수 있어야 한다. 이후 단계는 이 완주 루프를 교체하거나
풍부하게 만드는 작업이며, 진행 규칙을 새로 만드는 작업이 아니다.

## 5. 마일스톤 로드맵

## M0. 개발 기반 고정

### 목표

패키지와 코드 경계를 고정하고, 이후 변경을 안전하게 추적할 수 있는 기준선을 만든다.

### 작업

- [x] `M0-01` Git 저장소와 Unity용 `.gitignore` 구성
- [x] `M0-02` 현재 빈 템플릿을 기준 커밋으로 보존
- [x] `M0-03` `Assets/Game` 중심의 런타임·에디터·테스트 폴더 구성
- [x] `M0-04` Runtime, Editor, Tests Assembly Definition 경계 정의
- [x] `M0-05` 네임스페이스, Prefab, ScriptableObject, Content Key 명명 규칙 기록
- [x] `M0-06` AI Character Kit `0.3.0`의 실제 입수 경로와 Unity 6.5 호환성 확인 후 버전 고정;
  M7-19에서 공식 `v0.4.0` V4로 호환 갱신
- [x] `M0-07` LevelMaker Runtime Core/Bake Authoring의 실제 입수 경로와 호환성 확인 후 버전 고정
- [x] `M0-08` 세션 Player Verification skill 우선·명령줄 fallback·Mono Player 공개 검증 계약 고정
- [x] `M0-09` Input Actions를 게임 조작표에 맞게 정리하고 런타임 입력 경로에 연결
- [x] `M0-10` 기준 커밋 이후 Unity 템플릿 `Readme`·`TutorialInfo` 자산 제거

> M0는 2026-09-03에 완료했다. Player Verification 기능은 프로젝트 UPM 의존성으로 복사하지 않고
> 세션 skill을 우선 사용한다. skill이 노출되지 않은 세션에서는 기존 명령줄 스모크를 사용하며,
> Windows 검증 Player의 스크립팅 백엔드는 Mono로 고정한다.

### 계획 폴더 경계

```text
Assets/Game
├─ Core
├─ Player
├─ DungeonIntegration
├─ Enemies
├─ Operator
├─ Presentation
├─ Content
├─ Scenes
└─ Verification
```

### 산출물

- 버전이 고정된 `Packages/manifest.json`과 lock 파일
- 게임 전용 Assembly Definition과 폴더 구조
- 프로젝트 명명·의존성 규칙 문서 `PROJECT_CONVENTIONS.md`
- 변경 이력을 보존할 수 있는 저장소 기준선

### 완료 증거

- `PROJECT_CONVENTIONS.md`에 프로토타입 규칙 v0.1과 기존 식별자 보존 원칙 기록
- 프로젝트 전역 `InputSystem_Actions.inputactions`에 Gameplay `8개`, UI `6개` Action 고정
- `PlayerDroneController`의 `Keyboard.current`·`Mouse.current` 직접 폴링 제거
- Unity 템플릿 `Assets/Readme.asset`과 `Assets/TutorialInfo` 제거
- Standalone scripting backend를 `Mono2x`로 명시하고 M1·M2 Player Builder에서 빌드 전 검증
- EditMode `8/8`, PlayMode `6/6` 통과
- Windows64 Development Mono Player 빌드 성공, 경고 `0`
- Mono Player M2 자동 완주: `Completed / ReleaseNora`, 종료 코드 `0`

### 완료 게이트

- Unity가 패키지 오류와 C# 오류 없이 열린다.
- Runtime 어셈블리가 Editor 코드에 의존하지 않는다.
- 테스트 어셈블리가 빌드 산출물에 포함되지 않는다.
- 프로젝트를 새 작업 사본에서 열었을 때 필수 패키지가 재현 가능하게 복원된다.

## M1. 회색 상자 완주 루프

### 목표

외부 아트와 자유형 AI 없이 임무 시작부터 결과 화면까지 한 번 완주할 수 있게 만든다.

### 작업

- [x] `M1-01` `MissionDirector`와 명시적 임무 상태 전이 구현
- [x] `M1-02` 게임 시작, 실패, 재시작, 결과 처리를 담당하는 `GameFlowController` 구현
- [x] `M1-03` WASD 이동과 탑다운 마우스 조준 구현
- [x] `M1-04` 과열 기반 펄스 무기 구현
- [x] `M1-05` 재사용 대기시간 기반 대시 구현
- [x] `M1-06` 목표·위협·상호작용 대상을 표시하는 스캔 구현
- [x] `M1-07` 공통 피해, 체력, 파괴 계약 구현
- [x] `M1-08` 회색 상자 감시 포탑과 순찰 감시구 구현
- [x] `M1-09` 전력 중계기, 레이저 격자, 불안정 전력 셀 구현
- [x] `M1-10` 두 중계기 활성화 후 금고가 열리는 규칙 구현
- [x] `M1-11` 코어 회수 후 경보·탈출 상태 전환 구현
- [x] `M1-12` NORA 해방/코어 폐기 선택과 임시 결과 화면 구현
- [x] `M1-13` 목표, 체력, 과열, 대시 상태를 보여주는 최소 HUD 구현
- [x] `M1-14` 고정 회색 상자 씬의 전체 흐름을 PlayMode와 Windows Player 자동 완주로 검증

> M1의 구현·기능 게이트는 2026-09-02에 완료했다. 목표 플레이 시간 7~10분과 실제
> 키보드·마우스 조작감은 자동 결과로 대체하지 않으며 M6 수동 검수에서 별도로 승인한다.

### 구현 원칙

- 임무 상태의 단일 소유자는 `MissionDirector`로 둔다.
- UI, 적, 문, NORA는 상태를 직접 덮어쓰지 않고 명령 또는 이벤트를 통해 요청한다.
- 입력 읽기와 게임 규칙을 분리해 자동 시나리오가 실제 키 입력 없이 핵심 동작을 호출할 수 있게 한다.
- 재시작 시 정적 이벤트 구독, 적 상태, 목표 상태가 이전 런에서 남지 않게 한다.

### 산출물

- 회색 상자 대표 씬
- 드론 플레이어 Prefab
- 적 2종과 기믹 3종의 임시 Prefab
- 최소 HUD와 결과 화면
- 전체 흐름 PlayMode 스모크 테스트

### 완료 증거

- 대표 장면: `Assets/Game/Scenes/M1_Graybox.unity`
- 생성 Prefab: `Assets/Game/Generated/M1/Prefabs`
- EditMode: 3/3 통과
- PlayMode: 2/2 통과 — 전체 진행과 실패 후 Clean Restart
- Windows64 Development Player: 경고 0으로 빌드
- Player 자동 완주: `Completed / ReleaseNora`, 종료 코드 0
- 두 엔딩: EditMode/Player에서 NORA 해방, PlayMode에서 코어 폐기 검증
- 정상·경보 화면 캡처에서 냉색/적색 환경 전환과 목표 상태 변화를 확인

### 완료 게이트

- 플레이어가 이동, 조준, 발사, 대시, 스캔, 상호작용을 사용할 수 있다.
- 두 중계기를 활성화하기 전에는 금고를 열 수 없다.
- 코어 획득 전에는 탈출 완료나 최종 선택으로 진입할 수 없다.
- 두 엔딩을 각각 완료할 수 있다.
- 플레이어 파괴 후 재시작하면 모든 임무 상태가 초기화된다.
- 임시 그래픽만으로도 전체 임무가 끝까지 플레이된다.

## M2. LevelMaker 대표 임무 고정

### 목표

회색 상자 흐름을 검수된 Saved Blueprint와 Baked Prefab 기반 대표 임무로 옮긴다.

### 작업

- [x] `M2-01` LevelMaker Runtime Core와 Bake Authoring 통합
- [x] `M2-02` 방, 연결부, 적, 기믹, 소품의 Content Key 카탈로그 정의
- [x] `M2-03` StableV2 후보 시드 생성
- [x] `M2-04` 초기 6~8방 후보 검수 후 사용자 재저작한 10방 대표 Stage의 배치·연결 구조 반영
- [x] `M2-05` 대표 시드를 `DungeonBlueprintAsset`으로 저장
- [x] `M2-06` `DungeonStageOverrides`로 중계기, 금고, 특수문, 탈출 연출 위치 조정
- [x] `M2-07` 대표 임무 `BakedPrefab` 생성
- [x] `M2-08` `DungeonStageBootstrap`과 `DungeonContentBinder` 구현
- [x] `M2-09` Stable ID와 게임플레이 객체를 연결하고 누락 Content Key를 실패로 처리
- [x] `M2-10` 같은 Blueprint/hash가 반복 로드되는지 검증
- [x] `M2-11` 초기 7방 설정의 리믹스 후보 두 개 선별 — 이력만 보존하며 M7은 런타임 절차 생성으로 대체
- [x] `M2-12` seed `1124437154`의 modular Stage 재반영, 시드·해시·경보등 좌표 갱신, 기존 M3 설정 보존
- [x] `M2-13` 새 16개 배치, 비상문 차단 가정 대체 경로, 이전 RunState 거부와 소비자 Player 회귀 검증

> M2는 2026-09-03에 새 10방 Stage로 재통합했다. 소비자 EditMode `15/15`, M2 PlayMode `5/5`,
> skill의 Mono `INSTRUMENTED_STANDALONE` assertion `31/31`, `PLAYER_VERIFIED`다.
> 재통합 당시 전체 Editor PlayMode는 `17/20`이었다. NORA 클릭 포커스 3개 실패 이력은 보존했으며,
> 후속 M3/M4에서 원인을 수정해 최신 전체 `27/27`을 통과했다. 문 Collider와 실제 우회 이동도 검증했다.
> 실제 7~10분 전투 포함 완주와 OS IME 조합은 M6 수동 게이트로 남긴다.
> 2026-09-04 H-05 후속으로 기존 Blueprint를 보존한 채 비상문만 재배치·재Bake했다. 아래 고정값은 이 최신 Stage다.

### 대표 임무 공간 목표

```text
[입구 엘리베이터]
        |
   [중앙 교차로]
      /     \
[중계기 A] [중계기 B]
      \     /
     [코어 금고]
        |
  [경보 탈출 경로]
```

### 산출물

- 임베디드 Runtime Core: `Packages/com.dntlr2000.rogue-dungeon-lab.core` (`0.13.0`)
- 대표 Stage Definition: `Assets/EchoVaultAuthoring/Stages/EchoVault_M2_BakedStage.asset`
- 대표 Baked Prefab: `Assets/EchoVaultAuthoring/Stages/EchoVault_M2_BakedStage_Bake/Version_2daf03ebd0d444d09d9f434f4352a70b/Stage.prefab`
- 통합 씬: `Assets/Game/Scenes/M2_EchoVault.unity`
- Content Key·Stable ID 계약 및 Binder: `Assets/Game/DungeonIntegration`
- 소비자 통합 인계서: `ECHO_VAULT_M2_INTEGRATION.md`

### 대표 Stage 고정값

| 항목 | 값 |
|---|---|
| Stage ID | `echo-vault-representative-v1` |
| Seed / Generator | `1124437154` / StableV2 `2` |
| 공간 | `41×40`, 셀 `3m`, 벽 `3.01m`, 방 `10`, 바닥 `446`셀 |
| Source hash | `b9bdb97495d4106c65166cfe3e2edab8531eff8f5c937957739aac7aca25240f` |
| Override hash | `bc4d00f1bc792fa288480fd14de8c78f0bff85f9bc6a24c6552c14dd90f8a2da` |
| Final hash | `4878e1b4980801068957ee2a95813094a1fe59e7fa2f62609fc8605eb9ca2813` |
| Package SHA-256 | `0cf9f46181f3bc5c24f57ebfa431067b4b912668a196b084a3da9939e2a18fb7` |
| 비상문 | cell `(20,9)`, stage-local `(0,0,-31.5)`, yaw `90°` |

### 완료 증거

- Content 배치 `16/16`, Stable ID `16/16` 고유, 9개 제품 Content Key의 예상 수량 일치
- 알 수 없는 Content Key, 중복 Stable ID, Stage/hash 불일치는 `DungeonStageBootstrap`이 실패로 종료
- Baked Stage 반복 로드에서 Final hash와 Stable ID 집합 동일
- 대표 흐름 `relay → core → alarm → extraction → final choice → Completed` 통과
- Enemy/Destructible 제거 상태를 Stable ID별 정확히 한 번 기록하고 Clean Restart에서 초기화
- M2 재통합 당시 EditMode `15/15`, M2 PlayMode `5/5`; 전체 `17/20`의 UI 실패 3개는 후속 M3/M4에서 해결 (M6-08)
- Windows64 Mono `INSTRUMENTED_STANDALONE`: assertion `31/31`, `PLAYER_VERIFIED`, 두 엔딩·재시작·NORA 제거 후 공개 API 완주
- 빌드 오류 `0`, 외부 검증 시나리오의 deprecated API 경고 `2`; skill 최종 blockers/failures `0`
- Player 캡처 4장: 새 입구·한글 입력·경보 금고·비상문 확인. 실제 OS IME 조합이나 전체 동선 이동을 대신하지 않음
- M2 재통합 당시 코어→추출 바닥 최단 경로는 개방 `73`셀 / 차단 `75`셀이었다.
  H-05 재배치 후에는 개방 `73`셀 / 차단 `89`셀로 48m 차이며, 차단해도 445셀과 나머지 15개 배치에 도달한다.
- 이전 seed/hash의 RunState는 동일 Stable ID 여부와 관계없이 기본 Reject 정책으로 거부
- 증거: `E:\CodexValidation\M2Reimport1124437154_20260903` (`ECHO_VAULT_M2_INTEGRATION.md` 상세 참조)
- 이전 7방 리믹스 후보 seed `42448` / `43318`은 이력으로만 보존하며 M7 입력이나 추가 Bake로 사용하지 않음
- M3/M4 회귀: 동일 seed/hash/식별자 유지, EditMode `23/23`, 전체 PlayMode `27/27`, Mono Standalone `60/60`
- H-05 최신 회귀: Source/나머지 15개 배치/식별자 유지, Override/Final만 갱신. LevelMaker EditMode `112/112`,
  PlayMode `11/11`; 소비자 EditMode `33/33`, PlayMode `37/37`, Mono Standalone `111/111` (상세 M6-09).

### 완료 게이트

- 대표 임무가 매번 같은 구조와 목표 배치로 로드된다.
- Stable ID 중복 또는 누락이 없다.
- 중계기 두 개, 금고, 코어, 탈출구가 항상 유효한 진행 순서로 연결된다.
- M1의 회색 상자 완주 테스트가 Baked 대표 임무에서도 통과한다.
- 절차 생성 실패가 조용히 잘못된 임무로 이어지지 않고 명확히 중단·보고된다.

## M3. NORA 오프라인 안정 모드

### 목표

백엔드 연결 없이도 NORA가 상황을 설명하고 세 가지 제한 행동을 안전하게 실행하게 한다.

### 작업

- [x] `M3-01` NORA Character Profile과 임무 단계별 대화 컨텍스트 작성
- [x] `M3-02` 고대비 최신 대화, UI Toolkit `TextField` 기반 한글 IME 자유 입력, 상태와 빠른 명령을 표시하는 `NoraPresentationDriver` 구현
- [x] `M3-03` `reveal_nearest_relay` Action Profile/Handler 구현
- [x] `M3-04` `open_emergency_gate` Action Profile/Handler 구현
- [x] `M3-05` `emergency_repair` Action Profile/Handler 구현
- [x] `M3-06` 세 행동의 `CanExecute` 조건을 게임 코드에서 최종 검증
- [x] `M3-07` Backend 의도 분류와 분리되고 소비자 `CanExecute`를 거치는 목표 위치, 문 우회, 긴급 수리 빠른 명령 매크로 구현
- [x] `M3-08` Mock 응답과 진행 필수 안내문 작성
- [x] `M3-09` 허용·거부·중복 요청·잘못된 상태 시나리오 테스트
- [x] `M3-10` AI 컴포넌트가 없어도 핵심 임무가 진행되는 안전 경로 확인
- [x] `M3-11` HUD 자원 막대와 NORA 패널의 고대비 프로토타입 가독성 보강
- [x] `M3-12` 비상문 문짝·차단 Collider를 구현하고 고정 문틀과 이동 Panel을 분리 (기존 Content Key·Stable ID 유지)
- [x] `M3-13` 닫힌 문 이동·대시 차단, 열린 문 통과, NORA 없는 실제 우회 이동 — H-05 재배치 후 88셀/264m 회귀 통과
- [x] `M3-14` 채팅창 직접 클릭만 편집에 진입하도록 포커스 분리; 이동키·Tab·패널 재활성화의 자동 포커스와 클릭 관통 사격 방지

> M3는 기능 게이트를 완료했다. 원본 Bake의 Placeholder는 보존하고 소비자 M4 Variant로 실물 비상문을 연결했다.
> H-05 재배치 후 개방 이득은 바닥 그래프 최단 거리 기준 16셀(48m)이며 필수 진행 조건이 아니다.
> 적·시설 Collider까지 유지한 별도 우회 경로는 88셀/264m를 실제 이동했다. 전투 난이도·시야 승인은 별도다.

### 권한 경계

- NORA는 임무 상태를 직접 변경하지 않는다.
- Action Handler는 `MissionDirector` 또는 대상 기믹에 요청만 보낸다.
- 모든 요청은 거리, 현재 상태, 사용 횟수, 진행 건너뛰기 여부를 다시 확인한다.
- 한 대화 턴에는 최대 한 행동만 실행한다.
- 응답 실패는 UI 안내로 종료하며 플레이어 조작을 막지 않는다.

### 산출물

- NORA Mock 프로파일
- 최신 대화·한글 IME 자유 입력·빠른 명령을 갖춘 고대비 통신 패널
- 제한 행동 Handler 3종
- 허용/거부 자동 테스트

### 완료 게이트

- 네트워크를 끈 상태에서 전체 임무를 완료할 수 있다.
- 조건 미충족 행동은 부작용 없이 거부된다.
- 조건 충족 행동은 한 번만 정확히 실행된다.
- NORA 응답 지연이나 실패가 임무 상태를 잠그지 않는다.
- 긴급 수리와 문 우회의 사용 제한이 재시작 시 올바르게 초기화된다.

### 완료 기준선 (2026-09-03)

- Character/Action/단계 컨텍스트 프로파일: `Assets/Game/Content/Nora`
- 오프라인 구성: AI Character Kit `NpcConversationBehaviour`의 `Mock` 모드와 `NpcActionCoordinator`
- 하이브리드 UI: 최근 대화 한 건만 표시하고, 자유 입력은 한글 IME를 지원하는 UI Toolkit `TextField`를 사용
- 입력 비활성 회귀 수정: Resources 패널 설정에 기본 테마·Player ICU 의존성을 포함하고, 배경을 입력창 뒤로 이동
- 응답 대기 중 초안 편집 유지, 중복 전송만 차단, `UIDocument` 재활성화 시 초안과 클릭 연결 복구
- 입력창 직접 클릭만 편집 시작; WASD·방향키·Space·Enter·Tab, 응답 완료와 패널/문서 재활성화로 자동 포커스하지 않음
- Escape·창 밖 클릭·전송·패널 닫기로 초안을 보존하며 편집 종료; 클릭 관통 사격과 해제 프레임의 게임 입력 재사용 차단
- 제출 경계: 자유 문장은 Mock/Backend 대화 경로, 신뢰된 빠른 명령 버튼은 로컬 Coordinator 경로를 사용하되 둘 다 소비자 `CanExecute`에서 최종 승인
- 빠른 명령: 중계기 표시 최대 3회, 경보 중 8m 이내 비상문 우회 1회, 손상 시 긴급 수리 1회
- M2 후속 연결: 기존 emergency gate/data cache Content Key와 Stable ID를 변경하지 않고 소비자 규칙 연결
- 권한 경계: Handler가 거리·단계·사용 횟수·대상 상태를 재검증하며 `MissionDirector` 단계를 직접 변경하지 않음
- 안전 경로: NORA GameObject 전체 제거 뒤에도 relay→core→extraction→final choice 완주
- M3/M4 완료 당시 Unity EditMode: `23/23` 통과 — M2 결정성·식별자, UI 설정, 7모델의 축·크기·재질·피벗 포함
- M3/M4 완료 당시 Editor PlayMode: `27/27` 통과, skip `0`; 기존 클릭 회귀 3개와 새 포커스·충돌·자산 호환성 검증 모두 통과
- 배치 입력 원인 해결: 포인터 전용 `NoraUiInputBridge`와 테스트 한정 `EditorInputTestScope`로 이벤트 전달을 분리하고 검사 후 설정 복원
- 이전 로컬 V3 Backend 의미 분류: `중계기 위치 표시해 줘`가 `request_reveal_nearest_relay`를 반환 (이번 외부 Backend 재검증은 아님)
- 이전 `unity-player-verification` TEST_PLAYER / Mono: `19/19`, `PLAYER_VERIFIED` (`E:\CodexValidation\NoraInputRecovery_20260903`)
- M3/M4 완료 당시 `INSTRUMENTED_STANDALONE` / Mono: assertion `60/60`, `PLAYER_VERIFIED`; 비개발 `BuildOptions.None`, 빌드 오류·경고 `0`
- 닫힌 문이 이동·대시를 차단하고 열린 문은 실제 입력으로 통과. 문틀·Stable 루트는 고정되며 셔터 외형만 하우징 안에 수납
- NORA 제거 후 80셀/240m의 대체 경로를 CharacterController로 이동해 실제 추출 Trigger 진입; 전투 AI만 격리하고 물리 차단체는 유지
- M3/M4 당시 증거: `E:\CodexValidation\EchoVaultM3M4_20260903`, Player 세션 `s-46d6db13877b41cd9929e9079f7c54de`; Scene Backend 설정과 M2 원본은 보존
- 이전 TEST_PLAYER 검증의 C: 중복 로그는 E: 보존 후 제거했다. 이번 INSTRUMENTED_STANDALONE은 native/성능 로그를 E:에 기록했으며, TEST_PLAYER 재사용 전에는 출력 경로 보완이 필요하다 (`NORA_M3_OFFLINE_MODE.md` 참고).
- Windows Editor/Game View의 실제 한글 IME 조합 입력은 자동 문자열 주입과 구분해 수동 재검수한다.
- 상세 계약: `NORA_M3_OFFLINE_MODE.md`

## M4. 영웅 자산 제작 및 교체

### 목표

회색 상자 진행을 유지하면서 시선이 집중되는 정적 기계 자산 여섯 종을 순차 교체한다.

### 교체 순서

1. 에코 코어
2. 플레이어 드론
3. 전력 중계기
4. 감시 포탑
5. 비상문과 문틀
6. 데이터 캐시와 전력 셀 공용 세트

### 자산별 작업

- [x] 자체 제작 레퍼런스와 실루엣 제작자 검수
- [x] Blender 형상 제작
- [x] 금속, 어두운 도장, 발광 패널 재질군 적용
- [x] Visual QA 수행 — Blender 14장, 실제 Player 17장
- [x] FBX portable package 생성 — `EchoVault_M4_HeroAssets_v1.1.zip`
- [x] Unity import 설정 확인
- [x] 미터 기준 스케일, 축, 피벗, 명명 규칙 확인
- [x] Collider와 상호작용 기준점 설정
- [x] Model Prefab Variant와 발광 상태 구성
- [x] 대표 카메라 시점의 역할·상태 가독성 제작자 검수

> M4는 2026-09-03 제작·통합 게이트를 완료했다. 체크된 Visual QA는 Codex의 화면 검수이며
> 사용자 미적 승인이나 M6 최종 플레이 품질 승인을 대신하지 않는다. 기존 M1/LevelMaker 원본은 삭제하지 않았다.

### 산출물과 완료 증거

- 6세트/7모델: EchoCore, PlayerDrone, PowerRelay, SecurityTurret, EmergencyGate, DataCache, PowerCell
- 제작 원본과 기준: [ArtSource/M4/ART_DIRECTION.md](ArtSource/M4/ART_DIRECTION.md), `HeroAssets.blend`, 재현 Python, Blender 렌더 14장
- Unity: `Assets/Game/Art/M4`, `Assets/Game/Resources/HeroAssets/M4`, `M4_HeroAssetGallery.unity`
- 11 URP 재질 슬롯, 53,972 triangles, 루트 회전 0·배율 1, 의미 자식 피벗·고정/이동 Collider 분리
- Binder가 기존 Stable 객체 11개와 플레이어에 런타임 시각을 연결; 16개 미션 배치/18개 전체 ID와 Baked hash 유지
- core 회전체·포탑 Head·드론 Muzzle 연동, 중계기 상태/스캔 복귀, 실제 사격·상호작용·문 통행·재시작 검사 통과
- 양면·상단 신호와 수납 셔터로 실제 카메라의 어두운 뒷면·상승 문짝 가림 문제 보완
- EditMode `23/23`, PlayMode `27/27`, Mono Player `60/60` 및 3개 Scene 검증; Missing Mesh/Material·미지원 셰이더 없음
- [portable 안내](ArtSource/M4/Portable/README_KO.md), [v1.1 ZIP](Distribution/M4/EchoVault_M4_HeroAssets_v1.1.zip), [완료 보고서](M3_M4_COMPLETION.md)

### 구현 원칙

- 드론 부유·기울기, 포탑 상부 회전, 문 슬라이드는 Unity 코드로 처리한다.
- 바닥과 벽의 미세 디테일은 타일 재질과 데칼을 우선한다.
- 새 자산 하나가 승인되기 전에는 다음 회색 상자 자산을 제거하지 않는다.
- 원본 Blender 제작 데이터와 Unity 전달용 파생 산출물을 분리한다.

### 완료 게이트

- 여섯 핵심 대상이 색, 실루엣, 발광 상태만으로 구분된다.
- 모든 Prefab의 스케일, 피벗, Collider가 게임플레이 계약과 맞는다.
- 자산 교체 뒤에도 M1~M3의 진행 및 상호작용 테스트가 통과한다.
- Missing Material, Missing Mesh, 분홍색 셰이더가 없다.

## M5. 조명·VFX·음향·UI 폴리시

### 목표

콘텐츠 수를 늘리지 않고 같은 시설의 정상·복구·경보 상태를 뚜렷하게 구분한다.

### 환경 상태

| 상태 | 필수 표현 |
|---|---|
| 정상 | 차가운 저전력 조명, 약한 발광, 탐사 앰비언트 |
| 중계기 복구 | 구역 조명 순차 점등, 전력 파동, 패널 활성화 |
| 경보 | 비상등, 경광, 스파크·증기, 경보 음악 레이어, 기존 비상문 잠금 유지 |

### 작업

- [x] `M5-01` 세 환경 상태를 제어하는 프레젠테이션 계층 구현
- [x] `M5-02` 부드러운 추적, 대시, 피격, 중계기, 코어 회수 카메라 피드백 구현
- [x] `M5-03` 스캔 원형 파동 VFX
- [x] `M5-04` 펄스 궤적과 충돌 스파크 VFX
- [x] `M5-05` 포탑 조준선과 사격 VFX — 소비자 굵기 곡선 정규화, 실제 Player 화면 재검수
- [x] `M5-06` 전력 셀 폭발 VFX
- [x] `M5-07` 중계기 활성화 파동 VFX
- [x] `M5-08` 에코 코어 왜곡과 탈출 전송 VFX
- [x] `M5-09` 탐사 앰비언트와 경보 리듬 레이어 전환
- [x] `M5-10` 주요 행동·적·기믹·UI 효과음 적용 — 원본 합성 WAV 19종
- [x] `M5-11` 목표 HUD, NORA 패널, 일시정지, 옵션, 결과 화면 완성
- [x] `M5-12` 두 엔딩의 20~30초 결과 연출 완성 — 각 24초, 세 자막 구간·신호 도형·결과·재시작
- [x] `M5-13` 처음 플레이하는 사용자의 무설명 완주 테스트 — 사용자 수동 `H-01` 통과

### 구현·자동·수동 검증 완료

- M2 Baked Stage·씬·M4 원본·기존 식별자를 보존하고 런타임 프레젠테이션만 연결했다.
- 32 VFX 슬롯/슬롯당 최대 64입자, 효과음 16채널+음악 2레이어로 예산을 제한했다.
- 체력·열·대시·스캔의 고대비 HUD, 동일 배율의 NORA 직접 클릭 입력, 정지·재개·옵션을 적용했다.
- 실제 창 모드 1280×720↔1600×900, 15초 자동 복원·취소·초안 보존·입력 소유권을 검사했다.
- 두 엔딩은 가속/건너뛰기 없이 각각 24.092초/24.000초 재생을 관측하고 Clean Restart까지 통과했다.
- 최종 캡처 검수에서 알림 배너·E 상호작용 안내·목표 표식의 영역을 분리했고 회귀 검사를 추가했다.
- 경보는 기존 비상문 잠금과 NORA 개방 규칙을 유지한다. 필수 경로에 새 잠금이나 새 Content ID를 추가하지 않았다.
- [연출 자산·재생성 계약](M5_PRESENTATION_ASSETS.md)과 [수동 승인 체크리스트](M6_MANUAL_ACCEPTANCE.md)를 참고한다.

### 완료 게이트

- 코어 획득 전후의 공간 분위기가 즉시 구별된다.
- 조준선, 위험 범위, 상호작용 가능 대상이 효과만으로 읽힌다.
- 카메라 효과가 조준과 위험 인지를 방해하지 않는다.
- 모든 중요 사건에 시각 또는 음향 피드백이 있다.
- 옵션과 일시정지에서 게임 상태가 손상되지 않는다.
- 신규 플레이어가 별도 구두 설명 없이 임무를 완료한다.

## M6. Windows Player 검증 및 프로토타입 후보

### 목표

에디터가 아닌 Windows Player에서 핵심 진행을 반복 검증하고 배포 가능한 후보를 만든다.

### 자동 검증 시나리오

| ID | 시나리오 | 통과 조건 |
|---|---|---|
| `PV-BOOT` | Boot | 메인 진입점과 필수 서비스가 정상 초기화됨 |
| `PV-STAGE` | Fixed Stage | 대표 Stage ID와 Blueprint hash가 기준값과 일치함 |
| `PV-SPAWN` | Spawn | 플레이어가 입구의 유효한 지점에 배치됨 |
| `PV-RELAY` | Relay A/B | 두 중계기 뒤 금고 상태가 정확히 변경됨 |
| `PV-NORA-DENY` | Operator Denied | 조건 미충족 행동이 부작용 없이 거부됨 |
| `PV-NORA-ALLOW` | Operator Allowed | 조건 충족 시 정확히 한 행동만 실행됨 |
| `PV-CORE` | Core Pickup | 코어 획득 뒤 경보 탈출 상태로 전환됨 |
| `PV-EXTRACT` | Extraction | 출구와 선택 뒤 결과 화면이 표시됨 |
| `PV-FAILURE` | Failure | 드론 파괴 뒤 임무를 다시 시작할 수 있음 |
| `PV-SEED` | Same Seed | 같은 시드의 Stable ID와 목표 배치가 동일함 |
| `PV-RESTART` | Clean Restart | 이전 런 상태가 다음 런에 남지 않음 |

### 작업

- [x] `M6-01` `GameVerificationFacade` 공개 계약 구현 — 실제 서비스·Stage·해시·ID·연출 자산을 검사
- [x] `M6-02` 고정 임무와 NORA 행동 시나리오 구현 — 기존 103개+H-05 8개, 총 111 assertion
- [x] `M6-03` 초기 Mono `INSTRUMENTED_STANDALONE` 60/60 + Editor 검증 연결 (`SCENARIO_TEST_PLAYER` 경로 대체, 아래 사유)
- [x] `M6-04` 최종 `INSTRUMENTED_STANDALONE` 검증 연결 — Mono, 111/111, `PLAYER_VERIFIED`
- [x] `M6-05` 실패 시 증거가 부족하면 성공으로 간주하지 않는 fail-closed 처리 — 필수 서비스 누락 검사·미완료 영수증 보존
- [x] `M6-06` 깨끗한 검증 사본에서 패키지 복원과 Player 빌드 확인 — 비계측 RC2, Editor/Test/하네스 제외
- [x] `M6-07` 두 엔딩과 재시작 회귀 테스트 — 각 24초 전체 연출, 일시정지, 상태·풀 소유권 초기화
- [x] `M6-08` NORA 클릭 포커스·직접 편집 규칙 회귀 — 최신 PlayMode 37/37과 Mono Player 대응 경로 통과
- [x] `M6-09` H-05 비상문 위치 보완 — 허브 동쪽 `(20,9)`, yaw 90° 반영, LevelMaker Override 재Bake·재Import 및 물리/Player 재검증 완료
- [x] `M6-10` 가로 통로 앞쪽 벽의 드론 가림 보완 — Stage 셀·벽 높이 기반 안전 시야와 실제 가림 시 오버헤드 보조 시점을 고정/랜덤 맵에 공통 적용
- [x] `M6-11` NORA 중계기 표시 안내 보완 — 거리와 화면 가장자리 8방향 표식을 적용하고 안내 문구를 실제 동작과 일치시킴; 벽 관통 직선·바닥 경로는 추가하지 않음

H-05의 평행 통로 피드백을 반영해 기존 맵·시드·다른 15개 배치를 유지하면서 비상문만 이동했다.
단축 이득은 바닥 그래프상 6m에서 48m가 됐고, 양방향 폐쇄/개방 물리와 NORA 없는 하단 우회를 검증했다.
사용자 수동 검수에서 H-05를 포함한 기존 승인 항목은 통과했다. 이후 확인한 벽 가림과 목표 안내 불일치는
`M6-10`/`M6-11`에서 런타임 랜덤 맵에도 적용되는 방식으로 보완했고 M7 Mono Player에서 동작과 캡처를 검증했다.
[재배치 결과와 화면 근거](H05_EMERGENCY_GATE_RELOCATION.md)를 따른다.

### 검증 결과와 모드 결정

- 최신 소비자 전체 EditMode `33/33`, PlayMode `37/37`, skip `0`; LevelMaker `112/112`, `11/11`.
- 지정 `unity-player-verification`: `INSTRUMENTED_STANDALONE` / Mono / `BuildOptions.None`.
  H-05 `Player_02` / `s-3c63ad58141641649364aede3b635b10`: **111/111, 41 PNG, PLAYER_VERIFIED**, 빌드 오류·경고 `0`.
- 원본 프로젝트와 Git 메타데이터는 skill 실행 전후 `UNCHANGED`. 기존 Git 의존성을 정적 스캐너가
  해석하지 않는 Doctor 경고 1건은 남고, Unity 패키지 복원·컴파일·Player 검증은 통과했다.
- `M6-03`의 원래 Test Player 경로는 봉인된 0.4.0 도구의 native 로그·부가 성능 결과 C: 출력 제약 때문에
  실행하지 않았다. E: 출력이 지원되는 승인된 초기 Standalone과 전체 Editor 테스트로 대체했으며
  호환성 프로필·검증기·패키지·Unity 버전은 수정하지 않았다. 초기 세션은 `s-e05562d0aeb347fabb9be4f7c1aaafe9`다.
- H-05 별도 비계측 후보 `Candidate_01`: Windows64 Mono/None, 오류·경고 `0`, ZIP 전수 해시 검증.
  원래 Assets/Packages/ProjectSettings 617파일을 후보와 비교하고 계측 사본의 제한된 실행 설정 차이는 별도로 기록한다.
- [Windows RC2 ZIP](Distribution/M6/EchoVault_M6_Windows_RC2.zip) · [manifest](Distribution/M6/EchoVault_M6_Windows_RC2.manifest.json) ·
  [실행 안내](Distribution/M6/README_KO.md). 이 EXE 자체를 자동 실행한 것은 아니며 알려진 시야 문제를 포함한 재배치 검수용이다.
- 최신 증거 루트: `E:\CodexValidation\EchoVaultH05Relocation_20260904`. 결과·실패·화면·정리 근거는
  [H-05 보고서](H05_EMERGENCY_GATE_RELOCATION.md), 이전 RC1 이력은 [M5_M6_COMPLETION.md](M5_M6_COMPLETION.md)에 보존한다.

### 수동 검수 — 사용자 승인 완료

- [x] 실제 키보드·마우스 조작감
- [x] 카메라 가독성과 멀미 가능성
- [x] 조명과 VFX의 전투 가독성
- [x] 음악·효과음·통신 음량 균형
- [x] 플레이 시간과 난이도 곡선
- [x] 프레임 성능과 순간 끊김
- [x] NORA 대사의 캐릭터성과 반복 피로도
- [x] 옵션, 포커스 상실, 해상도 변경 후 복귀

구체적인 실행 절차와 `H-01`~`H-07` 기록 양식은 [M6_MANUAL_ACCEPTANCE.md](M6_MANUAL_ACCEPTANCE.md)에 있다.
자동 API/확정 문자열/창 모드 검증이 실제 OS IME·Alt+Tab·전체 화면·무설명 전투 완주를 대체하지 않는다.
사용자가 `H-01`~`H-07`을 모두 통과로 확인했다. 이 승인은 기존 대표 Stage 기준이다. 이후 구현한
`M6-10`/`M6-11`의 최종 화면 체감과 새 Remix 난이도 곡선은 [M7 완료 보고](M7_COMPLETION.md)의 사람 확인 항목으로 분리한다.

### 완료 게이트

- 모든 P0 자동 검증 시나리오가 Windows Player에서 통과한다.
- 대표 임무를 연속 실행해도 상태 누적이 없다.
- 치명적 진행 불가, 크래시, 컴파일 오류, Missing Reference가 없다.
- 수동 검수에서 출시 후보를 막는 P0 문제가 없다.
- 검증 결과와 수동 검수 결과를 서로 대체하지 않고 별도로 기록한다.

## M7. 런타임 리믹스 및 상황 인식 NORA

### 목표

현재 Baked 대표 임무와 오프라인 안전 경로를 회귀 기준으로 보존한다. 대표 임무 완료 뒤에는
LevelMaker Runtime Core가 매 런 새 Stage를 생성하고, 연속 클리어에 따라 상한 안에서 난이도가
상승하는 Remix Run을 제공한다. 선택형 Backend NORA에는 실제 게임 규칙과 현재 런 상태를 전달한다.

### 확정 기술 기준

- 소비자 프로젝트의 Baked Stage는 현재 `Version_2daf03ebd0d444d09d9f434f4352a70b` 하나만 남긴다.
  이전 두 Bake는 외부 참조와 `.meta` 쌍을 검사한 뒤 제거하며, 대표 Definition의 seed/hash/Stable ID는 유지한다.
- Remix는 추가 `SavedBlueprint`나 `BakedPrefab`을 만들지 않고 `Procedural + RuntimeBuild + StableV2 + RunSeed`를 사용한다.
- Player에 필요한 LevelMaker 의존성은 이미 임베드된 `com.dntlr2000.rogue-dungeon-lab.core@0.13.0` 하나다.
  Lab은 샘플 HUD·카메라·플레이어가 중복되고 Baking은 Editor 전용이므로 소비자 Player에 Import하지 않는다.
- 현재 M2 Recipe는 임무 Content 수가 모두 0이고 16개 배치는 Saved Blueprint 전용 Override에 있다.
  따라서 모드 전환만으로 Remix를 만들지 않고, 절차 생성 Blueprint에 필수 임무 Content를 넣는 결정적 Planner를 추가한다.
- 대표 Stage는 고정 stageId/seed/source·override·final hash/Stable ID를 검사한다. Remix는 generator/recipe/catalog,
  필수 Content 수량, 고유 Stable ID, 도달 가능성, 실제 RunSeed와 생성된 final hash를 검사하는 별도 계약을 사용한다.
- 공유 Recipe 자산을 런타임에 직접 변경하지 않는다. 난이도별 불변 프리셋이나 런타임 복사본을 사용한다.

### 선행 시각 보완 — 완료

- [x] `M6-10`: 셀 크기·벽 높이로 기본 시야를 제한하고 실제 Walls Collider가 가리면 오버헤드 보조 시점으로 전환한다.
- [x] `M6-11`: 중계기 표시 문구를 실제 거리 표식과 일치시키고 화면 가장자리 8방향 화살표를 적용했다.
  벽을 관통하는 단순 직선이나 경로 오인이 가능한 바닥 선은 사용하지 않는다.

### 런타임 리믹스 작업

- [x] `M7-01` 최신 대표 Bake의 Prefab·Manifest 참조를 확인하고 과거 `Version_d7aa...` / `Version_3f354...` 자산과 `.meta` 제거
- [x] `M7-02` Remix 전용 Stage Definition과 상한 있는 난이도 Tier 프리셋 구성 — Tier 0/1/2에서 8/10/12방과 적·위험물 압력 증가
- [x] `M7-03` LevelMaker Runtime Core에 절차 생성 후 검증·Build 전에 실행되는 결정적 Blueprint 후처리/임무 배치 확장점을 추가하고
  package 버전 상승·UPM 동기화·소비자 호환성 검증 수행
- [x] `M7-04` `EchoVaultRemixMissionPlanner` 구현 — 중계기 2개, 코어, 추출구와 Tier별 문·레이저·적·파괴물·보상을
  방 분리, 최소 거리, 진행 순서, 우회 가능성 조건에 맞춰 배치하고 생성 Stable ID와 final hash에 포함
- [x] `M7-05` `DungeonStageBootstrap`, `DungeonContentBinder`, NORA 대상 검색을 대표 고정 계약과 Remix 동적 계약으로 분리하고
  런타임 Floor/Wall에 ECHO VAULT 재질·충돌·카메라 규칙 적용
- [x] `M7-06` 대표 임무 최초 완료 뒤 Remix Run을 해금하고 `remixClearCount → difficultyTier` 진행을 저장 — 임무 핵심 순서는 고정
- [x] `M7-07` `{schema, runIndex, tier, seed, recipeHash, catalogHash, finalBlueprintHash}` Run Descriptor 기록,
  조건 불충족 Seed의 제한적 결정 재시도와 마지막 유효 Seed/대표 Stage fail-closed 대체 구현
- [x] `M7-08` 같은 Tier+RunSeed의 Blueprint/hash/Stable ID 결정성, 필수 목표 도달 가능성, Clean Restart, 연속 클리어와
  대표 Stage 무회귀를 Editor 및 `unity-player-verification` Mono Player로 검증; 최소 영수증·로그만 보존하고 임시 프로젝트·Build·Library 제거

### 선택형 AI 확인 기준선

- [x] `M7-09` 사용자가 수동 연결한 BackendActions 모드에서 자유 문장의 의도 분류와 제한 행동 실행 확인
- 이 기준선의 V3 BackendActions 연결은 `M7-19`에서 공식 V4 BackendContext로 교체했다.
- Backend 요청은 사용자 문장·세션 기억과 분리된 Grounding snapshot에 Character canon, Lore, 체력,
  Mission Phase, 중계기 진행도, 다음 목표와 Run Descriptor를 담는다.
- Backend 대사는 유지하고 소비자 행동 성공/거부는 별도 결과 배지에 표시한다. 실제 행동 권한은 기존 `CanExecute`와
  요청 시점 `snapshotId` 재검증에 계속 둔다.

### 상황 인식 NORA 작업

- [x] `M7-10` Backend 탐지, BackendContext V4 모드, 요청 중 상태, 시간 제한과 취소를 표시하고 명시적인 Mock/Backend 경계 유지
- [x] `M7-11` 공격·대시·스캔·상호작용과 적 대응법, 존재하지 않는 장비·엄폐·인벤토리 금지를 담은
  `NpcLoreProfile` 작성; `NoraGameKnowledgeProfile`은 Backend 실패 시의 오프라인 안전 답변만 담당
- [x] `M7-12` 매 사용자 턴 직전에 체력/최대 체력, 생존·과열·능력 준비 상태, Mission Phase, 중계기 수,
  다음 목표·거리, 비상문·코어 상태, Run 종류·Tier·Seed를 수집하는 `NoraGameContextSnapshot`과
  공식 `NpcContextProviderBehaviour` 기반 `NoraRuntimeContextProvider` 구현
- [x] `M7-13` 공식 AI Character Kit V4 요청과 reference Backend의 Grounding 계약을 사용해
  Character canon, Lore와 request-time observation을 사용자 발화·세션 기억에서 분리
- [x] `M7-14` Backend가 생성한 대사를 행동 결과가 덮어쓰지 않게 하고 결정적 결과 배지/보조 문구를 분리;
  실제 결과의 AI 후속 대사는 재실행 Trigger가 없는 두 번째 outcome 턴으로 선택 구현
- [x] `M7-15` 연결·응답 실패 시 BackendContext 모드는 유지하되 현재 상태 기반 OFFLINE 안전 응답과 원문 초안을 복구하고,
  오래된 응답·행동이 변경된 게임 상태를 덮지 않도록 재검증
- [x] `M7-16` 자유 문장 한 턴 최대 한 행동, 거리·단계·횟수 `CanExecute`, 거부 시 무부작용과 Backend 실패 후 입력 복구 회귀 검증
- [x] `M7-17` TTS/STT를 선택 기능으로 분리하고 음성 입출력을 비활성화한 상태에서도 모든 대화·행동·임무가 동작하도록 유지
- [x] `M7-18` 현재 체력·목표·실제 조작·적 대응 fact와 Character 행동 규칙을 매 요청에 담고,
  성공한 Backend 응답에 Mock 문구를 사용하지 않음
- [x] `M7-19` 임베디드 호환 포크를 공식 AI Character Kit `v0.4.0` 555개 파일과 일치시키고,
  V4 서버 40개 파일 동기화, `BackendContext` Scene 전환, NORA 배경·가치·규칙·예시와 Lore 17개,
  Runtime observation 12개를 `NpcContextCoordinator`에 연결
- [x] `M7-H08` 갱신된 V4 Backend를 재시작한 뒤 체력·목표·전투·세계관 질문의 실제 AI grounding 수동 재검증

### 완료 게이트

- 소비자에는 현재 대표 Baked Stage 한 버전만 존재하고, 백엔드 없이도 M6 대표 임무가 동일하게 동작한다.
- 모든 Remix Stage에 중계기 2개, 코어와 추출구가 존재하며 진행 순서대로 도달할 수 있다.
- 같은 Tier와 RunSeed는 같은 Blueprint hash, Content 배치와 Stable ID를 만들고 다른 Seed는 유효한 변형을 만든다.
- 연속 클리어가 난이도를 단계적으로 높이되 상한을 넘거나 진행 불가 Stage를 확정하지 않는다.
- NORA가 실제 조작법, 현재 체력, 중계기 진행도와 다음 목표를 현재 게임 상태와 일치하게 답한다. 자동 grounding 계약과
  실제 모델 대화 `M7-H08` 사용자 승인을 모두 통과했다.
- Backend 응답이나 행동 결과 표현이 한 턴에 둘 이상의 행동, 상태 건너뛰기 또는 입력 잠금을 만들지 않는다.
- 로컬 Backend가 없거나 실패해도 명시된 대화 모드, OFFLINE 안전 응답, 재시작, 두 엔딩과 대표 임무 검증이 손상되지 않는다.

### 구현·검증 결과

- 소비자 게임 EditMode `50/50`, PlayMode `45/45`; M7 NORA V4 상황 컨텍스트 PlayMode `4/4`.
- 공식 AI Character Kit V4 핵심 계약 EditMode `16/16`; reference Backend TypeScript build 및 Vitest `95/95`.
- 공식 UPM source 555개 파일과 임베디드 패키지의 누락·내용 불일치 `0`; 서버 40개 파일 동기화 후
  임베디드 배치용 fixture 상대경로 어댑터 2개만 유지.
- LevelMaker Core 후처리 EditMode `7/7`, UPM 패키지 경계 `4/4`; 생성 Core와 소비자 Core 130파일 SHA-256 동일.
- 지정 `unity-player-verification`의 `INSTRUMENTED_STANDALONE` / Mono / 비개발 빌드:
  **`32/32`, PNG `3/3`, 오류 `0`, 경고 `0`, `PLAYER_VERIFIED`**. 대표 해금, Remix 재시작 결정성,
  연속 4회 클리어, Tier 0→1→2→2 상한, NORA 컨텍스트와 시각 보완을 실제 Player에서 확인했다.
- 최종 영수증은 `E:\CodexValidation\EchoVaultM7_PlayerVerification\result.json`에 보존했다.
  검증 후 세 격리 프로젝트·Library·Player Build 약 6.0GiB를 제거하고 최소 증거 11.03MiB만 남겼다.
- 주관적 화면 체감, 실제 연결 Backend 대화 품질과 장기 난이도 체감도 [M7 완료 보고](M7_COMPLETION.md)의 사용자 승인으로 닫았다.

## M8. 결정적 환경 아트 패스

### 목표

M4 영웅 자산의 짙은 장갑판·티타늄·황동과 제한된 청록/황색 발광 언어를 Stage 공간으로 확장한다.
대표 Baked Stage를 다시 Bake하거나 Remix 생성 규칙을 변경하지 않고, 두 모드에 같은 결정적 시각 장식을 적용한다.

### 확정 기술 기준

- LevelMaker의 3m 셀을 모듈 단위로 사용하고 벽, 방 가장자리, 낮은 바닥 인셋 세 배치 계층으로 제한한다.
- 환경 Prefab은 시각 전용이다. `Collider`, 개별 `Light`, gameplay 컴포넌트와 Content Key/Stable ID를 추가하지 않는다.
- 장식 계획은 Blueprint seed/hash, 프로필 버전과 셀 좌표만 사용한다. 프레임 시간이나 Unity 전역 난수에 의존하지 않는다.
- 입구·출구와 모든 gameplay spawn 주변을 비우며, 복도와 이동 중심부에는 입체 장식을 놓지 않는다.
- 대표 Stage의 기존 Blueprint, Baked Prefab, final hash와 16개 Stable ID는 변경하지 않는다.
- 바닥·벽은 256px 반복 Albedo/Normal과 저비용 `URP/Simple Lit`을 사용한다. M4 공유 재질은 소형 모듈에 재사용한다.

### 작업

- [x] `M8-01` M4 시각 언어와 LevelMaker 3m 셀 기준을 [환경 아트 방향](ArtSource/M8/ART_DIRECTION.md)에 고정
- [x] `M8-02` Blender 5 원본과 portable FBX로 벽 3종, 방 가장자리 2종, 바닥 2종 제작
- [x] `M8-03` 바닥·벽용 seamless Albedo/Normal 4장과 URP Simple Lit 재질 2종 생성
- [x] `M8-04` FBX 축·단위·접선·M4 재질 remap과 Collider 없는 Model Prefab Variant 7종 구성
- [x] `M8-05` Blueprint 직렬화 순서와 무관한 `EchoVaultDecorationPlanner` 및 버전 프로필 구현
- [x] `M8-06` `DungeonStageBootstrap`에서 대표 Baked Stage와 Runtime Remix에 동일한 표면·장식 적용
- [x] `M8-07` 입구·출구 2셀, gameplay spawn 1셀 여유와 room-only 배치, 재시작 중복 제거 구현
- [x] `M8-08` 재질별 Blender 메시 결합으로 전체 원본 렌더러를 67개에서 32개로 축소
- [x] `M8-09` 자산·결정성·여유·대표/Remix 재시작 회귀와 Mono Windows Player 자동 완주 검증
- [x] `M8-10` Unity/Blender 갤러리, Import 보고서와 완료 인계 문서 연결
- [x] `M8-H01` 대표와 최소 3개 Remix seed를 실제 플레이해 색감·반복감·가독성·프레임 체감 승인

### 산출물과 계약

- 제작 원본: `ArtSource/M8/EnvironmentKit.blend`, `ArtSource/M8/build_environment_kit.py`, `ArtSource/M8/Portable`
- Unity 파생 자산: `Assets/Game/Art/M8`의 FBX 7개, Prefab Variant 7개, 표면 재질 2개, 텍스처 4개
- 런타임 프로필: `Assets/Game/Resources/Environment/M8/EchoVault_M8_Environment.asset`
- 검수 Scene: `Assets/Game/Scenes/M8_EnvironmentGallery.unity`
- 대표 Stage 기준 장식 72개, 렌더러 354개, 결정적 서명 `8aedff66`
- Blender 원본 합계 15,160 triangles, 32 mesh/renderers; 런타임 장식에는 Collider와 Light가 없다.

### 자동 검증 결과

- M8 전용 EditMode `4/4`, 대표 M8 PlayMode `1/1`, Remix 회귀 `3/3` 통과
- 소비자 게임 전체 EditMode `54/54`, PlayMode `49/49`, 실패·스킵 `0`
- Windows64 Development Player: Mono, 프로젝트 기본 Graphics API, 빌드 오류 `0`, 경고 `0`
- 실제 Player 자동 완주: 대표 `stageId`, final hash, 16개 바인딩, 제거 기록 2개와 `Completed` 확인
- 대표 final hash `4878e1b4980801068957ee2a95813094a1fe59e7fa2f62609fc8605eb9ca2813` 및 기존 Stable ID 변경 `0`
- 검증 근거와 사용자 승인 결과는 [M8 완료 보고](M8_ENVIRONMENT_ART.md)에 기록한다.

### 완료 게이트

- 두 Stage 모드에서 같은 프로필이 적용되고 같은 Blueprint는 장식 ID·Transform·서명을 재현한다.
- 새 장식이 통로, 출입구, 임무 대상, 적 또는 파괴물 충돌을 바꾸지 않는다.
- 대표 Baked 계약과 Remix seed/hash/Stable ID 결정성이 유지된다.
- 프로젝트 기본 Graphics API의 Mono Windows Player에서 빌드와 대표 임무 자동 완주가 통과한다.
- 최종 미감과 장시간 성능은 자동 검증과 구분해 `M8-H01`에서 사용자가 승인했다.

## M9. 에코 코어 회수 후 제한 시간 탈출

대표 Baked와 Remix Tier 0~2에 거리 기반 시간 예산, 자동 경로, 단계별 시설 경보, NORA 요청 시점 정보를 적용한다.
대표 267m/6m/s는 90초이며, 닫힌 문 기준 `max(45, ceil5(거리/속도×1.6+15))`로 고정한다.
시간 초과는 즉시 별도 원인 실패, 같은 임무·시드 전체 재시작이다. 최종 선택은 무제한이다.

- [x] `M9-01` 단일 타이머 권한·90초 예고·중복 시작 방지·0초 추출 실패 우선순위
- [x] `M9-02` 최종 Blueprint 4방향 경로·닫힌 문 우회·완전 개방 후 지름길·준비 실패 처리
- [x] `M9-03` 자동 출구 표식·청록 통로 화살표·가림 보조선·4Hz 셀/문 갱신
- [x] `M9-04` 상단 전용 타이머·50%/20% 경보·마지막 10초 경고음·기존 옵션 적용
- [x] `M9-05` V4 탈출 관찰·Lore/게임 지식·연속 수치 제외 신선도·통신 중 시간 진행 안내
- [x] `M9-06` 실패 원인 구분·체력 보존·Stage/Scene 수명 정리·M1 기존 진행 호환
- [x] `M9-07` 전체 게임 EditMode `77/77`·대표 거리·Tier별 10개 런 경로/시간 재현성 검증
- [x] `M9-08` 전체 게임 PlayMode `56/56`·마감/추출/정지/통신/사망/재시작/양쪽 선택 검증
- [x] `M9-09` 지정 skill `INSTRUMENTED_STANDALONE / Mono` 원본 `PLAYER_VERIFIED`·37/37 assertion·캡처 6/6·빌드 오류/경고 0·종료 코드 0
- [x] `M9-10` 설계값·호환성·검증·수동 승인·정리 방침 문서화
- [x] `M9-11` 원본 판정 7회·필수 증거 보존 후 소유한 사본·빌드·캐시 11개 경로 정리, 10.19 GiB 확보
- [ ] `M9-H01` 대표 90초의 압박감과 여유, 비상문 단축 체감
- [ ] `M9-H02` 여러 Remix Tier/seed의 시간 여유·난이도 조합
- [ ] `M9-H03` 벽/코너/해상도별 경로·드론·적·UI 가독성
- [ ] `M9-H04` 경고음 부담과 음량/효과/광량 변화 줄이기 옵션
- [ ] `M9-H05` 실제 V4 Backend 상황 대사, 한글 통신 중 시간 진행·편집 종료 후 조작감

증원·체크포인트·재Bake·패키지 갱신·GitHub 릴리즈는 이번 범위 밖이다.
자동 검증과 수동 승인을 모두 통과하기 전 M9 전체를 완료 처리하지 않는다.

## 6. 시스템 의존성

| 선행 요소 | 후행 요소 | 이유 |
|---|---|---|
| `MissionDirector` 상태 계약 | 적, 기믹, UI, NORA | 상태 소유권이 먼저 고정되어야 결합도가 낮아짐 |
| 회색 상자 완주 루프 | LevelMaker 통합 | 생성 문제와 게임 규칙 문제를 분리하기 위함 |
| 대표 Baked 임무 | 최종 조명·연출 | 공간이 고정돼야 조명과 카메라 연출을 검수할 수 있음 |
| OFFLINE 안전 NORA | 선택형 BackendContext AI | 오프라인 진행 경로가 먼저 보장되어야 함 |
| Runtime Core Blueprint 후처리 계약 | Remix Mission Planner | 생성 결과가 Build/hash/RunState에 포함돼야 함 |
| Run Descriptor와 `RunSeed` | 난이도 단계·오류 재현 | 같은 런을 다시 만들고 실패 Seed를 추적해야 함 |
| NORA Character canon·Lore·Runtime observation | Backend 상황 응답 | 모델이 존재하지 않는 규칙을 추론하지 않게 함 |
| 게임플레이 Prefab 계약 | Blender 자산 교체 | 스케일, 피벗, Collider 요구를 자산 제작 전에 확정해야 함 |
| Verification Facade 계약 | Player 자동화 | OS 입력 자동화에 의존하지 않고 결정적으로 검증하기 위함 |
| P0 Windows Player 후보 | 리믹스·TTS/STT | 확장 기능이 핵심 프로토타입 안정화를 지연시키지 않게 함 |

## 7. 핵심 기술 계약

### 임무 상태

```text
Briefing
→ ActivatingRelays
→ VaultUnlocked
→ CoreAcquired
→ AlarmEscape
→ FinalChoice
→ Completed
```

- 모든 상태 전이는 명시적 조건을 가진다.
- 잘못된 순서의 요청은 거부하고 원인을 기록한다.
- 시각 연출 완료 여부가 핵심 상태 전이의 유일한 조건이 되지 않게 한다.
- 재시작은 현재 런의 모든 런타임 상태를 폐기하고 새 컨텍스트를 만든다.

### 입력

| 입력 | 기능 |
|---|---|
| WASD | 이동 |
| 마우스 | 조준 |
| 좌클릭 | 펄스 발사 |
| Space | 대시 |
| Q | 스캔 |
| E | 상호작용 |
| T | NORA 통신창 |
| Esc | 일시정지 |

### NORA 행동

| Action ID | 효과 | 핵심 제한 |
|---|---|---|
| `reveal_nearest_relay` | 다음 목표의 거리와 화면 가장자리 8방향 표식을 잠시 표시 | 유효한 미완료 목표가 있어야 함 |
| `open_emergency_gate` | 가까운 비상문 개방 | 거리·잠금·진행 건너뛰기·사용 횟수 검사 |
| `emergency_repair` | 체력 일부 회복 | 임무당 1회, 실제로 회복이 필요한 상태 |

## 8. 위험 관리

| 위험 | 영향 | 조기 신호 | 대응 |
|---|---|---|---|
| 외부 패키지 입수 또는 Unity 6.5 호환 실패 | M2/M3/M6 지연 | import 오류, API 변경, assembly 충돌 | M0에서 버전 고정과 최소 통합 스파이크 수행 |
| Git 기준선 부재 | 변경 손실과 롤백 곤란 | 생성 파일과 소스 변경 구분 불가 | 기능 개발 전에 M0 저장소 기준선 완료 |
| LevelMaker를 너무 일찍 결합 | 원인 분리가 어려운 진행 버그 | 생성과 미션 로직이 동시에 실패 | M1 고정 회색 상자 완주 후 M2 시작 |
| AI가 임무 상태를 직접 변경 | 비결정적 진행 불가 | 같은 문장에 다른 진행 결과 | Handler 요청과 `CanExecute` 최종 검증 유지 |
| 영웅 자산 제작 병목 | 플레이 가능 빌드 지연 | 여러 자산이 반제품 상태 | 한 자산씩 승인하고 회색 상자 fallback 유지 |
| 연출 범위 팽창 | 핵심 루프 완성 지연 | 환경·적·VFX 종류 증가 | 콘텐츠 예산과 세 환경 상태를 변경 상한으로 사용 |
| 재시작 상태 누수 | 반복 플레이와 검증 실패 | 두 번째 런에서 문·적·UI 상태 이상 | M1부터 Clean Restart 시나리오 유지 |
| Player 검증을 품질 승인으로 오해 | 조작감·가독성 문제 누락 | 자동 테스트만 통과하고 플레이가 불편 | 자동 검증과 수동 검수를 별도 게이트로 유지 |
| 지형만 생성되고 임무 Content가 없음 | Remix 진행 불가 | 중계기·코어·추출구 누락 | Build 전 결정적 Mission Planner와 구조 검증 실패 시 Seed 재시도 |
| 재현할 수 없는 랜덤 런 | 버그 분석과 회귀 검증 불가 | 실행마다 Seed·hash가 사라짐 | `RandomPerLoad` 대신 `RunSeed`와 Run Descriptor 저장 |
| NORA Grounding이 없거나 오래됨 | 허위 조작 안내·잘못된 다음 목표 | 체력 미확인, 완료 목표 반복 | V4 매 턴 Snapshot, 응답 시점 재검증, `CanExecute` 최종 권한 유지 |

## 9. 변경 관리 규칙

- 새 시스템을 추가하려면 기존 P0 항목 중 무엇을 대체하는지 먼저 기록한다.
- 콘텐츠 예산을 늘리는 변경은 M6 프로토타입 후보 이후로 미룬다.
- 임무 상태와 Content Key 변경은 대표 Blueprint/hash 및 검증 시나리오를 함께 갱신한다.
- 외부 패키지는 버전을 임의로 올리지 않고 별도 호환성 검증 뒤 갱신한다.
- LevelMaker 확장은 Runtime Core 한 패키지에서 동기화하며 Lab/Baking을 소비자 Player에 중복 설치하지 않는다.
- 난이도 전환은 공유 Recipe 자산을 수정하지 않고 불변 Tier 프리셋 또는 런타임 복사본으로 수행한다.
- 각 마일스톤은 해당 완료 게이트가 통과되기 전 다음 단계의 대규모 작업을 시작하지 않는다.
- 시각 자산 교체는 게임플레이 Prefab 계약을 유지하며, 회귀 테스트를 함께 실행한다.

## 10. 최종 사용자 승인 기록

M7-01~19와 선행 `M6-10`/`M6-11`의 구현 게이트는 닫혔다. 기존 실제 Backend 대화 검수는
임시 V3 `gameContext` 포크와 오래 실행된 서버가 공식 패키지의 최신 Grounding 경로를 사용하지 않아 실패했다.
공식 AI Character Kit `v0.4.0`의 V4 BackendContext, Character canon, Lore와 request-time observation으로
교체했다. M8-01~10의 구현·자동 검증도 닫혔고, 아래 제품 판단은 2026-09-04 사용자가 모두 PASS로 승인했다.

1. [x] 대표와 여러 Remix 배치에서 오버헤드 보조 시점 전환이 자연스럽고, 방향 표식이 해상도별로 충분히 읽힌다.
2. [x] 갱신된 `E:\Unity\AI_NPC\server` 또는 임베디드 `ReferenceBackend~`를 재시작하고
   `/v4/npc/respond`에 연결해 체력 저하, 중계기 0/2·2/2, 코어 회수 전후와 NORA의 정체 질문이
   매 턴의 현재 상태·세계관과 맞음을 확인했다. 성공 응답은 AI 생성 문장이었으며
   `OFFLINE 안전 응답`은 승인 근거로 사용하지 않았다.
3. [x] Tier 0→1→2를 실제 전투로 연속 플레이해 7~10분 목표, 적·레이저·전력 셀 증가와 최종 Tier 반복의 재미를 평가했다.
4. [x] 대표 Stage와 최소 3개 Remix seed를 1280×720/1920×1080에서 플레이했다. M8 벽·가장자리·바닥 장식이
   임무 대상과 투사체를 가리지 않고, 지나친 반복이나 클리핑 없이 정상/경보 조명에서 읽히며 순간 끊김이 없음을 승인했다.

이 항목들은 조작감·실제 AI grounding·난이도·환경 미감의 제품 판단이며 자동 검증과 별도로 승인됐다. 절차와 기대 결과는
[M7_COMPLETION.md](M7_COMPLETION.md), [M8_ENVIRONMENT_ART.md](M8_ENVIRONMENT_ART.md), H-05 이력은
[H05_EMERGENCY_GATE_RELOCATION.md](H05_EMERGENCY_GATE_RELOCATION.md)를 따른다.
