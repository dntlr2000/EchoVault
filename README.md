# Codex_Remix1

ECHO VAULT: 마지막 회수 — 3D 탑다운 마이크로 익스트랙션 액션 프로토타입.

- 개발 현황과 다음 작업: [ROADMAP.md](ROADMAP.md)
- 프로젝트 파일·코드·Content ID 규칙: [PROJECT_CONVENTIONS.md](PROJECT_CONVENTIONS.md)
- M2 대표 Stage 소비자 계약: [ECHO_VAULT_M2_INTEGRATION.md](ECHO_VAULT_M2_INTEGRATION.md)
- M3 NORA 오프라인 안정 모드 계약: [NORA_M3_OFFLINE_MODE.md](NORA_M3_OFFLINE_MODE.md)
- M3 잔여·입력 포커스 수정 및 M4 자산 완료 보고: [M3_M4_COMPLETION.md](M3_M4_COMPLETION.md)
- M4 제작 기준: [ART_DIRECTION.md](ArtSource/M4/ART_DIRECTION.md) · [portable 자산 안내](ArtSource/M4/Portable/README_KO.md)
- M5/M6 구현·검증 보고: [M5_M6_COMPLETION.md](M5_M6_COMPLETION.md) · [연출 자산 계약](M5_PRESENTATION_ASSETS.md)
- H-05 비상문 재배치 이력: [H05_EMERGENCY_GATE_RELOCATION.md](H05_EMERGENCY_GATE_RELOCATION.md)
- M7 Runtime Remix·상황 인식 NORA 완료 보고와 남은 사람 확인: [M7_COMPLETION.md](M7_COMPLETION.md)
- Windows 재배치 검수용 [RC2 ZIP](Distribution/M6/EchoVault_M6_Windows_RC2.zip) · [manifest](Distribution/M6/EchoVault_M6_Windows_RC2.manifest.json) · [실행 안내](Distribution/M6/README_KO.md)
- M6 사용자 승인 기록: [M6_MANUAL_ACCEPTANCE.md](M6_MANUAL_ACCEPTANCE.md)

M5/M6와 H-05 사용자 수동 검수 `H-01`~`H-07`을 완료했다. 이어서 `M6-10` 벽 가림과 `M6-11`
목표 안내를 보완하고 M7 Runtime Remix·상황 인식 NORA까지 구현했다. 최신 소비자 게임 검증은
EditMode 50/50, PlayMode 45/45이며, 지정 skill의 Mono 비개발 Windows Player는
32/32·PNG 3/3·오류 0·경고 0으로 `PLAYER_VERIFIED`다.

`M6-09`를 완료해 기존 맵·시드·나머지 15개 배치를 보존하고 비상문을 `(20,9)`, yaw 90°로 옮겼다.
닫힘/개방 최단 경로 차이는 6m에서 48m로 늘었다. LevelMaker Override 재Bake와 소비자 Import까지 반영했다.
대표 Baked Stage는 최신 버전 하나만 남겼다. 대표 완료 후에는 Core 0.13.0이 추가 Bake 없이 8/10/12방
Tier의 Remix Stage를 생성하며, 같은 Run Descriptor 재시작은 seed·hash·Stable ID를 재현한다.

구현 이후 남은 것은 카메라·방향 표식의 최종 육안 체감, 실제 Backend 연결 grounding 재검증, 여러 Remix 런의
난이도·재미 평가다. NORA는 공식 AI Character Kit `0.4.0`의 `BackendContext` 모드와 V4
`NpcContextCoordinator`/`NpcLoreProfile`/runtime provider를 사용한다. Backend는 갱신된
`E:\Unity\AI_NPC\server` 또는 동일 소스로 동기화된
`Packages/com.aicharacterkit.framework/ReferenceBackend~`를 재시작하고 `/v4/npc/respond`를 사용해야 한다.
성공한 V4 응답은 Backend AI가 새로 생성하며, 고정 Mock/로컬 문구는 명시적 Mock 모드나
Backend 실패가 표시된 OFFLINE 안전 응답에서만 사용한다.

`Assets/Game/Scenes/M2_EchoVault.unity`를 재생하면 M4 시각과 M5 연출·UI·음향이 런타임 연결된다.
정적 자산 검수는 `Assets/Game/Scenes/M4_HeroAssetGallery.unity`를 사용한다.
독립 실행 후보는 ZIP을 E:에 풀고 `Start-EchoVault.cmd`로 시작한다. 로그·임시 파일은 E:에 기록한다.
