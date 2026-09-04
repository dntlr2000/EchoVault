# NORA M3 오프라인 안정 모드 계약

## 목적

NORA는 네트워크나 AI 백엔드가 없어도 임무 단계를 설명하고 세 가지 제한 행동을 요청할 수 있다.
대화 결과는 권한이 아니며, 실제 행동 허용 여부는 항상 소비자 게임 코드가 다시 판정한다.

## 구성

- Character Profile: `Assets/Game/Content/Nora/NoraCharacterProfile.asset`
- Action Profile: `Assets/Game/Content/Nora/NoraActionProfile.asset`
- 단계 컨텍스트: `Assets/Game/Content/Nora/NoraMissionContextProfile.asset`
- V4 세계관 Lore: `Assets/Game/Content/Nora/NoraLoreProfile.asset`
- Scene 루트: `M3_NORA_OfflineSafe` in `Assets/Game/Scenes/M2_EchoVault.unity`
- 기본 대화 모드: AI Character Kit `NpcConversationBehaviour`의 `BackendContext` V4
- 요청 시점 상태: `NoraRuntimeContextProvider` → `NpcContextCoordinator`
- 표시/UI: `NoraPresentationDriver`; `T`로 패널을 열고 닫으며 최신 대화 한 건, 자유 입력과 빠른 명령을 제공한다.

명시적으로 선택한 Mock은 Action Profile의 예시 문구를 정규화 후 정확히 일치시킨다. 한 대화 턴에는
`NpcActionCoordinator`가 우선순위와 선언 순서에 따라 최대 한 행동만 전달한다.
기본 BackendContext가 연결되지 않거나 실패하면 실패 상태를 표시하고 현재 스냅샷 기반 OFFLINE 안전 응답으로
복귀하므로 네트워크가 없어도 임무 진행은 잠기지 않는다.

## 대화 UI와 Backend 교체 계약

- 자유 입력은 `Enter` 또는 `전송`으로 제출한다. 입력 컨트롤은 Unity UI Toolkit의 실제 런타임
  `TextField`이며, 프로젝트의 `Input System only` 설정을 유지한 채 운영체제 한글 IME 편집 컨텍스트를 사용한다.
- `Resources/Nora/NoraRuntimePanelSettings`를 실행 중 복제해서 사용한다. 설정 자산은
  `NoraRuntimeTheme.tss`의 Unity 기본 테마와 Player용 ICU·텍스트 셰이더 의존성을 포함한다.
  `PanelSettings`를 빈 런타임 객체로만 생성하면 Player의 문자 렌더링 데이터가 빠지므로 대체하지 않는다.
- 패널 배경은 입력창보다 뒤에 있는 UI Toolkit 요소가 그린다. IMGUI는 안내문과 빠른 명령만 그리며
  입력창을 불투명 배경으로 덮지 않는다. `UIDocument` 재활성화로 visual tree가 바뀌면 초안을 보존해 다시 연결한다.
- 응답 대기 중에도 입력창은 편집 가능하며 전송과 빠른 명령만 잠근다. 오류·취소가 나도 초안은 유지한다.
- 과거 대화 목록과 스크롤은 보관하지 않고 가장 최근 사용자 입력 또는 NORA/시스템 응답 한 건만 표시한다.
- 자유 문장은 `NpcConversationBehaviour.SubmitAsync`를 사용한다. BackendContext V4에는 Character canon,
  Lore와 요청 시점 observation, Action Trigger가 함께 전달된다. Trigger 설명은 사용자 의도만 분류하게 하며,
  현재 단계·거리·횟수를 추론하거나 승인하지 않는다.
- 세 빠른 명령 버튼은 신뢰된 UI 매크로이므로 Backend의 자연어 분류를 거치지 않고 저작된 Trigger ID를
  `NpcActionCoordinator`에 직접 전달한다. Mock/Backend 가용 여부와 무관하게 소비자 `CanExecute`가 단계,
  거리, 대상 상태와 사용 횟수를 똑같이 최종 승인하므로 UI 자체에는 행동 권한이 없다.
