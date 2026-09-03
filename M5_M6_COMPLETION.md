# ECHO VAULT M5·M6 완료 보고 — 수동 승인 대기

기준일: 2026-09-03의 RC1 완료 이력. 당시 요청한 범위의 구현·자동 검증·Windows 후보 패키지를 준비하고
M5-13과 M6 최종 수동 승인을 남겼다. M7 리믹스·선택형 Backend 확장은 해당 goal 밖이다.

2026-09-04 후속: **H-05 비상문 재배치 M6-09를 완료**했다. 최신 소비자 검증은 EditMode 33/33,
PlayMode 37/37, Mono Player 111/111이며 새 RC2를 제공한다. 다만 가로 통로 앞쪽 벽이 드론을 가려
`M6-10` 시야 보완과 수동 승인이 남았다. [재배치 결과](H05_EMERGENCY_GATE_RELOCATION.md)와
[최신 체크리스트](M6_MANUAL_ACCEPTANCE.md)를 따른다. 아래 수치·해시·정리량은 변경하지 않은 RC1 이력이다.

## 산출물

- Windows RC1 `EchoVault_M6_Windows_RC1.zip` · [manifest](Distribution/M6/EchoVault_M6_Windows_RC1.manifest.json)
- [실행 안내](Distribution/M6/README_KO.md) · [남은 수동 검수 H-01~H-07](M6_MANUAL_ACCEPTANCE.md)
- [갱신한 로드맵](ROADMAP.md) · [연출 자산·재생성 계약](M5_PRESENTATION_ASSETS.md) · [프로젝트 관례](PROJECT_CONVENTIONS.md)

ZIP 전체를 E:의 새 폴더에 풀고 동봉 `Start-EchoVault.cmd`로 직접 실행한다.
실행기는 TEMP/TMP를 `E:/CodexTemp`, 로그를 `E:/CodexValidation/EchoVaultM6_Manual/<시각>`으로 지정한다.
자동으로 실행하거나 외부에 업로드하지 않았다. 후보의 출시 승인은 `PENDING_HUMAN_ACCEPTANCE`다.

후속 H-05 조사에서는 ZIP이 기존 배포 경로에 없음을 확인했다. 이 보고서의 ZIP 크기·해시·정리 결과는
완료 시점의 보존 영수증 기준이며, 이번 조사에서 ZIP을 삭제하거나 재생성하지 않았다.

## 구현한 범위

| 로드맵 | 결과 |
|---|---|
| M5-01~02 | 정상·중계기별 복구·경보 조명, 부드러운 카메라 추적과 대시·피격·기믹 피드백 |
| M5-03~08 | 스캔 파동, 펄스/충돌, 포탑 예고/사격, 전력 셀 폭발, 중계기 파동, 코어 공명·추출 전송 |
| M5-09~10 | 결정적 합성 음악 2레이어와 19개 효과음 신호, 경보 교차 전환, 일시정지·음량 옵션 |
| M5-11 | 고대비 수치 HUD, 목표 안내, NORA 공통 배율, 정지·옵션·화면 설정 복원·결과 UI |
| M5-12 | 해방/폐기 각 24초, 세 구간 자막·신호 도형·음향, 건너뛰기·결과·재시작 |
| M6-01~08 | 공개 Verification Facade, fail-closed 검사, 기존 진행/입력 회귀, 최종 Mono Player와 비계측 후보 빌드 |
| M5-13 / M6 사람 승인 | 미완료. 무설명 완주와 실제 장비 검수는 아래 수동 체크리스트에 남김 |

`MissionDirector`의 상태 소유권은 유지했다. 성공한 게임 사건을 Scene 소유 `MissionFeedback`로 전달하고,
`MissionPresentationBootstrap`이 연출 서비스를 런타임 연결한다. 연출 재생 종료가 임무 진행의 필수 조건이 되지 않는다.

