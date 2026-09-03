# Codex_Remix1

ECHO VAULT: 마지막 회수 — 3D 탑다운 마이크로 익스트랙션 액션 프로토타입.

- 개발 현황과 다음 작업: [ROADMAP.md](ROADMAP.md)
- 프로젝트 파일·코드·Content ID 규칙: [PROJECT_CONVENTIONS.md](PROJECT_CONVENTIONS.md)
- M2 대표 Stage 소비자 계약: [ECHO_VAULT_M2_INTEGRATION.md](ECHO_VAULT_M2_INTEGRATION.md)
- M3 NORA 오프라인 안정 모드 계약: [NORA_M3_OFFLINE_MODE.md](NORA_M3_OFFLINE_MODE.md)
- M3 잔여·입력 포커스 수정 및 M4 자산 완료 보고: [M3_M4_COMPLETION.md](M3_M4_COMPLETION.md)
- M4 제작 기준: [ART_DIRECTION.md](ArtSource/M4/ART_DIRECTION.md) · [portable 자산 안내](ArtSource/M4/Portable/README_KO.md)
- M5/M6 구현·검증 보고: [M5_M6_COMPLETION.md](M5_M6_COMPLETION.md) · [연출 자산 계약](M5_PRESENTATION_ASSETS.md)
- H-05 비상문 재배치·검증 및 시야 문제: [H05_EMERGENCY_GATE_RELOCATION.md](H05_EMERGENCY_GATE_RELOCATION.md)
- Windows 재배치 검수용 [RC2 ZIP](Distribution/M6/EchoVault_M6_Windows_RC2.zip) · [manifest](Distribution/M6/EchoVault_M6_Windows_RC2.manifest.json) · [실행 안내](Distribution/M6/README_KO.md)
- 남은 사람 검수: [M6_MANUAL_ACCEPTANCE.md](M6_MANUAL_ACCEPTANCE.md)

M5/M6 구현 이후 H-05 비상문 재배치를 반영했다. 최신 소비자 EditMode 33/33, PlayMode 37/37,
지정 skill의 Mono Windows Player 111/111 (`PLAYER_VERIFIED`). **M5-13과 M6 수동 승인은 아직 미완료**다.
M7 리믹스·선택형 Backend 확장은 이번 범위에 포함하지 않았다.

`M6-09`를 완료해 기존 맵·시드·나머지 15개 배치를 보존하고 비상문을 `(20,9)`, yaw 90°로 옮겼다.
닫힘/개방 최단 경로 차이는 6m에서 48m로 늘었다. LevelMaker Override 재Bake와 소비자 Import까지 반영했다.
다만 새 가로 통로에서 앞쪽 벽이 드론을 가리는 문제가 보여 **`M6-10` 시야 보완이 추가로 남아 있다**.
현재 RC2는 이 문제를 명시한 재배치 검수용 후보이며, 자동 통과가 시각·출시 승인을 뜻하지 않는다.

`Assets/Game/Scenes/M2_EchoVault.unity`를 재생하면 M4 시각과 M5 연출·UI·음향이 런타임 연결된다.
정적 자산 검수는 `Assets/Game/Scenes/M4_HeroAssetGallery.unity`를 사용한다.
독립 실행 후보는 ZIP을 E:에 풀고 `Start-EchoVault.cmd`로 시작한다. 로그·임시 파일은 E:에 기록한다.
