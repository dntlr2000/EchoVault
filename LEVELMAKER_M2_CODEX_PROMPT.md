# LevelMaker Codex 전달 프롬프트 — ECHO VAULT M2 대표 임무

아래 프롬프트 전체를 `E:\Unity\LevelMaker` 프로젝트에서 실행하는 Codex에 전달한다.

---

당신은 `E:\Unity\LevelMaker`에서 **ECHO VAULT의 M2 대표 임무 저작·Bake·배포 산출물**을 완성한다.
계획이나 사용법 설명만 남기지 말고, 실제 프로젝트 자산을 만들고 검증 가능한 상태까지 진행하라.

## 1. 시작 전에 확인할 것

1. 저장소 루트의 `AGENTS.md`를 먼저 끝까지 읽고 따른다.
2. 다음 문서를 끝까지 읽어 현재 R9.1 워크플로와 API를 확인한다.
   - `README.md`
   - `docs/ARCHITECTURE_KO.md`
   - `docs/USER_GUIDE_KO.md`
   - `docs/R9_1_UPM_GUIDE_KO.md`
   - `docs/R9_PACKAGE_GUIDE_KO.md`
3. `git status`, 현재 브랜치, HEAD, 패키지 버전과 Unity 버전을 확인한다. 현재까지 파악된 기준은
   Core UPM `0.12.0`, StableV2, Unity 6000.5 계열이지만 실제 파일을 진실의 원천으로 삼는다.
4. 저장소가 origin보다 앞서 있거나 작업 트리가 변경되어 있으면 그 상태를 보존한다. 임의로 pull,
   reset, checkout, clean, stash하지 않는다.
5. Codex가 작성하거나 수정하는 C# 메서드에는 메서드 기능을 설명하는 짧은 주석을 붙인다.
6. 검증·복제·로그·임시 산출물은 C 드라이브에 만들지 않는다. 검증 루트는
   `E:\CodexValidation`, 임시 루트 및 `TEMP`/`TMP`는 `E:\CodexTemp`를 사용한다.

## 2. 제품 문맥과 저장소 경계

소비자 게임은 `E:\Unity\Codex_Remix1`이며 M1 회색 상자 완주 루프가 구현되어 있다. 이 경로는
계약 확인을 위한 **읽기 전용 참고 자료**로만 사용하고 수정하지 않는다. 게임의 임무 상태 소유자는
`MissionDirector`이며 흐름은 다음과 같다.

```text
Briefing
→ ActivatingRelays
→ VaultUnlocked
→ CoreAcquired
→ AlarmEscape
→ FinalChoice
→ Completed
```

대표 진행 규칙은 다음과 같다.

- 입구에서 시작한다.
- 서로 다른 두 구역의 전력 중계기를 모두 활성화해야 중앙 금고가 열린다.
- 금고에서 에코 코어를 회수하면 같은 공간이 경보 탈출 상태로 바뀐다.
- 입구 쪽 추출 지점으로 복귀한 뒤 NORA 해방 또는 코어 폐기를 선택한다.
- LevelMaker는 공간 구조, Content Key, Stable ID와 Baked 결과를 소유한다.
- 소비자 게임은 이후 `DungeonStageBootstrap`/`DungeonContentBinder`로 게임 규칙을 연결한다.

이번 작업에서는 `Codex_Remix1`의 게임 스크립트를 LevelMaker에 복사하거나 의존시키지 않는다.
또한 소비자용 Binder나 MissionDirector 통합을 LevelMaker 저장소에 구현하지 않는다.

## 3. 이번 작업의 정확한 범위

LevelMaker 전체 Lab 프로젝트에서 대표 임무를 저작하고, 소비자 게임이 Core UPM을 별도로 설치한다는
전제의 **modular Baked Stage 배포물**을 만든다. Baking UPM만으로 Lab 저작 UI를 대체하려 하지 않는다.