- VFX 32슬롯, 슬롯당 최대 64입자, Collider 추가 없음. 음악 2레이어와 효과음 16채널.
- 카메라 오프셋 상한 0.32m. 카메라·효과 밀도 0, 광량 변화 줄이기 옵션 제공.
- 정지 중 시간·음향·이동·사격·기믹·늦게 도착한 NORA 행동을 차단하고, 재개 프레임의 중복 입력을 방지한다.
- 포커스 상실 시 정지하고, 복귀만으로 자동 재개하지 않는다. 해상도는 확인·취소·15초 자동 복원을 지원한다.
- NORA 최근 대화·직접 클릭 편집·초안 보존 규칙을 유지했다. 옵션은 프로그램 실행 단위이며 영구 저장하지 않는다.
- 알림 배너, E 상호작용 안내, 목표 표식의 영역을 분리했다. 기존 소비자 굵기 값에 중복 배율이 적용되던 포탑 예고선도 보완했다.

주요 진입점은 [MissionHUD.cs](Assets/Game/Presentation/MissionHUD.cs),
[GameSessionController.cs](Assets/Game/Presentation/GameSessionController.cs),
[GameVerificationFacade.cs](Assets/Game/Verification/GameVerificationFacade.cs),
[M6CandidateBuilder.cs](Assets/Game/Editor/M6CandidateBuilder.cs)다.

## 자동 검증 결과

검증 루트: `E:/CodexValidation/EchoVaultM5M6_20260903`.
Unity `6000.5.3f1`, Windows64, 명시적 **Mono / BuildOptions.None**을 사용했다.
Unity는 외부 사본만 열었고 원본 프로젝트를 배치 실행하지 않았다.

| 검증 | 최종 결과 | 보존된 근거 |
|---|---|---|
| 전체 EditMode | 32/32, 실패·skip 0 | [Edit_05 XML](E:/CodexValidation/EchoVaultM5M6_20260903/Edit_05/Tests.xml) |
| 전체 PlayMode | 37/37, 실패·skip 0 | [Play_06 XML](E:/CodexValidation/EchoVaultM5M6_20260903/Play_06/Tests.xml) |
| 지정 skill 최종 Player | 103/103, 캡처 38/38, **PLAYER_VERIFIED** | [원본 result.json](E:/CodexValidation/EchoVaultM5M6_20260903/player/s-3777b768d38144d79a402cf7fe87daff/result.json) |
| 최종 계측 Player 빌드 | 오류 0, 경고 0, 실행 종료 코드 0, crash 미관측 | [빌드 보고서](E:/CodexValidation/EchoVaultM5M6_20260903/player/s-3777b768d38144d79a402cf7fe87daff/build-report.json) |
| 별도 비계측 후보 | Succeeded, 오류 0, 경고 0 | [Candidate_03 보고서](E:/CodexValidation/EchoVaultM5M6_20260903/Candidate_03/M6_CANDIDATE_BUILD.json) |
| 원본 음원 구조 | WAV 21개 통과, 원본 피크 약 0.65, 클리핑 샘플 0 | [음원 검사](E:/CodexValidation/EchoVaultM5M6_20260903/AUDIO_SOURCE_AUDIT.json) |

최종 skill 세션은 `Player_Final_04` / `s-3777b768d38144d79a402cf7fe87daff`,
모드는 `INSTRUMENTED_STANDALONE`이다. 원본 stdout JSON·result·Player 영수증을 그대로 보존했다.

주요 실제 Player 검사 범위:

- Stage/해시/Stable ID, 중계기 2개→코어→경보→추출→두 선택, 사망·반복 재시작.
- NORA 허용/거부/횟수·부작용 경계와 NORA 제거 후 닫힌 문을 피하는 CharacterController 80셀/240m 이동.
- 실제 스캔·펄스·대시, 포탑 예고→발사→피해, 수리·전력 셀·중계기·캐시·코어·추출 사건.
- 가상 Input System 입력을 통한 정지 차단·Esc 재개·한글 확정 문자열·직접 클릭 포커스와 초안 보존.
- 실제 창 모드 1280×720↔1600×900, 공통 배율, 취소·15초 복원, 공개 포커스 처리.
- 자연 재생 해방 24.092초 / 폐기 24.000초. 가속·건너뛰기를 사용하지 않고 완료·정지·재시작 확인.
- 합성 80사건 부하에서 풀 상한, 유한 수명 종료, 반복 Scene 후 32 VFX/18 AudioSource/서비스 단일 소유권.
- 실제 AudioListener 출력 RMS `0.006757`, peak `0.014484`. 비무음 표본이며 청취 승인은 아니다.
- RTX 5070 Laptop GPU의 입구 240프레임 표본: p50 `1.31ms`, p95 `1.83ms`, max `10.70ms`.
  로컬 제한 표본이며 목표 PC의 전체 전투 성능 판정이 아니다.