- `Mock`과 Backend 실패 시 OFFLINE 안전 응답은 제한된 결정적 문구만 제공한다. 자연어 의미 기반 행동 선택과
  생성형 응답은 M7의 `BackendContext` V4 범위이며, 성공한 Backend 응답에 로컬/Mock 문구를 섞지 않는다.
- 패널 표시와 편집 포커스는 별개다. 입력창을 직접 클릭해야 편집을 시작하며 WASD·방향키·Space·Enter·Tab,
  응답 완료, 패널 열기와 `UIDocument` 재생성만으로 자동 진입하지 않는다.
- 입력창에 포커스가 있는 동안 이동·사격·단축키 입력을 드론에 전달하지 않는다. `Escape`, 창 밖 클릭,
  전송 또는 패널 닫기는 초안을 보존하며 편집을 해제한다. 해제 프레임의 키·마우스 입력은 게임 동작으로 재사용하지 않는다.
- NORA 패널 클릭이 드론 사격으로 관통하지 않는다. `NoraUiInputBridge`는 기존 EventSystem이 없을 때만
  기존 UI 포인터 Action을 연결한 EventSystem을 소유하며 navigation/submit/cancel 전달은 끈다.
  TextField 내부 편집 요소의 포커스 위임은 유지해 클릭·한글 입력을 비활성화하지 않는다.

## 제한 행동

| Action ID | 빠른 명령 | 최종 허용 조건 | 임무당 제한 |
|---|---|---|---:|
| `reveal_nearest_relay` | `다음 중계기 표시` | `ActivatingRelays`, 준비된 대표 Stage, 120m 이내 미완료 중계기 | 3회 |
| `open_emergency_gate` | `비상문 열기` | `AlarmEscape`, 계약 Stable ID의 닫힌 비상문, 플레이어 거리 8m 이내 | 1회 |
| `emergency_repair` | `긴급 수리` | 진행 중인 침투/탈출, 생존한 플레이어, 실제 체력 손상 | 1회 |

모든 Handler는 실행 직전에 조건을 다시 확인한다. 거부, 동시 중복, 알 수 없는 요청은
미션 단계와 대상 상태를 바꾸지 않는다. Scene 재시작은 새 Handler 인스턴스를 만들므로 문 우회와
긴급 수리 사용 횟수도 새 임무 기준으로 초기화된다.

## M2 콘텐츠 연결

- 기존 Content Key와 Stable ID 문자열은 변경하지 않았다.
- `echo.gimmick.emergency_gate`는 일반 금고문의 자동 개방과 분리된 비상문 모드로 바인딩한다.
- 우회 대상은 `override:v1:echo-vault-emergency-gate` 하나로 고정한다.
- M2 seed `1124437154`의 비상문은 H-05 재배치 후 `(20,9)`, yaw `90°`다. 원본 Blueprint와 기존 ID를 보존한 재Bake에 소비자 M4 Variant의
  고정 문틀·solid Panel·수납형 `ShutterVisual`을 연결했다. 닫힌 문은 이동·대시를 막으며 열린 문은 실제 입력으로 통과한다.
- 문을 사용하지 않는 대체 경로가 있다. 현재 그래프 최단 거리 차이는 16셀/48m이며, 실제 Collider를 포함한
  하단 우회 경로는 NORA 없이 88셀/264m를 이동해 추출 Trigger까지 도달했다. 전투 난이도 평가는 별도다.
- 새 가로 통로의 앞쪽 벽이 드론을 가리는 문제가 있어 M6-10 시야 보완과 H-05 사람 승인은 남아 있다.
  배치와 검증 근거는 [H05_EMERGENCY_GATE_RELOCATION.md](H05_EMERGENCY_GATE_RELOCATION.md)를 따른다.
- `echo.prop.data_cache`는 `override:v1:echo-vault-data-cache`를 보존하며, 선택적으로 한 번 회수해
  NORA 안내를 표시한다. 회수는 `MissionDirector` 단계를 진행시키지 않는다.

## 안전 경로