가능하면 제품 전용 원본 자산을 `Assets/EchoVaultAuthoring` 아래에 격리한다. 저장소의 기존 폴더·명명
규칙이 다른 경우 그 규칙을 따르되, 기존 샘플과 제품 자산을 섞지 않는다. LevelMaker의 Core/Lab/Baking
소스는 이 제품 저작에 꼭 필요한 실제 결함이 확인되지 않는 한 수정하지 않는다.

대표 공간은 6~8개 방 규모로 다음 읽기 쉬운 흐름을 가져야 한다.

```text
[입구 엘리베이터 / 추출 지점]
               |
          [중앙 교차로]
             /     \
      [중계기 A] [중계기 B]
             \     /
          [중앙 금고]
               |
     [같은 공간을 되짚는 경보 복귀]
```

중계기 두 곳은 한 위치에서 동시에 처리할 수 없어야 하고, 코어는 두 중계기 이후에만 도달 가능한
금고 구역에 있어야 한다. 탈출은 별도 무작위 출구가 아니라 입구 방향으로 되돌아가는 구조가 읽혀야 한다.

## 4. Content Key 계약

키는 대소문자를 구분하는 고정 계약으로 취급한다. 최종 카탈로그의 누락 정책은 `Error`로 검증한다.
LevelMaker 안에서는 식별 가능한 회색 상자 Placeholder Prefab만 사용하고 게임 로직을 넣지 않는다.

| Content Key | Category | 대표 수량 | M1 소비자 연결 대상 |
|---|---|---:|---|
| `echo.gimmick.relay` | Gimmick | 정확히 2 | `RelayGimmick` |
| `echo.gimmick.vault_core` | Gimmick | 정확히 1 | `VaultCoreObjective` |
| `echo.gimmick.extraction` | Gimmick | 정확히 1 | `ExtractionZone` |
| `echo.gimmick.emergency_gate` | Gimmick | 1 | 이후 비상문 연결 |
| `echo.gimmick.laser_grid` | Gimmick | 2 이상 | `LaserGrid` |
| `echo.enemy.turret` | Enemy | 약 3 | `SecurityTurret` |
| `echo.enemy.patrol_orb` | Enemy | 약 2 | `PatrolOrb` |
| `echo.destructible.power_cell` | Destructible | 약 3 | `ExplosivePowerCell` |
| `echo.prop.data_cache` | Prop | 1 이상 | 선택 보상/소품 |

핵심 진행 대상인 두 중계기, 코어와 추출 지점은 결과물에서 수량과 위치가 명확히 검증되어야 한다.
StableV2가 방 태그를 자동 부여하지 않는 현재 계약에서는 `requiredRoomTags`에 핵심 진행 배치를 맡기지
말고, 선정한 Blueprint의 Stable ID를 기준으로 Override의 spawn 배치를 사용한다.

## 5. 필수 저작 순서

1. 위 키를 가진 전용 Content Catalog와 구별 가능한 Placeholder Prefab을 만든다.
2. 절차 생성 StageDefinition/Recipe에서 **StableV2와 `generatorVersion = 2`를 명시적으로 고정**한다.
3. 6~8개 방과 양 갈래 목표 동선을 만족할 때까지 여러 후보 시드를 생성한다. 각 후보의 seed,
   generator version, recipe/catalog/blueprint hash와 간단한 검수 사유를 기록한다.
4. 진행 구조가 가장 읽기 쉬운 후보 하나를 대표 시드로 선정한다. 무작위 재생성을 대표 임무의 런타임
   경로로 남기지 않는다.
5. 선정 결과를 `DungeonBlueprintAsset`으로 저장한다.
6. 저장한 Blueprint를 사용하는 `SavedBlueprint` StageDefinition을 별도로 만든다.
7. `DungeonStageOverrides`는 Content spawn 조정에만 사용한다. topology, 입구, 출구를 Override로
   이동시키려 하지 않는다. 두 릴레이는 서로 다른 분기 방, 코어는 금고 방, 추출은 입구/출구 계약에
   맞는 Stable ID에 배치한다.
