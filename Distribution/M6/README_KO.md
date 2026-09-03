# ECHO VAULT — Windows RC2

M5 연출·UI·음향 및 H-05 비상문 재배치를 반영한 **재배치 검수용 후보**다. 최종 출시 승인은 아직 받지 않았다.

비상문은 허브 동쪽 `(20,9)`, yaw 90°로 이동했다. 맵·시드·다른 15개 배치는 유지했고 문 개방의
바닥 최단 경로 이득은 48m다. 닫혀 있어도 NORA 없이 하단 방을 통해 우회할 수 있다.
**알려진 문제:** 가로 통로 앞쪽 벽이 드론을 가린다. M6-10 시야 보완 전이므로 H-05 시각 승인은 보류한다.

## 실행

ZIP 전체를 **E 드라이브의 새 폴더**에 풀고 `Start-EchoVault.cmd`를 직접 실행한다. 기존 RC1 추출본은 덮어쓰지 않는다.
실행기·`EchoVault.exe`·`EchoVault_Data`·`MonoBleedingEdge`·DLL을 같은 구조로 유지한다.
로그는 `E:/CodexValidation/EchoVaultM6_Manual/<시각>`, TEMP/TMP는 `E:/CodexTemp`를 사용한다.
실행기는 해시와 PID를 기록하지만 자동 테스트를 실행하거나 성공 판정을 만들지 않는다.

WASD 이동, 마우스 조준/클릭 사격, Space 대시, Q 스캔, E 상호작용, T NORA, Esc 편집 종료/메뉴.
채팅은 입력창을 직접 클릭해 편집하고 최근 대화만 표시한다. 음량·화면·접근성 옵션은 Esc 메뉴에 있다.
옵션은 같은 프로그램 실행 중에는 유지되지만 영구 저장되지 않는다. 백엔드나 네트워크는 필수 조건이 아니다.

## 빌드와 검증의 경계

- Unity 6000.5.3f1 / Windows64 / Mono / `BuildOptions.None`.
- 대표 임무 M2 한 장면만 포함한다. seed `1124437154`, 10방 / 446셀, Stage와 Stable ID는 보존했다.
- 배포 빌드에서 Editor·NUnit·TestRunner·검증 하네스 Assembly가 제외됐는지 검사했다.
- 같은 게임 소스의 별도 **계측 Player**를 지정 `unity-player-verification`으로 자동 검증했다.
  소비자 EditMode 33/33, PlayMode 37/37, 계측 Player 111/111, 캡처 41/41이다.
  이 ZIP의 비계측 EXE를 자동 실행했다는 의미는 아니다. 실제 이 EXE의 실행·조작 승인은 사람이 한다.
- 자동 확인값과 ZIP SHA-256은 프로젝트의 `EchoVault_M6_Windows_RC2.manifest.json`을 참고한다.
- `M6_CANDIDATE_BUILD.json`은 이 후보의 정적 빌드 보고서이며, skill의 런타임 영수증을 대신하지 않는다.
- `LICENSES`에 Core와 AI Character Kit의 원래 고지문을 동봉한다. Core 고지문은 별도 재배포 권한을
  부여하지 않는다고 명시한다. 이번 산출물은 로컬 검수용이며 외부 업로드·게시나 배포 권한 승인은 수행하지 않았다.

시야 문제 보완과 동봉 `M6_MANUAL_ACCEPTANCE.md`의 사람 검수가 남아 있다. 원본 WAV와 생성 코드, 검증 로그·영수증·
시나리오·캡처는 제작 프로젝트/외부 검증 폴더에 남기고, 대형 검증 사본·중복 빌드·캐시만 정리한다.