`M3_NORA_OfflineSafe` GameObject와 AI Character Kit 런타임 컴포넌트를 제거해도 기존
`MissionDirector`, `DungeonContentBinder`, Relay/Core/Extraction API만으로 대표 임무를 완주할 수 있다.
대화 오류와 취소는 패널 상태만 갱신하고 미션 상태를 잠그지 않는다. 텍스트 입력 포커스가 해제되면
플레이어 조작도 즉시 복구된다.

## 자동 검증

- 최신 H-05 소비자 회귀 (2026-09-04): EditMode `33/33`, PlayMode `37/37`, Mono Standalone `111/111`,
  `PLAYER_VERIFIED`. NORA 단계·8m 거리·1회 권한, 실제 양방향 문 통행과 무명령 하단 우회를 포함한다.
  기존 UI/Backend 설정·Handler 런타임 코드는 변경하지 않았다. 아래 날짜별 결과는 과거 이력이다.

- EditMode: 프로파일 필수값, Action ID/문구/우선순위, 단계별 컨텍스트, M2 바인딩을 검사한다.
- 입력 설정 회귀: 기본 테마·ICU 참조·Resources 포함과 UI의 필수 마우스 Action을 검사한다.
- PlayMode: 허용·거부·중복·잘못된 단계, Backend 컴포넌트 비활성 상태의 빠른 명령, 비상문 거리/1회 제한,
  수리 필요/1회 제한/재시작, 실제 런타임 `TextField`의 한글 보존, 자유 문장의 `NoMatch`·무부작용,
  data cache 멱등성, 대화 오류 복구, NORA 제거 후 완주를 검사한다.
- 2026-09-03 이전 Backend/IME 회귀: EditMode `11/11`, PlayMode `16/16`; 로컬 V3 Backend에
  `중계기 위치 표시해 줘`를 제출했을 때 `request_reveal_nearest_relay`가 반환됐다.
- 2026-09-03 입력 비활성 회귀: EditMode `12/12`; `TEST_PLAYER` / Windows64 / Mono `19/19`, `PLAYER_VERIFIED`.
  실제 Input System 가상 마우스 클릭→편집 포커스→확정 한글 문자 이벤트, 응답 중 편집,
  오류·취소 복구, 패널 닫기와 `UIDocument` 재활성화를 포함한다. 필드 값을 직접 대입하는 검사만으로 통과 처리하지 않는다.
- Player 화면 `nora-input-clicked.png`에서 밝은 입력창, `한글 입력 테스트`와 커서를 별도로 육안 확인했다.
  이 캡처 검수는 도구의 JSON 판정을 변경하지 않는다. NUnit의 보고 assertion 계수는 `0`이며 테스트 케이스는 `19/19` 통과다.
- 당시 Player 증거: `E:\CodexValidation\NoraInputRecovery_20260903\s-e90e23d1c7674805a8619b85db4c3539\result.json`.
- Windows 운영체제 IME의 실제 조합 키 입력은 자동 문자열 주입으로 대체하지 않고 Editor/Game View에서 수동 확인한다.
- 최신 Player 최종 판정은 `unity-player-verification`의 `INSTRUMENTED_STANDALONE`, Mono backend 원본 JSON을 사용한다.
- 검증 후 증거 JSON·XML·로그·receipt는 보존하고 외부 복제 프로젝트 `p`와 Player `build`는 제거한다.

### 검증 도구의 출력 경로 주의

현재 사용한 pipeline `0.4.0`의 `TEST_PLAYER`는 지정된 E: 증거 외에 기본 Player 로그와
Performance Testing의 중복 XML을 C: 사용자 폴더에도 생성했다. 이번 두 실행의 로그는 실행 경로와
SHA-256을 확인해 E:의 `native-player-logs`에 보존하고 C: 중복본 3개를 제거했다.
후속 Player 검증은 이 도구가 native Player `-logFile`과 부가 `-perfTestResults`를 E:로
지정할 수 있도록 수정되기 전에는 같은 경로로 재실행하지 않는다. 도구의 봉인된 인자 계약을 우회하거나
프로젝트의 패키지를 임의로 제거하지 않는다. 별도 Editor 검사에는 `-perfTestResults`도 E:로 명시한다.

