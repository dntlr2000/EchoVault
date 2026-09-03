# ECHO VAULT — M3 잔여·채팅 포커스·M4 완료 보고

- 기준일: 2026-09-03
- 완료 범위: M3-12·13·14, M4 영웅 자산 6세트/7모델, 관련 M1~M3 회귀, M6-08 배치 입력 원인 해결
- 판정: EditMode **23/23**, PlayMode **27/27**, Windows64 Mono **60/60 · PLAYER_VERIFIED**
- 다음 단계: M5 조명·VFX·음향·UI 폴리시. M6 수동 품질 승인과 M7 확장은 미완료다.

## 1. 사용자에게 달라진 동작

### 채팅 입력

패널이 보이는 것과 편집 상태를 분리했다. 입력창을 직접 클릭할 때만 편집을 시작한다.
WASD·방향키·Space·Enter·Tab, 응답 완료, 패널 재열기나 UI 문서 재생성으로 편집 상태에 재진입하지 않는다.
입력 중에는 이동·사격·단축키가 게임에 전달되지 않는다. Escape·창 밖 클릭·전송·패널 닫기는
초안을 보존하며 편집을 종료하고, 해제된 그 프레임의 입력이 사격·일시정지 등으로 중복 실행되지 않게 한다.

`NoraPresentationDriver`는 TextField 내부의 정상 포커스 위임·테마·IME 의존성을 유지한다.
`NoraUiInputBridge`는 기존 EventSystem이 없을 때만 기존 UI 포인터 Action을 참조하는 EventSystem을 소유한다.
공용 Input Actions와 Scene의 Backend 설정을 바꾸지 않았으며, 응답 대기 중 편집·최신 대화 한 건 표시도 유지한다.

### 비상문

기존 `(32,20)` 배치와 `override:v1:echo-vault-emergency-gate`를 그대로 사용한다.
닫힌 solid Panel은 실제 드론 이동과 대시를 막는다. NORA의 기존 단계·8m 거리·1회 제한을 통과해야 열린다.
고정 문틀과 Stable 루트는 움직이지 않고 Panel만 위로 2.9m 이동한다.
자식 `ShutterVisual`은 높이가 1 → 0.025배로 접혀 상단 하우징 안에 수납되며 Collider 크기는 축소하지 않는다.
양쪽 면과 상단의 신호가 잠금 황색에서 개방 녹색으로 바뀐다.

문은 필수 진행 장벽이 아니라 작은 선택 단축이다. 바닥 그래프의 코어→추출 최단 거리는 개방 73셀/219m,
차단 75셀/225m로 **이득은 2셀/6m**다. 별도로 시설·적 Collider와 드론 반경을 포함한 우회 경로는
NORA를 제거한 상태에서 **80셀/240m를 실제 CharacterController로 이동**해 추출 Trigger까지 도달했다.
이 검사는 시작 위치만 지정하고 경로 중간에는 Teleport하지 않는다. 전투 AI는 동선 검증 중 격리했으므로
7~10분 전투 완주나 단축의 체감 가치까지 승인한 것은 아니다.

## 2. M4 제작·전달 자산

| 세트 | 역할·실루엣 | Unity 연결 |
|---|---|---|
| EchoCore | 결정·교차 링·고정 받침 | `CoreRotor`만 회전/회수 시 숨김 |
| PlayerDrone | 흰 쐐기 동체·4개 덕트 팬 | 기존 hover `Visual`, 전방 `Muzzle`, 기존 CharacterController |
| PowerRelay | 두 갈래 마스트·3단 전력 코일 | 기존 Relay 상태, 활성 녹색·스캔 종료 후 복원 |
| SecurityTurret | 고정 베이스·독립 상부 포신 | `Head` 조준 피벗, 기존 피해·제거 계약 |
| EmergencyGate | 고정 문틀·양면 신호·수납 셔터 | solid `Panel`, Collider 없는 `ShutterVisual` |
| DataCache / PowerCell | 낮은 3슬롯 캐시 / 수직 압력 셀 | 기존 상호작용·선택 회수 / 사격·폭발·Stable 제거 기록 |

Blender `5.0.1`에서 자체 제작했다. 총 **53,972 triangles**, 이름 있는 PBR 슬롯 11개이며 제3자 모델·텍스처를
다운로드하지 않았다. 단위 meter, Unity Y-up/+Z-forward, 루트 회전 0·배율 1을 확인했다.
표준 FBX를 유지하고 `M4HeroModelPostprocessor`가 해당 경로의 정적 메시만 월드 형상을 보존하며 축·배율을 정규화한다.
Blender 실행이나 `.blend` 직접 import는 소비자에 필요하지 않다.

