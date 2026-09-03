# ECHO VAULT M5 — 연출 자산과 재생 계약

## 원본과 예산

- 원본 제작 코드: `Assets/Game/Editor/M5PresentationAssetBuilder.cs`
- Unity 음원: `Assets/Game/Art/M5/Audio` — **음악 2개 + 효과음 19개 = WAV 21개**
- 공유 URP 재질/입자 텍스처: `Assets/Game/Art/M5/Materials`
- 런타임 프로필: `Assets/Game/Resources/Presentation/M5/EchoVault_M5_Presentation.asset`
- 모든 음악·효과음은 이 프로젝트에서 작성한 결정적 합성 코드로 생성했다. 외부 음원·다운로드 샘플은 넣지 않았다.
- 부드러운 입자용 64×64 알파 텍스처도 코드로 생성했다. 기존 M4 모델·재질·Blender 원본은 수정하지 않았다.

음악은 44.1kHz/16bit PCM 원본, 20초 스테레오 두 레이어다. 탐사는 패드/아르페지오,
경보는 96BPM 리듬 레이어를 사용한다. Unity 음악 import는 Vorbis/Compressed In Memory,
짧은 효과음은 PCM/Decompress On Load다. 외부 생성 환경에서 만든 자산과 meta를 함께 보존한다.

효과음 신호는 Pulse, Impact, Dash, Scan, TurretWarning, TurretShot, PowerCellBurst,
RelayRestored, CoreAcquired, Extraction, PlayerHit, Repair, GateOpen, CacheRecovered,
UiConfirm, NoraMessage, Failure, ReleaseEnding, DestroyEnding이다. 통신 음향은 알림음이며 TTS가 아니다.

## 재생·상태 계약

`MissionFeedback`는 성공한 게임플레이 사건을 관찰용 신호로 전달한다. 임무 상태의 소유자는 계속
`MissionDirector`이며, 연출 완료를 기다려야만 진행하는 구조가 아니다.

- `MissionPresentationBootstrap`: 실행 중인 GameFlow에 Scene 소유 서비스 연결. 기존 Scene/Bake 파일은 변경하지 않는다.
- `MissionEnvironmentController`: 정상·중계기별 구역 복구·경보. 경보는 기존 비상문 잠금을 유지하며 필수 통로에 새 잠금을 만들지 않는다.
- `MissionVfxController`: 32슬롯 × 최대 64입자. LineRenderer/ParticleSystem을 재사용하며 Collider를 만들지 않는다.
- `MissionAudioController`: 동기화된 음악 2개 + 효과음 16채널. 경보 1.5초 교차 전환, 효과음 총 게인 한도, 공유 클립 사용.
- `TopDownCameraController`: 부드러운 추적과 사건별 짧은 오프셋. 최대 0.32m, 기본 설정은 훨씬 작으며 옵션 0으로 끌 수 있다.
- `MissionEndingDirector`: 해방/폐기 각 24초, 3구간 자막·도형·신호. 완료 상태는 즉시 확정하고 연출은 별도로 재생한다.
- `GameSessionController`: 시간/게임 음향/입력 일시정지, 파일 쓰기 없는 실행 단위 옵션, 15초 해상도 복원.
- `MissionUiLayout`: IMGUI HUD와 런타임 UI Toolkit 패널의 동일 화면 배율. NORA 직접 클릭 편집·초안 보존 규칙은 유지한다.
- `MissionObjectivePresenter`: 가까운 목표 또는 스캔으로 밝혀진 목표만 표시. 중계기/코어 상태 변경 때 즉시 갱신하며 NORA 탐색 권한을 대체하지 않는다.

포탑 예고선은 기존 Binder의 절대 start/endWidth에 연출 배율을 중복 적용하지 않도록 런타임 곡선을
정규화한다. 기존 Collider·피벗·Content Key·Stable ID·M1 Prefab은 바꾸지 않는다.

## 재생성

원본 프로젝트를 Unity 배치 검증으로 열지 않는다. `Assets`, `Packages`, `ProjectSettings`를
`E:/CodexValidation` 아래의 소유 사본에 복사하고 TEMP/TMP를 `E:/CodexTemp`로 지정한 뒤,
해당 사본에서 `CodexRemix1.Game.Editor.M5PresentationAssetBuilder.Build`를 실행한다.
Builder는 E: 검증 사본 밖에서는 실행을 거부한다. 생성된 M5 자산/meta를 검토한 뒤 함께 가져온다.
기존 Stage/Bake와 M4 자산을 다시 생성할 필요는 없다.

## 검증과 남은 승인

`E:/CodexValidation/EchoVaultM5M6_20260903/AUDIO_SOURCE_AUDIT.json`은 21개 WAV의 구조·길이·
샘플 피크·클리핑을 검사한 기록이다. 최대 원본 피크는 약 0.65이고 클리핑 샘플은 0이었다.
실제 Player의 AudioListener 출력·연출 풀 용량·사건별 반응도 별도 시나리오에서 확인한다.

이는 청취 승인이나 모든 전투 프레임의 시각 승인이 아니다. 실제 음악·효과음 균형, 전투 가독성,
카메라 체감과 두 엔딩의 서사 평가는 [M6 수동 체크리스트](M6_MANUAL_ACCEPTANCE.md)에 남긴다.
