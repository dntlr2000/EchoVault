# ECHO VAULT M4 · Portable hero assets v1.1

에코 코어 → 드론 → 중계기 → 포탑 → 비상문 → 캐시·전력 셀 순서로 제작한 6세트, 7개 정적 하드서피스 모델이다.
자체 제작 메시이며 다운로드한 제3자 모델·텍스처는 없다. 애니메이션과 게임 로직은 FBX에 포함하지 않는다.

## 구성과 단위

| FBX | 미터 크기 X/Y/Z (Unity import 측정) | 삼각형 | 의미 피벗 |
|---|---|---:|---|
| EchoCore | 1.587 / 1.761 / 1.587 | 4,636 | CoreRotor, 높이 1.18 |
| PlayerDrone | 2.110 / 0.480 / 1.530 | 15,928 | Muzzle, 앞 0.95·높이 0.09 |
| PowerRelay | 1.240 / 2.160 / 1.040 | 8,020 | InteractionAnchor |
| SecurityTurret | 1.249 / 1.550 / 1.575 | 4,928 | Head, 높이 1.23 / Muzzle |
| EmergencyGate | 3.000 / 3.223 / 0.920 | 10,152 | 고정 Frame, 이동 Panel, 수납 ShutterVisual |
| DataCache | 1.140 / 0.608 / 0.880 | 3,400 | InteractionAnchor |
| PowerCell | 0.796 / 1.445 / 0.796 | 6,908 | 바닥 중심 |

총 53,972 triangles. 단위는 meter, Unity Y-up / +Z-forward이다. 배치용 루트는 바닥 중심이며 드론만 부유 Visual의 중심을 사용한다.
모델 내부에서 Blender가 붙인 `.001` 이름 접미사는 유지한다. 소비자 Stable ID·Content Key와는 무관하다.

## 재질

11개의 이름 있는 PBR 슬롯을 사용한다: Titanium / Armor / Ceramic / Rubber / Brass / Caution 및
Emit_Cyan / Emit_Amber / Emit_Red / Emit_Violet / Emit_White (`M4_` 접두사).
FBX의 단순 색상은 이식용이며 최종 Unity 외관은 동봉된 URP Lit `.mat` 자산이 기준이다.
외부 비트맵 텍스처나 절대 경로 의존성이 없다. 다른 엔진에서는 같은 슬롯 이름으로 금속·거칠기·발광을 재연결한다.

## ZIP 사용

- `FBX/`: 7개 FBX, SHA-256/재질 슬롯 manifest와 이 문서. 일반 DCC/엔진에서 사용할 수 있다.
- `Unity/Assets/`: URP용 모델 import 설정·재질·Model Prefab Variant·갤러리·정적 축 정규화 Editor 스크립트.
- Unity 6000.5.3f1 / URP 17.5.0에서 검수한다. 다른 프로젝트에서는 기존 파일과 GUID 충돌을 먼저 확인한다.
- ZIP의 `Unity/Assets`를 대상 프로젝트 `Assets`에 병합하되 `.meta`를 함께 보존한다.
- 모델 경로 `Assets/Game/Art/M4/Models`를 유지한다. `M4HeroModelPostprocessor`는 이 경로의 정적 FBX에만 작동한다.
- 정규화기는 표준 FBX의 실제 월드 형상을 보존하며 회전/배율을 정점에 적용한다. 루트와 의미 피벗은 단위 배율·Unity 축이다.
- `M4_HeroAssetGallery` Scene 또는 `Resources/HeroAssets/M4` Variant로 시각을 검토한다.
- 패키지는 시각 전달용이다. NORA·미션·전투 코드는 포함하지 않으며 원 프로젝트의 Binder가 게임 상태를 연결한다.

비상문 Variant는 고정 기둥 2개와 독립 Panel의 solid BoxCollider를 포함한다. 다른 모델의 게임 충돌체와
드론 CharacterController는 원 프로젝트의 `HeroAssetLibrary` 및 기존 플레이어가 소유한다.
문은 3m 셀에 맞고 Panel 차단 크기는 2.46×2.6×0.32m이며 위로 2.9m 이동한다.
양면과 상단에 상태 신호가 있다. 원 프로젝트의 `VaultDoor`는 `ShutterVisual` 높이만 이동 비율에 따라
1 → 0.025배로 접어 상부 하우징에 수납한다. Panel 자체와 Collider 크기는 그대로 유지한다.
다른 소비자는 같은 자식 피벗 계약으로 연출을 연결해야 하며, ZIP 자체에는 게임 애니메이션 코드가 없다.

## 제작 원본과 재생성

`ArtSource/M4/HeroAssets.blend`, `build_hero_assets.py`, `Previews`는 ZIP과 분리된 프로젝트 제작 원본이다.
manifest의 `source`는 제작 출처이며 실행 시 필요한 파일이 아니다. Unity는 `.blend`를 직접 가져오지 않으므로
소비자 컴퓨터에 Blender가 설치되어 있지 않아도 된다.

Blender background script → 7 FBX export → 외부 Unity 사본의 `M4HeroAssetBuilder.Build` →
EditMode/PlayMode와 독립 Player 검증 → 검수된 파생 자산 반영 → `pack_hero_assets.ps1` 순서로 재생성한다.
검증·임시 루트와 `TEMP`/`TMP`는 E 드라이브를 사용한다. 기존 Stage/Bake와 M1 원본은 교체하지 않는다.
