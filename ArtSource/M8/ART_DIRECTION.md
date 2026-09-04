# ECHO VAULT M8 환경 아트 방향

## 목표

M4 영웅 자산의 짙은 장갑판, 티타늄 모서리, 황동 설비와 제한된 청록·황색 발광 언어를
스테이지 전체로 확장한다. 3m LevelMaker 셀에서 반복 가능한 모듈을 사용하되 탑다운 화면에서
통로, 임무 대상과 위험 신호를 가리지 않는다.

## 모듈 세트

| 분류 | 자산 | 역할 |
|---|---|---|
| 벽 | `WallServicePanel` | 대형 유지보수 패널과 청록 회로 표시 |
| 벽 | `WallLight` | 실제 Light 없이 발광 면으로 공간 리듬 형성 |
| 벽 | `PipeRack` | 티타늄·황동·절연 배관 묶음 |
| 방 가장자리 | `ServiceConsole` | 얕은 조작대와 상태 화면 |
| 방 가장자리 | `SupplyRack` | 벽 쪽 설비 선반과 압력 용기 |
| 바닥 | `FloorCircuit` | 낮은 전력 분배 인셋 |
| 바닥 | `FloorHazard` | 황색 안전 표식과 중앙 점검판 |

## 제작·배치 계약

- Blender 5.0, meter 1:1, X=right/Z=up/+Y=forward에서 제작하고 FBX는 Unity Y-up으로 변환한다.
- 벽 모듈은 폭 3m 이내, 방 가장자리 모듈은 깊이 0.9m 이내, 바닥 모듈은 높이 0.08m 이내로 제한한다.
- 모든 M8 Prefab은 시각 전용이며 Collider와 개별 Light를 포함하지 않는다.
- 기존 M4 공유 재질 슬롯을 재사용하고 바닥·벽 타일 재질만 M8에서 추가한다.
- Content Key, Stable ID, Blueprint와 Baked hash는 장식 배치 때문에 변경하지 않는다.
- 같은 Blueprint hash와 프로필 버전은 같은 장식 ID·위치·Variant를 만든다.
- 출입구와 모든 gameplay spawn 주변은 자동으로 비우며 복도에는 입체 장식을 배치하지 않는다.
- 원본은 `ArtSource/M8`, Unity 파생 FBX·Prefab·재질은 `Assets/Game/Art/M8`에 둔다.

## 시각 검수

Blender 갤러리 렌더에서 정면 실루엣과 발광 비율을 확인하고, Unity에서는 대표 Baked Stage와
최소 두 Remix seed를 탑다운 카메라로 비교한다. 자동 검증은 누락 자산·Collider·결정성·여유 공간·
재시작 중복을 담당하며 최종 색감과 반복감은 실제 Player 육안 승인으로 남긴다.
