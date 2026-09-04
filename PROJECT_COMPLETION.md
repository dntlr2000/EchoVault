# ECHO VAULT 프로젝트 완료 보고

- 완료일: 2026-09-04
- 완료 범위: 계획된 프로토타입 `M0`~`M8`
- 상태: **구현·자동 검증·사용자 수동 검수 전체 완료**
- 최종 Player 버전: Windows 프로토타입 `v0.1.0`

## 완료 판정

대표 임무의 고정 Baked Stage, 대표 완료 뒤 해금되는 결정적 Runtime Remix, Tier 0~2 진행,
상황 인식 NORA V4, 영웅·연출·환경 아트와 Windows 배포본까지 계획된 범위를 닫았다.
사용자는 기존 `H-01`~`H-07`, 후속 `M7-H08`, `M8-H01`을 모두 PASS로 승인했다.

| 마일스톤 | 닫힌 범위 |
|---|---|
| M0 | 프로젝트 기준선, 규칙, 저장소·검증 계약 |
| M1 | 회색 상자 대표 임무와 전체 진행 루프 |
| M2 | LevelMaker 대표 Baked Stage와 16개 Content Binder 계약 |
| M3 | NORA 통신·제한 행동·오프라인 안전 경로 |
| M4 | 영웅 자산, URP 재질과 portable 교환본 |
| M5–M6 | 조명·VFX·음향·HUD·엔딩·옵션, Windows 검증과 수동 승인 |
| M7 | Runtime Remix Tier, 카메라·방향 표식, AI Character Kit V4 상황 인식 |
| M8 | 대표/Remix 공통 결정적 환경 아트와 사용자 미감·성능 승인 |

## 최종 배포본

- ZIP: [EchoVault_Windows_Prototype_v0.1.0.zip](Distribution/Final/EchoVault_Windows_Prototype_v0.1.0.zip)
- manifest: [EchoVault_Windows_Prototype_v0.1.0.manifest.json](Distribution/Final/EchoVault_Windows_Prototype_v0.1.0.manifest.json)
- 실행 안내: [README_KO.md](Distribution/Final/README_KO.md)
- ZIP SHA-256: `2a1497af347df8e3e5ff1e86517ce8c74ac8669de7e8781ed9964cfc8f0025ba`
- ZIP 크기: 45,106,357 bytes, 내부 203개 파일 / 압축 전 115,110,789 bytes
- 압축 검증: 모든 내부 항목의 경로·크기·SHA-256 전수 일치
- 실행기: 임의의 쓰기 가능한 추출 경로 지원, 로그는 `%LOCALAPPDATA%\EchoVault\Logs`에 분리

빌드는 Unity `6000.5.3f1`, Windows x64, Mono, 비개발 `BuildOptions.None`이다. Editor, NUnit,
TestRunner와 Player 검증 하네스 Assembly는 포함되지 않았다. 현재 프로젝트의 `Assets`, `Packages`,
`ProjectSettings` 1,286개 파일과 격리 빌드 사본 사이의 SHA-256 불일치는 0개다.

## 최종 검증 기준선

| 범위 | 결과 |
|---|---:|
| 소비자 게임 EditMode | 54/54 |
| 소비자 게임 PlayMode | 49/49 |
| M7 계측 Mono 비개발 Player | 32/32, PNG 3/3, `PLAYER_VERIFIED` |
| 최종 비계측 Mono 비개발 빌드 | 성공, 오류 0, 경고 0 |
| 최종 배포 EXE 대표 임무 스모크 | 종료 코드 0, `M8-ENV` PASS, `M2-SMOKE` PASS |
| 사용자 수동 검수 | H-01~H-07, M7-H08, M8-H01 전체 PASS |

최종 스모크는 대표 `stageId`와 final hash, 16개 바인딩, 제거 기록 2개, 임무 `Completed`,
M8 장식 72개·Renderer 354개·서명 `8aedff66`을 확인했다. 대표 Stage 계약은 다음과 같다.

- `stageId`: `echo-vault-representative-v1`
- seed / generator: `1124437154` / StableV2 `2`
- 방 / 바닥: 10개 / 446셀
- final hash: `4878e1b4980801068957ee2a95813094a1fe59e7fa2f62609fc8605eb9ca2813`

최종 증거 9개 파일, 4,106,332 bytes는 `E:\CodexValidation\EchoVaultFinal_20260904\Evidence`에 보존한다.
배포 검증 뒤 재생성 가능한 격리 프로젝트·Library·Player 빌드·압축 staging과 중복 로그 2.222GiB를 제거했다.
삭제 대상과 크기, 재생성 가능 여부는 같은 폴더의 `CLEANUP_SUMMARY.json`에 기록했다.

## 완료 범위 밖의 선택 사항

- TTS/STT는 선택 기능이며 현재 음성 입출력이 없어도 전체 게임을 완료할 수 있다.
- AI Character Kit의 `AI NPC Prototypes` 샘플 Scene을 먼저 Import해야 하는 공급자 샘플 테스트 11개는
  제품 테스트가 아니다. 소비자 게임과 샘플 비의존 V4 계약은 독립 실행해 통과했다.
- 최종 소스·문서·manifest는 `main`에 커밋하고 `prototype-v0.1.0` 태그로 동결했다. Player ZIP은 Git blob에서
  제외한 로컬 배포 산출물이다. 외부 업로드·게시와 제3자 자산의 별도 재배포 권한 승인은 수행하지 않았다.

이후 변경을 재개한다면 기존 Content Key·Stable ID와 대표 final hash를 변경하지 않는 범위는 현재 회귀
기준선으로 검증한다. 방 구조나 임무 Content를 바꾸는 경우에만 LevelMaker 재생성·Bake·Import 계약을 다시 적용한다.