### 새 M2 재통합 검증 (2026-09-03)

- seed `1124437154`, final hash `1b4e8c99951d0f1014d8f88549d583cb6fc6dc34a68d04adae36ddc3ad9862c9`로 소비자 계약을 갱신했다.
- 소비자 EditMode `15/15`, M2 PlayMode `5/5`. 전체 Editor PlayMode는 `17/20`이며 실제 가상 마우스
  클릭에 의한 포커스가 필요한 3개 회귀가 실패했다. 실패 증거는 보존했고 skip/성공으로 바꾸지 않았다.
- 테스트 전용 Editor 입력 설정 변경은 효과가 없어 원복했다. 실제 M3 스크립트·UI 자산과 Scene의 Backend 설정은 보존했다.
- 지정 skill의 `INSTRUMENTED_STANDALONE` / Mono는 Player에 E: `-logFile`을 전달하므로 이 모드로 검증했다.
  skill의 고정 계약에 따라 비개발 `BuildOptions.None`으로 빌드했으며, `TEST_PLAYER`의 C: 출력 제한은 여전히 유효하다.
- 최종 `PLAYER_VERIFIED`, assertion `31/31`. 그중 확정 한글 입력·대기 중 편집·문서 재연결 3개를 실제 Player에서 통과했다.
  두 엔딩·재시작·NORA 제거 후 진행은 공개 API/Teleport 기반이며, 전체 동선 이동과 OS IME 조합은 별도 수동 검사다.
- 증거: `E:\CodexValidation\M2Reimport1124437154_20260903\player\s-f84ed6ef2bef492f9b9b5a8d222fbdd6\result.json`.
- 위 재통합 당시에는 배치 Editor 원인 분리와 비상문 실물 구현이 남아 있었다. 아래 M3/M4 후속 검증에서 해결했다.

### M3 잔여·M4 및 직접 클릭 포커스 검증 (2026-09-03)

- EditMode `23/23`, 전체 PlayMode `27/27`, skip `0`. 기존 3개 UI 실패와 새 포커스·물리·자산 회귀가 모두 통과했다.
- 배치 Editor의 가상 입력은 실제 장치 이벤트 처리와 UI 포인터 전달을 별도로 준비해야 했다.
  `EditorInputTestScope`가 테스트 동안만 Game View·백그라운드 입력 정책을 격리하고 원복하며,
  가상 이벤트를 처리한 뒤 실제 TextField 포커스·타이핑·게임 이동을 검사한다. 테스트를 skip하거나 UI 값을 대입해 대체하지 않았다.
- `NoraUiInputBridge`는 포인터 전달을 보장하면서 이동키의 UI 탐색을 분리한다. Runtime asmdef는
  이미 설치된 `Unity.ugui`만 참조하며 패키지 버전·Input Actions·Scene의 Backend 설정은 바꾸지 않았다.
- Mono `INSTRUMENTED_STANDALONE`: `60/60`, `PLAYER_VERIFIED`, 비개발 `BuildOptions.None`, 빌드 오류·경고 `0`.
- 실제 클릭→확정 한글, 입력 중 조작 억제, 이동키·Tab의 무단 재포커스 방지, 응답 대기 중 편집,
  초안 보존·문서 재생성, 빠른 명령 권한과 NORA 제거 후 실제 우회 추출까지 포함한다.
- Player 원본 증거: `E:\CodexValidation\EchoVaultM3M4_20260903\player\s-46d6db13877b41cd9929e9079f7c54de\result.json`.
- 화면 17장과 Blender 14장의 검수는 Player 판정과 분리해 기록했다. 실제 OS IME 조합, 외부 Backend 재연결,
  7~10분 전투 완주를 자동 완료했다고 주장하지 않는다. 상세는 [M3_M4_COMPLETION.md](M3_M4_COMPLETION.md)를 참고한다.
