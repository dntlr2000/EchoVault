# M4 · ECHO VAULT hero assets v1.1

## 제작 기준

기존 시설의 냉색 금속·짙은 도장·고대비 신호색을 확장한 독자적인 하드서피스 디자인이다.
외부 이미지/모델을 복제하지 않는다. 작은 탑다운 화면에서 역할과 전후 방향을 읽을 수 있도록
큰 실루엣, 밝은 모서리, 제한된 발광 면적을 우선한다. 이 문서와 Blender 렌더가 제작 레퍼런스다.

| 로드맵 순서 | 실루엣 | 신호/상태 |
|---|---|---|
| 1. 에코 코어 | 고정 받침 위 부유 결정, 서로 교차하는 링 | 청록·보라 / 회수 시 회전체 숨김 |
| 2. 드론 | 쐐기형 중앙 동체, 4개 덕트 팬, 전면 렌즈 | 흰 도장·청록 / 부유·기울기·전방 총구 |
| 3. 중계기 | 두 갈래 마스트와 세 겹 전력 코일 | 황색 → 녹색 / 복구 신호 |
| 4. 포탑 | 낮고 넓은 고정 베이스, 회전 포신·비대칭 센서 | 적색 / 경계·스턴 |
| 5. 비상문 | 고정 양쪽 문틀·상단 구동부, 수납형 상승 셔터 | 양면·상단 황색 잠금 → 녹색 개방 |
| 6. 캐시·전력 셀 | 동일 코너/리브 언어의 납작한 3슬롯 캐시와 수직 압력 용기 | 보라 정보 / 주황 위험 |

## 전달 계약

- Blender 5.0, meter 1:1. 제작 좌표는 X=right, Z=up, +Y=forward이며 FBX에서 Y-up으로 변환한다.
- 표준 FBX 축 변환과 원본 피벗 계층을 보존한다. Unity의 `M4HeroModelPostprocessor`가 실제 가져온
  월드 형상을 보존하면서 정적 메시의 회전/배율을 정점에 적용해 루트·피벗에 90도 보정이 남지 않게 한다.
- FBX 루트는 원점·단위 배율. 회전/이동 자식은 `CoreRotor`, `Head`, `Panel`; 총구는 `Muzzle`.
  문 `Panel` 아래 `ShutterVisual`만 접히며, 문틀과 Panel Collider는 축소하지 않는다.
- 6종 세트의 실제 모델은 7개다. 캐시와 전력 셀은 공통 재질·디테일을 공유한다.
- `HeroAssets.blend`, `build_hero_assets.py`는 제작 원본이고 `Portable`은 FBX와 재질/메시 manifest다.
- Unity의 파생 자산은 `Assets/Game/Art/M4`와 `Assets/Game/Resources/HeroAssets/M4`에 둔다.
- 게임 코드는 FBX/Blender에 넣지 않는다. 소비자 Binder가 기존 Stable spawn에 시각 Variant만 연결한다.
- LevelMaker 자산, Baked hash, Content Key, Stable ID와 기존 M1 회색 상자 원본을 변경하지 않는다.
- 물리 Collider는 시각 메시와 분리한다. 비상문만 의도된 닫힘 차단/열림 통행 계약을 추가한다.
- 모델별 Blender 렌더를 검수한 후 Unity 대표 카메라의 렌더·재질·상호작용·재시작을 검증한다.
- v1 Player 화면 검수에서 발견한 어두운 문 뒷면과 상승 문짝의 플레이어 가림은 v1.1의 양면·상단 신호와
  `ShutterVisual` 수납으로 보완했다. 이 제작 검수는 사용자의 최종 미적 승인이나 M6 플레이 품질 승인을 뜻하지 않는다.

## 재현

`build_hero_assets.py`를 Blender background Python 스크립트로 실행한다. 출력 루트는 이 폴더이며
`TEMP`/`TMP`와 Blender 임시 경로는 반드시 `E:/CodexTemp`로 지정한다. Unity 파생 자산은 외부
검증 사본에서 `M4HeroAssetBuilder.Build`를 실행한 뒤 검수된 결과만 원본 프로젝트에 반영한다.

완료 증거와 상태별 QA는 프로젝트 루트의 `M3_M4_COMPLETION.md`에 기록한다.
