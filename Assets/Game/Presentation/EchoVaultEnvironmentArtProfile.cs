using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodexRemix1.Game
{
    public enum EchoVaultDecorationPlacement
    {
        Wall = 0,
        RoomEdge = 1,
        FloorInset = 2
    }

    [Serializable]
    public sealed class EchoVaultDecorationVariant
    {
        [SerializeField] private string variantId = string.Empty;
        [SerializeField] private EchoVaultDecorationPlacement placement;
        [SerializeField] private GameObject prefab;
        [SerializeField, Min(0.01f)] private float weight = 1f;
        [SerializeField] private Vector2 uniformScaleRange = Vector2.one;

        public string VariantId { get { return variantId; } }
        public EchoVaultDecorationPlacement Placement { get { return placement; } }
        public GameObject Prefab { get { return prefab; } }
        public float Weight { get { return Mathf.Max(0.01f, weight); } }
        public Vector2 UniformScaleRange
        {
            get
            {
                float minimum = Mathf.Max(0.1f, Mathf.Min(uniformScaleRange.x, uniformScaleRange.y));
                float maximum = Mathf.Max(minimum, Mathf.Max(uniformScaleRange.x, uniformScaleRange.y));
                return new Vector2(minimum, maximum);
            }
        }

        // Editor 자산 빌더가 장식 역할·Prefab·선택 가중치와 허용 배율을 한 번에 기록합니다.
        public void Configure(
            string id,
            EchoVaultDecorationPlacement targetPlacement,
            GameObject sourcePrefab,
            float selectionWeight,
            Vector2 scaleRange)
        {
            variantId = id != null ? id.Trim() : string.Empty;
            placement = targetPlacement;
            prefab = sourcePrefab;
            weight = Mathf.Max(0.01f, selectionWeight);
            uniformScaleRange = new Vector2(
                Mathf.Max(0.1f, Mathf.Min(scaleRange.x, scaleRange.y)),
                Mathf.Max(0.1f, Mathf.Max(scaleRange.x, scaleRange.y)));
        }

        // 런타임 배치에 필요한 식별자와 Collider 없는 시각 Prefab 계약을 검사합니다.
        public void ValidateOrThrow()
        {
            if (string.IsNullOrWhiteSpace(variantId))
                throw new InvalidOperationException("An M8 decoration variant is missing its ID.");
            if (prefab == null)
                throw new InvalidOperationException("M8 decoration prefab is missing: " + variantId);
            if (prefab.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidOperationException("M8 cosmetic decoration must not contain Colliders: " + variantId);
            if (prefab.GetComponentsInChildren<Light>(true).Length != 0)
                throw new InvalidOperationException("M8 decoration uses emissive geometry instead of per-instance Lights: " + variantId);
        }
    }

    [CreateAssetMenu(menuName = "Echo Vault/Environment Art Profile", fileName = "EchoVault_M8_Environment")]
    public sealed class EchoVaultEnvironmentArtProfile : ScriptableObject
    {
        public const string ResourcePath = "Environment/M8/EchoVault_M8_Environment";

        [SerializeField, Min(1)] private int profileVersion = 1;
        [SerializeField] private Material floorMaterial;
        [SerializeField] private Material wallMaterial;
        [SerializeField, Range(0f, 1f)] private float wallPlacementChance = 0.28f;
        [SerializeField, Range(0f, 1f)] private float roomEdgePlacementChance = 0.13f;
        [SerializeField, Range(0f, 1f)] private float floorInsetPlacementChance = 0.08f;
        [SerializeField, Range(0, 4)] private int reservedRadiusCells = 1;
        [SerializeField, Range(1, 512)] private int maximumDecorationCount = 180;
        [SerializeField] private List<EchoVaultDecorationVariant> variants = new List<EchoVaultDecorationVariant>();

        public int ProfileVersion { get { return Mathf.Max(1, profileVersion); } }
        public Material FloorMaterial { get { return floorMaterial; } }
        public Material WallMaterial { get { return wallMaterial; } }
        public float WallPlacementChance { get { return Mathf.Clamp01(wallPlacementChance); } }
        public float RoomEdgePlacementChance { get { return Mathf.Clamp01(roomEdgePlacementChance); } }
        public float FloorInsetPlacementChance { get { return Mathf.Clamp01(floorInsetPlacementChance); } }
        public int ReservedRadiusCells { get { return Mathf.Clamp(reservedRadiusCells, 0, 4); } }
        public int MaximumDecorationCount { get { return Mathf.Clamp(maximumDecorationCount, 1, 512); } }
        public IReadOnlyList<EchoVaultDecorationVariant> Variants { get { return variants; } }

        // Resources의 단일 M8 환경 프로필을 로드하고 누락을 명시적인 구성 오류로 반환합니다.
        public static EchoVaultEnvironmentArtProfile LoadRequired()
        {
            EchoVaultEnvironmentArtProfile profile = Resources.Load<EchoVaultEnvironmentArtProfile>(ResourcePath);
            if (profile == null)
                throw new InvalidOperationException("M8 environment profile is missing at Resources/" + ResourcePath + ".");
            profile.ValidateOrThrow();
            return profile;
        }

        // Editor 빌더가 표면 재질, 밀도 예산과 장식 Variant 목록을 GUID를 보존하며 갱신합니다.
        public void Configure(
            int version,
            Material stageFloorMaterial,
            Material stageWallMaterial,
            float wallChance,
            float roomEdgeChance,
            float floorInsetChance,
            int clearanceCells,
            int maximumCount,
            IEnumerable<EchoVaultDecorationVariant> configuredVariants)
        {
            profileVersion = Mathf.Max(1, version);
            floorMaterial = stageFloorMaterial;
            wallMaterial = stageWallMaterial;
            wallPlacementChance = Mathf.Clamp01(wallChance);
            roomEdgePlacementChance = Mathf.Clamp01(roomEdgeChance);
            floorInsetPlacementChance = Mathf.Clamp01(floorInsetChance);
            reservedRadiusCells = Mathf.Clamp(clearanceCells, 0, 4);
            maximumDecorationCount = Mathf.Clamp(maximumCount, 1, 512);
            variants.Clear();
            if (configuredVariants != null)
                variants.AddRange(configuredVariants);
        }

        // 프로필 누락, 중복 ID, 배치 종류 누락과 시각 전용 Prefab 위반을 시작 전에 검출합니다.
        public void ValidateOrThrow()
        {
            if (floorMaterial == null || wallMaterial == null)
                throw new InvalidOperationException("M8 floor and wall materials are required.");
            if (variants == null || variants.Count == 0)
                throw new InvalidOperationException("M8 decoration variants are empty.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var placements = new HashSet<EchoVaultDecorationPlacement>();
            for (int index = 0; index < variants.Count; index++)
            {
                EchoVaultDecorationVariant variant = variants[index];
                if (variant == null)
                    throw new InvalidOperationException("M8 decoration variant entry is null.");
                variant.ValidateOrThrow();
                if (!ids.Add(variant.VariantId))
                    throw new InvalidOperationException("Duplicate M8 decoration variant ID: " + variant.VariantId);
                placements.Add(variant.Placement);
            }

            foreach (EchoVaultDecorationPlacement placement in Enum.GetValues(typeof(EchoVaultDecorationPlacement)))
                if (!placements.Contains(placement))
                    throw new InvalidOperationException("M8 profile has no variant for placement: " + placement);
        }

        // Inspector 변경값을 유효 범위로 제한해 런타임과 Builder의 직렬화 결과를 일치시킵니다.
        private void OnValidate()
        {
            profileVersion = Mathf.Max(1, profileVersion);
            wallPlacementChance = Mathf.Clamp01(wallPlacementChance);
            roomEdgePlacementChance = Mathf.Clamp01(roomEdgePlacementChance);
            floorInsetPlacementChance = Mathf.Clamp01(floorInsetPlacementChance);
            reservedRadiusCells = Mathf.Clamp(reservedRadiusCells, 0, 4);
            maximumDecorationCount = Mathf.Clamp(maximumDecorationCount, 1, 512);
        }
    }
}