### 모드 선택과 실패·재검증 이력

- M6-03의 원래 Test Player 경로는 봉인된 도구 0.4.0의 native 로그·부가 성능 결과 C: 출력 제약 때문에
  실행하지 않았다. 승인된 초기 Mono Standalone **60/60·17 PNG**와 전체 Editor 테스트로 대체했다.
  [초기 결과](E:/CodexValidation/EchoVaultM5M6_20260903/player/s-e05562d0aeb347fabb9be4f7c1aaafe9/result.json).
  검증기·호환성 프로필·패키지·Unity 버전을 바꾸지 않았다.
- Play_01의 Esc 검사 실패는 수동 InputSystem.Update 뒤 잘못된 프레임에서 검사한 문제였다.
  실제 프레임 큐에 입력하고 자연 Update에서 검사하도록 수정한 뒤 전체 PlayMode를 다시 통과했다.
- Player_Final_01은 캡처 직후 LateUpdate 이전에 카메라를 측정해 **VERIFICATION_BLOCKED**였다.
  [당시 원본](E:/CodexValidation/EchoVaultM5M6_20260903/player/s-6ddcb79e827f4eb7a57539723ff51a54/result.json)은 보존했다.
  시나리오 측정 시점을 맞추고 양의 반응·상한·정확한 행동 횟수 검사를 유지한 뒤 재실행했다.
- Player_Final_02와 03은 JSON 기준 각각 103/103 통과했다. 별도 화면 검수에서 예고선 굵기와 안내 겹침을
  발견해 수정했으며, 최종 04에 반영했다. 이전 판정을 수정하지 않았다.
- Doctor에는 기존 AI Character Kit Git 의존성을 정적 스캐너가 해석하지 않는 경고 1건이 있다.
  Unity 복원·컴파일·실행은 통과했고 최종 Player의 warnings/failures/blockers 배열은 비어 있다.

### 화면 검수

Final_03의 38장 전체와 최종 Final_04의 변경 영역·주요 회귀 화면 12장을 확인했다.
최종 중계기/캐시 화면은 알림과 E 안내가 분리되고, 포탑 선·HUD·1600 한글·옵션·엔딩 자막이 읽힌다.
상세 범위와 발견 사항은 [VISUAL_QA.md](E:/CodexValidation/EchoVaultM5M6_20260903/VISUAL_QA.md)에 있다.
표시용 무손실 PNG 사본은 [픽셀 일치 기록](E:/CodexValidation/EchoVaultM5M6_20260903/visual-review/s-3777b768d38144d79a402cf7fe87daff/PIXEL_IDENTITY.json)으로
원본 38장과 동일함을 확인했다. 이미지 평가는 봉인된 JSON 판정을 대신하지 않는다.

## 후보 패키지와 원본 보존

- ZIP: **44,545,997 bytes (약 42.48MiB)**, 203파일. 압축 해제 내용 113,477,473 bytes.
- SHA-256: `318dd246bf3c584403e07b5e315afb315d528b98eee0067ec565509c2ee29347`.
- 압축 후 ZIP을 재개봉해 203파일을 모두 SHA-256으로 비교했다.
- Candidate_01의 새 Library 사본에서 패키지 복원·빌드를 완료했다. 최종 Candidate_03은
  하네스가 없는 같은 후보 사본에 최종 소스를 반영해 M2 Scene 하나만 다시 빌드했다.
- 원본 Assets/Packages/ProjectSettings **608파일**이 후보 사본 및 최종 계측 Player 사본과 일치한다.
  별도 설정 차이도 0이다. [소스 비교](E:/CodexValidation/EchoVaultM5M6_20260903/CANDIDATE_SOURCE_EQUIVALENCE.json) ·
  [ZIP 파일 트리](E:/CodexValidation/EchoVaultM5M6_20260903/CANDIDATE_FILE_TREE.json).
