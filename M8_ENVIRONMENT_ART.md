# ECHO VAULT M8 환경 아트 완료 보고

- 완료일: 2026-09-04
- 상태: **M8-01~10 구현·자동 검증 완료, M8-H01 사람 육안/체감 승인 대기**
- 재Bake 여부: **불필요** — 대표 Baked Stage와 Remix Blueprint 위에 시각 전용 장식을 런타임 적용

## 완료 결과

M4 영웅 자산의 시각 언어를 Stage 전체로 확장했다. 3m LevelMaker 셀에 맞춘 모듈 7종과
타일형 바닥·벽 표면을 추가했으며, 대표 Baked Stage와 매번 생성되는 Remix Stage 모두 같은
`EchoVaultEnvironmentArtProfile`과 결정적 배치기를 사용한다.

| 배치 계층 | 자산 | 용도 |
|---|---|---|
| 벽 | `WallServicePanel`, `WallLight`, `PipeRack` | 설비 밀도와 청록/황색 리듬 |
| 방 가장자리 | `ServiceConsole`, `SupplyRack` | 얕은 작업 설비와 실루엣 변화 |
| 바닥 인셋 | `FloorCircuit`, `FloorHazard` | 이동을 막지 않는 전력/안전 표식 |

대표 Stage에는 장식 72개, Renderer 354개가 생성되며 서명은 `8aedff66`이다. 장식은
`M8_EnvironmentDecoration` 아래에 모이고 Scene 재시작 때 기존 루트를 먼저 정리하므로 중복되지 않는다.
Remix는 seed와 구조에 따라 수량·위치가 달라지지만 같은 Blueprint에서는 같은 ID, Variant와 Transform을 재현한다.

## 제작 자산

- 원본/재생성: `ArtSource/M8/EnvironmentKit.blend`, `ArtSource/M8/build_environment_kit.py`
- portable 교환본: `ArtSource/M8/Portable/*.fbx`, `manifest.json`
- Blender 검수 렌더: `ArtSource/M8/Previews/M8_EnvironmentKit.png`
- Unity FBX/Variant: `Assets/Game/Art/M8/Models`, `Assets/Game/Art/M8/Prefabs`
- 표면 자산: `Assets/Game/Art/M8/Textures`의 256×256 Albedo/Normal 4장과 `Materials`의 2종
- Import 근거: `Assets/Game/Art/M8/unity-import-report.json`
- Unity 검수 Scene: `Assets/Game/Scenes/M8_EnvironmentGallery.unity`
- 런타임 프로필: `Assets/Game/Resources/Environment/M8/EchoVault_M8_Environment.asset`

Blender 재질별 결합으로 7개 원본 자산은 총 15,160 triangles, 32 mesh/renderers다. 최초 67개
Renderer 초안보다 호출 수를 줄이면서 각 재질과 실루엣은 유지했다. M8 바닥·벽은 Normal Map을 유지하되
단일 대형 Stage Renderer에 불필요한 고복잡도 `URP/Lit + Instancing` 대신 `URP/Simple Lit`을 사용한다.
프로젝트 기본 Graphics API에서도 셰이더 컴파일과 Player 빌드가 통과한다.

## 결정성·게임플레이 경계

`EchoVaultDecorationPlanner`는 Blueprint seed/hash, 환경 프로필 버전, 정렬된 셀 좌표와 방향만 입력으로 쓴다.
Unity 전역 난수, 프레임 시간 또는 오브젝트 탐색 순서에 의존하지 않는다.

- 대표 Blueprint, Baked Prefab과 final hash를 수정하지 않는다.
- 기존 Content Key와 16개 Stable ID를 수정하거나 장식에 복제하지 않는다.
- 입구와 출구 주변 2셀, 모든 gameplay spawn 주변 1셀을 예약한다.
- 입체 장식은 방 셀에만 배치하고 복도에는 놓지 않는다.
- 모든 M8 Variant는 Collider, 개별 Light와 gameplay 스크립트를 포함하지 않는다.
- Floor/Wall Renderer의 재질만 교체하며 기존 물리 Collider는 그대로 유지한다.