- 제작 기준: [ART_DIRECTION.md](ArtSource/M4/ART_DIRECTION.md)
- 원본: [HeroAssets.blend](ArtSource/M4/HeroAssets.blend), [재현 스크립트](ArtSource/M4/build_hero_assets.py)
- portable 계약·모델별 치수: [README_KO.md](ArtSource/M4/Portable/README_KO.md)
- Unity import 측정: [unity-import-report.json](Assets/Game/Art/M4/unity-import-report.json)
- 정적 갤러리: [M4_HeroAssetGallery.unity](Assets/Game/Scenes/M4_HeroAssetGallery.unity)
- 전달: [EchoVault_M4_HeroAssets_v1.1.zip](Distribution/M4/EchoVault_M4_HeroAssets_v1.1.zip), [SHA-256 sidecar](Distribution/M4/EchoVault_M4_HeroAssets_v1.1.zip.json)

v1.1 ZIP: **1,204,352 bytes**, 71개 항목.
SHA-256: `0448d34980408530bb46dd025a5c4b04acafadb4d310d0d129109047cae629ae`.
이전 v1 전달본은 이력으로 보존하며 신규 전달에는 v1.1을 사용한다.

## 3. 기존 프로젝트와의 호환성

- M2 seed `1124437154`, Stage ID, 41×40/10방/446셀, source·override·final hash와 16개 미션 배치를 유지했다.
- `Assets/EchoVaultAuthoring`, 기존 M1 Prefab, M1/M2 Scene, `EchoVaultStageContract`, NORA 프로파일,
  `InputSystem_Actions.inputactions`, `Packages/manifest.json`·lock은 이번 작업의 보호 대상이다.
- LevelMaker/Core/Bake API와 기존 파일·타입·Content Key·Stable ID 이름을 바꾸지 않았다.
- `DungeonContentBinder`/`DungeonStageBootstrap`이 기존 객체 아래에 M4 Model Prefab Variant를 연결한다.
  미션 객체 11개와 플레이어, 총 12개 시각 인스턴스를 교체하며 전체 18개 ID는 그대로다.
- 원본 회색 상자 자산은 삭제하지 않는다. M1은 기존 시각·문 동작으로 회귀 검증했다.
- 신규 Collider는 시각 피벗과 분리하며 상호작용/피해 Ray가 기존 부모 컴포넌트로 연결되는지 검사했다.
- `HeroVisualController`는 공유 `.mat`을 변경하지 않고 MaterialPropertyBlock으로 상태를 표현한다.
- Runtime asmdef에 이미 설치된 `Unity.ugui` 참조만 추가했으며 외부 패키지 버전을 변경하지 않았다.
- 기존 작업 상태를 커밋·리셋하지 않았다. 시작 시 274개 파일의 SHA-256과 rollback 자료를 보존했다.

M4 시각은 **M2 Scene을 Play할 때 연결**된다. 원본 Baked Prefab의 정적 Scene View는 기존 외형을 유지한다.
정적 모델 확인은 M4 갤러리를 사용한다. 이번 변경을 적용하기 위해 LevelMaker에서 맵을 다시 Bake할 필요는 없다.

## 4. 최종 검증 증거

검증 루트: `E:/CodexValidation/EchoVaultM3M4_20260903`.
원본 프로젝트에는 Unity를 실행하지 않고 E: 외부 사본에서만 검증했다. TEMP/TMP는 `E:/CodexTemp`를 사용했다.

| 검증 | 결과 | 원본 증거 |
|---|---|---|
| EditMode | 23/23, 실패·skip 0 | [Edit_05/Tests.xml](E:/CodexValidation/EchoVaultM3M4_20260903/Edit_05/Tests.xml) |
| PlayMode | 27/27, 실패·skip 0 | [Play_10/Tests.xml](E:/CodexValidation/EchoVaultM3M4_20260903/Play_10/Tests.xml) |
| Player | 60/60, `PLAYER_VERIFIED` | [result.json](E:/CodexValidation/EchoVaultM3M4_20260903/player/s-46d6db13877b41cd9929e9079f7c54de/result.json) |
| Player 시나리오 | PASSED, 3 Scene, 17 PNG | [scenario-result.json](E:/CodexValidation/EchoVaultM3M4_20260903/player/s-46d6db13877b41cd9929e9079f7c54de/scenario-result.json) |
| Windows64 빌드 | Mono, 오류 0·경고 0 | [build-report.json](E:/CodexValidation/EchoVaultM3M4_20260903/player/s-46d6db13877b41cd9929e9079f7c54de/build-report.json) |
| 제작 화면 검수 | Blender 14장 + 실제 Player 17장 | [VISUAL_QA.md](E:/CodexValidation/EchoVaultM3M4_20260903/VISUAL_QA.md), [파일 해시](E:/CodexValidation/EchoVaultM3M4_20260903/VISUAL_QA_FILES.json) |
| 문서·diff·배포·보호 파일 | 최종 감사 통과 | [DELIVERY_AUDIT.json](E:/CodexValidation/EchoVaultM3M4_20260903/DELIVERY_AUDIT.json), [DIFF_CHECK.txt](E:/CodexValidation/EchoVaultM3M4_20260903/DIFF_CHECK.txt) |
| 임시 용량 정리 | 6개 소유 경로, 약 6.00 GiB | [CLEANUP_REPORT.json](E:/CodexValidation/EchoVaultM3M4_20260903/CLEANUP_REPORT.json) |

