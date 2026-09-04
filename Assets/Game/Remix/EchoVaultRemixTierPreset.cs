using System;
using System.Collections.Generic;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    [Serializable]
    public sealed class EchoVaultRemixTierPreset
    {
        public int Tier { get; private set; }
        public int StageWidthCells { get; private set; }
        public int StageDepthCells { get; private set; }
        public int DesiredRoomCount { get; private set; }
        public float ExtraConnectionChance { get; private set; }
        public int LaserGridCount { get; private set; }
        public int TurretCount { get; private set; }
        public int PatrolOrbCount { get; private set; }
        public int PowerCellCount { get; private set; }
        public float ThreatHealthMultiplier { get; private set; }

        // 정규화된 Tier 수치로 변경 불가능한 런 프리셋을 만듭니다.
        private EchoVaultRemixTierPreset(
            int tier,
            int width,
            int depth,
            int rooms,
            float extraConnectionChance,
            int laserGrids,
            int turrets,
            int patrolOrbs,
            int powerCells,
            float threatHealthMultiplier)
        {
            Tier = Mathf.Clamp(tier, 0, MaximumTier);
            StageWidthCells = width;
            StageDepthCells = depth;
            DesiredRoomCount = rooms;
            ExtraConnectionChance = extraConnectionChance;
            LaserGridCount = laserGrids;
            TurretCount = turrets;
            PatrolOrbCount = patrolOrbs;
            PowerCellCount = powerCells;
            ThreatHealthMultiplier = threatHealthMultiplier;
        }

        public const int MaximumTier = 2;

        // 누적 클리어 수를 상한이 있는 3단계 난이도로 변환합니다.
        public static EchoVaultRemixTierPreset ForClearCount(int remixClearCount)
        {
            return ForTier(Mathf.Clamp(remixClearCount, 0, MaximumTier));
        }

        // 요청한 Tier에 대응하는 방 수·루프·위협 예산 프리셋을 반환합니다.
        public static EchoVaultRemixTierPreset ForTier(int tier)
        {
            switch (Mathf.Clamp(tier, 0, MaximumTier))
            {
                case 0:
                    return new EchoVaultRemixTierPreset(0, 39, 38, 8, 0.55f, 1, 2, 1, 2, 1f);
                case 1:
                    return new EchoVaultRemixTierPreset(1, 43, 42, 10, 0.62f, 2, 3, 2, 3, 1.12f);
                default:
                    return new EchoVaultRemixTierPreset(2, 47, 46, 12, 0.7f, 3, 4, 3, 4, 1.25f);
            }
        }

        // 대표 Recipe를 변경하지 않고 이 Tier 전용 런타임 복사본을 구성합니다.
        public RogueDungeonSettings CreateRuntimeRecipe(RogueDungeonSettings source, int seed)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            RogueDungeonSettings recipe = UnityEngine.Object.Instantiate(source);
            recipe.name = "EchoVault_Remix_Tier_" + Tier;
            recipe.hideFlags = HideFlags.HideAndDontSave;
            recipe.seed = seed;
            recipe.stageWidthCells = StageWidthCells;
            recipe.stageDepthCells = StageDepthCells;
            recipe.desiredRoomCount = DesiredRoomCount;
            recipe.roomPlacementAttempts = Mathf.Max(80, source.roomPlacementAttempts);
            recipe.extraConnectionChance = ExtraConnectionChance;
            recipe.specialGimmickCount = 0;
            recipe.contentSpacingCells = 0;
            recipe.reservedEntranceRadiusCells = 1;
            DisableGeneratedProfile(recipe.enemyProfile);
            DisableGeneratedProfile(recipe.destructibleProfile);
            DisableGeneratedProfile(recipe.propProfile);
            recipe.spawnDropMarkers = false;
            recipe.resetDropStatsOnGenerate = false;
            recipe.generateOnPlay = false;
            recipe.ClampValues();
            return recipe;
        }

        // Planner가 소유할 제품 Content Key별 정확한 수량 계약을 만듭니다.
        public IReadOnlyDictionary<string, int> CreateExpectedContentCounts()
        {
            return new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { EchoVaultStageContract.RelayKey, 2 },
                { EchoVaultStageContract.VaultCoreKey, 1 },
                { EchoVaultStageContract.ExtractionKey, 1 },
                { EchoVaultStageContract.EmergencyGateKey, 1 },
                { EchoVaultStageContract.LaserGridKey, LaserGridCount },
                { EchoVaultStageContract.TurretKey, TurretCount },
                { EchoVaultStageContract.PatrolOrbKey, PatrolOrbCount },
                { EchoVaultStageContract.PowerCellKey, PowerCellCount },
                { EchoVaultStageContract.DataCacheKey, 1 }
            };
        }

        // LevelMaker 기본 밀도 배치를 끄고 제품 Planner만 Content를 소유하게 합니다.
        private static void DisableGeneratedProfile(DensityProfile profile)
        {
            if (profile == null)
                return;
            profile.baseDensity = 0f;
            profile.maxCount = 0;
        }
    }
}