따라서 외형 밀도나 배치 확률을 프로필에서 조절하는 작업에는 LevelMaker 재생성·Bake·패키지 재Import가
필요 없다. 방 구조, 통로 또는 임무 Content 배치를 바꾸는 경우에만 기존 LevelMaker 계약에 따라 재Bake한다.

## 자동 검증

| 범위 | 결과 |
|---|---:|
| M8 자산·결정성·안전 여유 EditMode | 4/4 |
| 대표 Stage M8 적용 PlayMode | 1/1 |
| Remix 생성·Clean Restart M8 회귀 | 3/3 |
| 소비자 게임 전체 EditMode | 54/54 |
| 소비자 게임 전체 PlayMode | 49/49 |
| Windows64 Development Player | Mono, 프로젝트 기본 Graphics API, 오류 0, 경고 0 |
| Player 대표 임무 스모크 | 종료 0, `M8-ENV` PASS, `M2-SMOKE` PASS |

Player 빌드 크기는 181,043,244 bytes다. 대표 실행은 장식 72개/Renderer 354개/서명 `8aedff66`,
Stage 바인딩 16개, Enemy/Destructible 제거 기록 2개와 `Completed`를 확인했다. 대표 final hash는
`4878e1b4980801068957ee2a95813094a1fe59e7fa2f62609fc8605eb9ca2813`로 기존 계약과 같다.

최종 증거는 다음 E: 경로에 있다.

- `E:\CodexValidation\EchoVaultM8\Game_EditMode.xml`
- `E:\CodexValidation\EchoVaultM8\Game_PlayMode.xml`
- `E:\CodexValidation\EchoVaultM8\PlayerBuild_ProjectDefault.log`
- `E:\CodexValidation\EchoVaultM8\PlayerRun_ProjectDefault.log`
- `E:\CodexValidation\EchoVaultM8\PlayerScreenshots\M2_Normal.png`
- `E:\CodexValidation\EchoVaultM8\PlayerScreenshots\M2_Alarm.png`

검증 완료 뒤 재생성 가능한 Player 본체/데이터 172.85MiB와 중간 시도 4.90MiB를 제거했다.
최종 XML·로그·PNG 17개, 2.89MiB만 `E:\CodexValidation\EchoVaultM8`에 보존한다.

전체 패키지 EditMode를 무필터로 실행하면 240개 중 229개가 통과하고 11개가 실패한다. 이는 M8 또는
소비자 게임 회귀가 아니라, 임베디드 AI Character Kit의 `AI NPC Prototypes` 샘플 Scene을 먼저 Import해야
하는 공급자 샘플 테스트다. 소비자 게임 어셈블리를 독립 실행한 54개는 모두 통과했다.

## 사람만 확인할 항목 — M8-H01

자동 검증은 자산 존재, 크기, 결정성, 여유 공간과 런타임 계약을 확인하지만 최종 미감은 대신하지 않는다.

1. 대표 Stage와 서로 다른 최소 3개 Remix Run을 1280×720과 1920×1080에서 플레이한다.
2. 정상/경보 조명 모두에서 바닥 타일, 벽 설비와 영웅 Content가 서로 구분되는지 확인한다.
3. 장식이 드론, 적, 투사체, 중계기·코어·추출구, 비상문과 목표 방향 표식을 가리지 않는지 확인한다.
4. 같은 모듈의 반복이 눈에 거슬리거나 벽/바닥 밖으로 클리핑되는 seed를 기록한다.
5. 대표 및 Tier 2에서 장식 생성 직후와 전투 중 눈에 띄는 순간 끊김이나 프레임 저하가 없는지 확인한다.

이 다섯 항목을 통과하면 `M8-H01`을 완료 처리한다. 배치 밀도·가중치 보정은 프로필 변경만으로 가능하며
구조나 Content 위치를 바꾸지 않는 한 Stage 재Bake는 필요하지 않다.
