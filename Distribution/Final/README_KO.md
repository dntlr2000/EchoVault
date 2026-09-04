# ECHO VAULT — Windows 프로토타입 v0.1.0

이 패키지는 계획된 M0~M8 구현·자동 검증과 사용자 수동 검수를 모두 통과한 최종 프로토타입이다.
대표 Baked Stage, 대표 완료 뒤 해금되는 Tier 0~2 Runtime Remix, 상황 인식 NORA V4와 M8 환경 아트를 포함한다.

## 실행

1. ZIP 전체를 **E 드라이브의 새 폴더**에 푼다.
2. `Start-EchoVault.cmd`를 실행한다. EXE, Data 폴더, DLL과 `MonoBleedingEdge`의 상대 위치를 바꾸지 않는다.
3. 실행 로그와 해시는 `E:/CodexValidation/EchoVaultFinal_Manual/<실행 시각>`에 기록된다.

기본 조작은 WASD 이동, 마우스 조준/클릭 사격, Space 대시, Q 스캔, E 상호작용, T NORA,
Esc 편집 종료/메뉴다. 채팅 입력창은 직접 클릭해 편집한다.

## NORA 모드

백엔드가 없어도 명시적 Mock/오프라인 안전 경로로 대표 임무와 Remix를 끝까지 플레이할 수 있다.
AI 생성 대화는 공식 AI Character Kit `0.4.0`의 `BackendContext` V4와 호환되는 서버를
`http://127.0.0.1:8787/v4/npc/respond`에서 실행한 뒤 게임 설정에서 Backend Context를 선택한다.
서버와 소스 패키지는 이 Player ZIP에 포함하지 않는다.

## 빌드 기준

- Unity `6000.5.3f1`, Windows x64, Mono, 비개발 `BuildOptions.None`
- 대표 Stage: `echo-vault-representative-v1`, seed `1124437154`, final hash `4878e1b4980801068957ee2a95813094a1fe59e7fa2f62609fc8605eb9ca2813`
- 빌드 오류·경고 0, Editor·TestRunner·검증 하네스 Assembly 포함 0
- 이 비개발 EXE의 대표 임무 스모크: 종료 코드 0, `M8-ENV` PASS, `M2-SMOKE` PASS
- ZIP과 각 내부 파일의 SHA-256은 ZIP 옆 manifest에 기록

`LICENSES`에는 프로젝트와 포함 패키지의 고지문을 동봉한다. 이 로컬 산출물의 존재가 제3자 자산에 대한
별도 재배포 권한을 부여하지는 않는다.