8. 프로젝트 안에 영속적으로 저장된 Material Set을 사용해 Baked Prefab을 만든다. 임시 메모리 재질이나
   검증용 경로를 원본 자산이 참조하게 두지 않는다.
9. source blueprint, override, final blueprint가 모두 current인지 검증하고 source/override/final hash를
   기록한다.
10. 기존 배포 도구와 명명 규칙을 사용해 **modular Baked Stage package와 sidecar JSON**을 내보낸다.
    standalone 패키지로 Core를 중복 포함하지 않는다.

## 6. 필수 검증

다음 항목을 자동화 가능한 범위까지 실제로 실행하고, 실행하지 못한 검증은 통과했다고 쓰지 않는다.

- 동일한 seed, recipe, catalog 입력을 두 번 생성했을 때 blueprint hash와 Stable ID 집합이 동일하다.
- 저장한 `DungeonBlueprintAsset`과 SavedBlueprint StageDefinition이 같은 구조를 로드한다.
- 모든 바닥/방이 입구에서 도달 가능하며 핵심 목표 Stable ID가 유효한 방에 존재한다.
- 릴레이 2개, 코어 1개, 추출 1개가 정확히 존재하고 Stable ID가 중복되지 않는다.
- 모든 Override 대상 Stable ID가 해결되며 orphaned/ambiguous override가 없다.
- 모든 Content Key가 카탈로그에서 해결되고 Missing Key가 0이다.
- RuntimeBuild 결과와 Baked Prefab의 topology, Stable ID, Content Key 배치가 일치한다.
- Bake 후 source/override/final current 검사가 통과한다.
- modular package와 sidecar를 새 소비자 검증 프로젝트에서 열 수 있다.
- Unity C# 컴파일 오류, Missing Script, Missing Material과 분홍색 셰이더가 없다.
- 저장소에 관련 테스트가 있으면 실행하고, 필요한 회귀 테스트가 없으면 제품 자산을 검증하는 최소
  EditMode 테스트를 추가한다.

## 7. 완료 산출물

작업을 마칠 때 다음을 모두 남긴다.

- Content Catalog와 Placeholder Prefab 원본
- 후보 시드 검수 기록과 대표 시드 선정 근거
- 대표 `DungeonBlueprintAsset`
- SavedBlueprint StageDefinition
- `DungeonStageOverrides`
- 영속 Material Set
- 대표 Baked Prefab
- modular Baked Stage package와 sidecar JSON
- `stageId`, seed, `generatorVersion`, recipe/catalog/source/override/final hash 기록
- 각 핵심 Content Key의 Stable ID, room/floor 위치, 수량을 담은 handoff 표 또는 JSON
- 실제 실행한 검증 명령, 결과, 로그 경로

기본 stageId 후보는 `echo-vault-representative-v1`이다. LevelMaker validator의 형식 제약과 충돌하면
규칙에 맞는 가장 가까운 이름을 사용하고 변경 이유를 기록한다.

## 8. 완료 보고 형식

최종 답변은 다음 순서로 간결하게 보고한다.

1. 대표 Stage가 완성되었는지와 정확한 원본/배포 파일 경로
2. 선택한 seed, generator version, 핵심 hash
3. 핵심 Content Key별 Stable ID와 배치 요약
4. 통과한 검증과 테스트 수, 로그 경로
5. 소비자 `Codex_Remix1` Codex가 다음에 구현할 Binder handoff 계약
6. 남은 제한이나 수동 검수 항목

작업 도중 합리적인 기본값으로 진행할 수 있으면 멈춰 질문하지 않는다. 다만 출력 구조를 근본적으로
바꾸거나 기존 LevelMaker API를 수정해야만 하는 실제 차단 사유가 있으면, 증거와 최소 변경안을 먼저
명시한다.

---