- 배포 DLL에 Editor·NUnit·TestRunner·검증 하네스가 포함되지 않음을 검사했다.
  동적 `PLAYER_VERIFIED`는 동일 게임 소스의 **계측 Player** 판정이다. 이 비계측 ZIP의 EXE 자체는
  자동 실행하지 않았으며, 실제 실행·조작 승인은 사람이 수행한다.
- Core와 AI Character Kit의 원래 고지문을 동봉했다. Core 고지문은 별도 재배포 권한을 부여하지 않는다.
  이번 ZIP은 로컬 검수용이며 외부 게시·업로드·배포 권한 승인은 하지 않았다.

대표 Stage는 seed `1124437154`, StableV2 2, 41×40, 3m, 벽 3.01m, 10방/446셀 그대로다.
final hash `1b4e8c99951d0f1014d8f88549d583cb6fc6dc34a68d04adae36ddc3ad9862c9`, Content Key·Stable ID,
LevelMaker/Core 계약·M2 Bake·M4 원본·기존 Scene/meta는 바꾸지 않았다. 재생성·Bake·재Import는 수행하지 않았다.

skill 실행 전후 원본 copy set **661파일**과 Git 메타데이터는 모두 `UNCHANGED`다.
이번 goal 시작 기준선 563파일 중 보호 대상 **485파일**도 동일하며 원본 파일 누락은 없다.
변경 C# 36개에서 메서드 선언 357개의 앞쪽 설명 주석을 정적으로 확인했고,
새 meta 누락·Asset GUID 중복은 0이다. 최종 근거는
[원본·주석 검사](E:/CodexValidation/EchoVaultM5M6_20260903/SOURCE_INTEGRITY_FINAL.json)와
[문서·diff 인계 검사](E:/CodexValidation/EchoVaultM5M6_20260903/FINAL_HANDOFF_AUDIT.json)에 남긴다.
기존 사용자 변경을 보존했으며 Git add/commit/reset은 하지 않았다.

## 임시 산출물 정리

검증 프로세스 종료, 정규화한 절대 경로·재분석 지점, 최종 ZIP 해시를 확인한 뒤
이번 작업 소유 **17개 대상**(검증 사본 7개, 중복 빌드 8개, 전용 UPM 캐시, 이전 후보 ZIP)을 제거했다.
총 15,878,592,701 bytes에서 보존 로그 15,499,799 bytes를 제외해 **15,863,092,902 bytes / 약 14.774GiB**를 확보했다.

원본 프로젝트·Library와 최종 ZIP은 삭제 대상이 아니었다. rollback, JSON·XML·PNG, 원본/실패 로그,
시나리오 소스·검토 기록 등 보존 대상 **1,036파일**의 해시와 최종 ZIP 해시가 정리 후 동일했다.
복제본 내부 보조 로그 176개도 별도로 보존했다. 제거한 사본·빌드·캐시는 보존된 소스와 Builder/시나리오로
재생성할 수 있다. [정리 영수증](E:/CodexValidation/EchoVaultM5M6_20260903/CLEANUP_RECEIPT.json)에
경로별 수량·크기·삭제 완료와 보존 해시 검사를 기록했다.

## 사람에게 남은 일

[M6_MANUAL_ACCEPTANCE.md](M6_MANUAL_ACCEPTANCE.md)의 H-01~H-07을 실제 실행하고 결과를 기록한다.

1. 처음 보는 사람의 무설명 완주와 7~10분 목표 시간·난이도.
2. 실제 Windows IME 조합, Alt+Tab/Win+D, 마우스 메뉴·전체 화면·해상도 복귀.
3. 적 AI가 동작하는 두 엔딩 완주, 사격·카메라·위험 인지, 사망·재시작, NORA 선택성·비상문 효용.
4. 스피커/헤드폰 청취, 접근성 옵션과 엔딩·대사의 전달력.
5. 목표 PC에서 전투 성능·진행 불가·크래시 등 P0 문제 확인 후 후보 승인.

위 사람 검수와 M5-13을 자동 통과로 처리하지 않았다. 수동 P0 문제가 없다고 확인될 때만
M5·M6의 최종 승인 게이트를 닫는다.
