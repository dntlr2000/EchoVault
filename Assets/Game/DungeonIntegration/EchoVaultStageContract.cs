using System;
using System.Collections.Generic;

namespace CodexRemix1.Game
{
    public static class EchoVaultStageContract
    {
        public const string StageId = "echo-vault-representative-v1";
        public const string RemixStageId = "echo-vault-remix-v1";
        public const int Seed = 1124437154;
        public const int GeneratorVersion = 2;
        public const string SourceBlueprintHash = "b9bdb97495d4106c65166cfe3e2edab8531eff8f5c937957739aac7aca25240f";
        public const string OverrideHash = "bc4d00f1bc792fa288480fd14de8c78f0bff85f9bc6a24c6552c14dd90f8a2da";
        public const string FinalBlueprintHash = "4878e1b4980801068957ee2a95813094a1fe59e7fa2f62609fc8605eb9ca2813";

        public const string RelayKey = "echo.gimmick.relay";
        public const string VaultCoreKey = "echo.gimmick.vault_core";
        public const string ExtractionKey = "echo.gimmick.extraction";
        public const string EmergencyGateKey = "echo.gimmick.emergency_gate";
        public const string LaserGridKey = "echo.gimmick.laser_grid";
        public const string TurretKey = "echo.enemy.turret";
        public const string PatrolOrbKey = "echo.enemy.patrol_orb";
        public const string PowerCellKey = "echo.destructible.power_cell";
        public const string DataCacheKey = "echo.prop.data_cache";

        public const string RelayAStableId = "override:v1:echo-vault-relay-a";
        public const string RelayBStableId = "override:v1:echo-vault-relay-b";
        public const string VaultCoreStableId = "override:v1:echo-vault-vault-core";
        public const string ExtractionStableId = "override:v1:echo-vault-extraction";
        public const string EmergencyGateStableId = "override:v1:echo-vault-emergency-gate";
        public const string DataCacheStableId = "override:v1:echo-vault-data-cache";

        private static readonly Dictionary<string, int> ExpectedCounts =
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { RelayKey, 2 },
                { VaultCoreKey, 1 },
                { ExtractionKey, 1 },
                { EmergencyGateKey, 1 },
                { LaserGridKey, 2 },
                { TurretKey, 3 },
                { PatrolOrbKey, 2 },
                { PowerCellKey, 3 },
                { DataCacheKey, 1 }
            };

        public static IReadOnlyDictionary<string, int> ExpectedContentCounts
        {
            get { return ExpectedCounts; }
        }

        // 대표와 Remix가 공통으로 지원하는 제품 Content Key인지 확인합니다.
        public static bool IsSupportedContentKey(string contentKey)
        {
            return !string.IsNullOrEmpty(contentKey) && ExpectedCounts.ContainsKey(contentKey);
        }

        // LevelMaker 자체 입구·출구 marker를 제품 Content Key 검증에서 제외할지 확인합니다.
        public static bool IsBuiltInContentKey(string contentKey)
        {
            return !string.IsNullOrEmpty(contentKey) &&
                   contentKey.StartsWith("builtin/", StringComparison.Ordinal);
        }
    }
}