Player 판정은 지정된 `unity-player-verification` **0.4.0**의 `INSTRUMENTED_STANDALONE` 원본 JSON이다.
Unity `6000.5.3f1`, Windows64, Mono, skill이 고정한 **비개발 BuildOptions.None**을 사용했다.
검증기 실행 전후의 원본 프로젝트와 Git metadata integrity는 모두 `UNCHANGED`; 최종 blockers/failures는 0이다.
Doctor의 기존 Git 패키지 참조 경고 1개는 그대로 남아 있으며, 빌드 오류·경고 0과 별개의 정적 감사 경고다.

핵심 검사: 고정 Stage/ID·이전 RunState 거부, 실제 입력 이동·직접 클릭 포커스·확정 한글, 전송 대기/취소/
문서 재생성, 세 NORA 행동의 허용·거부·횟수, 모델·셰이더·피벗·Collider, 실제 사격·상호작용,
중계기 발광/스캔 복귀, 문 이동·대시 차단/수납/개방 통과, 두 엔딩·재시작, NORA 없는 실제 우회 추출, M1 회귀다.

확정 한글 문자 이벤트 검사는 실제 클릭 후 Player 내부 가상 입력으로 수행했다. OS SendInput, 창 포커스 강제,
네트워크 요청과 임의 반사 호출은 사용하지 않았다. OS IME 조합은 이 검사로 대체하지 않는다.

과거 실패 XML/JSON과 Player_03의 59/59 판정은 원본 그대로 보존했다. v1 화면 검수에서 문 뒷면이 어둡고
열린 문짝이 플레이어를 가리는 문제를 발견해 v1.1의 양면 신호·수납 셔터로 고친 뒤 최종 60개 검사를 다시 실행했다.
배치 UI 실패는 테스트 전용 입력 정책 복원과 포인터 브리지로 해결했고 skip으로 숨기지 않았다.

보호 대상 143개 파일의 SHA-256이 작업 시작 기준선과 동일하다. 추가·수정 C#에서 검출한 메서드 216개의
설명 주석, 문서 링크, 신규 자산 `.meta`, portable/Unity FBX 해시와 ZIP 71개 항목을 감사했다.
`git diff --check` 종료 코드 0, trailing whitespace 0이다. 기존 Git의 LF→CRLF 안내는 기록했지만
이를 없애기 위해 소스 줄바꿈이나 사용자 Git 설정을 변경하지 않았다.

검증 사본 3개, Player 빌드 2개, 전용 UPM 캐시를 정리했다. 삭제한 파일 크기 합계는
**6,444,719,677 bytes (약 6.00 GiB)**다. 원본 소스·Blender/FBX·전달 ZIP·rollback·시나리오·로그·JSON/XML·캡처는
보존했다. 삭제한 임시 사본과 실행 파일은 휴지통 복원 대상이 아니며 보존된 원본과 스크립트로 재생성할 수 있다.
Player JSON에 기록된 당시 임시 `p`/`build` 경로는 삭제되었지만 원본 판정 파일은 수정하지 않았다.

## 5. 확인 방법과 남은 승인

1. `M2_EchoVault.unity`에서 Play하고 `T`로 통신을 연다. 입력창을 누르지 않은 상태에서는 계속 드론 조작이 가능해야 한다.
2. 입력창을 직접 눌러 한글을 입력하고 Escape 또는 창 밖 클릭으로 편집을 끝낸다. 초안이 남고 이동키만으로 다시 편집되지 않아야 한다.
3. 경보 전 닫힌 비상문에 접근해 차단을 확인한다. 경보 중 8m 이내에서 `비상문 우회`를 요청하면
   셔터가 접히고 통행 가능해야 한다. NORA 없이도 다른 길로 추출구에 도달할 수 있다.
4. 아트만 확인할 때는 `M4_HeroAssetGallery.unity`와 Blender studio/topdown 렌더를 사용한다.

이번 Visual QA는 제작자 검수이며 사용자의 최종 미적 승인을 뜻하지 않는다. 다음은 남은 작업이다.

- M5: 환경·VFX·음향·카메라·완성형 UI/옵션·엔딩 연출.
- M6: 실제 한국어 IME 조합·창 포커스 복귀, 전투 포함 7~10분 완주·충돌 체감·문 단축 효용·성능·신규 사용자 검수.
- M7: 새 10방 설정의 리믹스 두 개와 선택형 Backend 의미 분류/생성형 응답 연결.

로드맵의 M3/M4 완료와 M6-08 해결을 반영했고, 나머지 M5~M7은 완료로 표시하지 않았다.
검증 사본·빌드·작업 전용 캐시의 정리를 완료했고 결과 JSON/XML·로그·시나리오·캡처·rollback과 제작·전달 원본은 보존했다.
