using System;
using System.Collections.Generic;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class DungeonContentBinder : MonoBehaviour
    {
        [SerializeField] private RogueDungeonGenerator generator;

        private readonly Dictionary<string, DungeonSpawnIdentity> identitiesByStableId =
            new Dictionary<string, DungeonSpawnIdentity>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<DungeonSpawnIdentity>> identitiesByContentKey =
            new Dictionary<string, List<DungeonSpawnIdentity>>(StringComparer.Ordinal);
        private float threatHealthMultiplier = 1f;

        public DungeonContentBindingReport LastReport { get; private set; }
        public int StableIdentityCount { get { return identitiesByStableId.Count; } }

        // Scene Builder나 Bootstrap이 이 바인더가 사용할 Generator를 지정하게 합니다.
        public void Configure(RogueDungeonGenerator stageGenerator)
        {
            generator = stageGenerator;
        }

        // Baked Stage의 Stable ID와 Content Key를 검증하고 M1 게임플레이 컴포넌트로 연결합니다.
        public DungeonContentBindingReport Bind(DungeonStageInstance stageInstance)
        {
            return Bind(stageInstance, EchoVaultStageContract.ExpectedContentCounts, 1f);
        }

        // 고정 대표 또는 Remix Tier의 명시적 수량·체력 계약으로 Stage 콘텐츠를 연결합니다.
        public DungeonContentBindingReport Bind(
            DungeonStageInstance stageInstance,
            IReadOnlyDictionary<string, int> expectedCounts,
            float healthMultiplier)
        {
            identitiesByStableId.Clear();
            identitiesByContentKey.Clear();
            LastReport = new DungeonContentBindingReport();
            threatHealthMultiplier = Mathf.Max(1f, healthMultiplier);
            if (stageInstance == null || stageInstance.Root == null)
            {
                LastReport.AddError("Stage instance or root is missing.");
                return LastReport;
            }
            if (generator == null)
                generator = stageInstance.Root.GetComponentInParent<RogueDungeonGenerator>();
            if (generator == null)
            {
                LastReport.AddError("RogueDungeonGenerator is missing.");
                return LastReport;
            }

            DungeonSpawnIdentity[] identities =
                stageInstance.Root.GetComponentsInChildren<DungeonSpawnIdentity>(true);
            Array.Sort(identities, CompareStableIds);
            for (int i = 0; i < identities.Length; i++)
                BindIdentity(identities[i], LastReport);
            ValidateExpectedCounts(LastReport, expectedCounts);
            return LastReport;
        }

        // Stable ID에 해당하는 현재 Baked Stage 인스턴스를 반환합니다.
        public DungeonSpawnIdentity FindByStableId(string stableId)
        {
            DungeonSpawnIdentity identity;
            return identitiesByStableId.TryGetValue(stableId ?? string.Empty, out identity)
                ? identity
                : null;
        }

        // 지정 Content Key에 연결된 현재 Stage 인스턴스들을 반환합니다.
        public IReadOnlyList<DungeonSpawnIdentity> FindByContentKey(string contentKey)
        {
            List<DungeonSpawnIdentity> identities;
            return identitiesByContentKey.TryGetValue(contentKey ?? string.Empty, out identities)
                ? identities
                : Array.Empty<DungeonSpawnIdentity>();
        }

        // Stable ID 문자열 순서로 바인딩해 실행·테스트 순서를 결정적으로 유지합니다.
        private static int CompareStableIds(DungeonSpawnIdentity left, DungeonSpawnIdentity right)
        {
            return string.CompareOrdinal(
                left != null ? left.SpawnId : string.Empty,
                right != null ? right.SpawnId : string.Empty);
        }

        // 단일 Stable spawn을 등록하고 Content Key에 맞는 게임플레이 구성을 적용합니다.
        private void BindIdentity(
            DungeonSpawnIdentity identity,
            DungeonContentBindingReport report)
        {
            if (identity == null || string.IsNullOrWhiteSpace(identity.SpawnId))
            {
                report.AddError("A spawn identity is missing its Stable ID.");
                return;
            }
            if (identitiesByStableId.ContainsKey(identity.SpawnId))
            {
                report.AddError("Duplicate Stable ID: " + identity.SpawnId);
                return;
            }
            identitiesByStableId.Add(identity.SpawnId, identity);

            if (EchoVaultStageContract.IsBuiltInContentKey(identity.ContentKey))
                return;
            if (!EchoVaultStageContract.IsSupportedContentKey(identity.ContentKey))
            {
                report.AddError("Unsupported Content Key: " + identity.ContentKey);
                return;
            }

            List<DungeonSpawnIdentity> byKey;
            if (!identitiesByContentKey.TryGetValue(identity.ContentKey, out byKey))
            {
                byKey = new List<DungeonSpawnIdentity>();
                identitiesByContentKey.Add(identity.ContentKey, byKey);
            }
            byKey.Add(identity);

            try
            {
                ApplyGameplayBinding(identity);
                report.RecordBound(identity.ContentKey);
            }
            catch (Exception exception)
            {
                report.AddError(identity.SpawnId + ": " + exception.Message);
            }
        }

        // 제품 계약의 모든 Content Key가 정확한 수량으로 연결됐는지 확인합니다.
        private static void ValidateExpectedCounts(
            DungeonContentBindingReport report,
            IReadOnlyDictionary<string, int> expectedCounts)
        {
            if (expectedCounts == null)
            {
                report.AddError("Expected Content Key counts are missing.");
                return;
            }
            foreach (KeyValuePair<string, int> expected in expectedCounts)
            {
                int actual = report.CountFor(expected.Key);
                if (actual != expected.Value)
                {
                    report.AddError(
                        expected.Key + " count mismatch: expected=" +
                        expected.Value + " actual=" + actual);
                }
            }
        }

        // Content Key별 M1 컴포넌트와 런 상태 수명 어댑터를 Stable spawn 루트에 추가합니다.
        private void ApplyGameplayBinding(DungeonSpawnIdentity identity)
        {
            GameObject target = identity.gameObject;
            switch (identity.ContentKey)
            {
                case EchoVaultStageContract.RelayKey:
                    HeroAssetLibrary.Attach(target, HeroAssetKind.PowerRelay);
                    EnsureComponent<ScanTarget>(target);
                    EnsureComponent<RelayGimmick>(target).ConfigureRelayId(identity.SpawnId);
                    break;
                case EchoVaultStageContract.VaultCoreKey:
                    HeroVisualController coreVisual = HeroAssetLibrary.Attach(target, HeroAssetKind.EchoCore);
                    EnsureComponent<ScanTarget>(target);
                    EnsureComponent<VaultCoreObjective>(target).ConfigureVisual(coreVisual.RequirePart("CoreRotor"));
                    break;
                case EchoVaultStageContract.ExtractionKey:
                    EnsureTriggerCollider(target, new Vector3(3f, 1.5f, 3f));
                    EnsureComponent<ExtractionZone>(target);
                    break;
                case EchoVaultStageContract.EmergencyGateKey:
                    HeroVisualController gateVisual = HeroAssetLibrary.Attach(target, HeroAssetKind.EmergencyGate);
                    EnsureComponent<ScanTarget>(target);
                    VaultDoor gate = EnsureComponent<VaultDoor>(target);
                    gate.ConfigureMovingPanel(gateVisual.RequirePart("Panel"), Vector3.up * 2.9f);
                    gate.ConfigureRetractingVisual(gateVisual.RequirePart("ShutterVisual"));
                    gate.ConfigureAsEmergencyGate();
                    break;
                case EchoVaultStageContract.LaserGridKey:
                    EnsureTriggerCollider(target, new Vector3(3.4f, 1.2f, 0.7f));
                    EnsureComponent<ScanTarget>(target);
                    EnsureComponent<LaserGrid>(target);
                    break;
                case EchoVaultStageContract.TurretKey:
                    HeroVisualController turretVisual = HeroAssetLibrary.Attach(target, HeroAssetKind.SecurityTurret);
                    BindDamageableEnemy(identity, 80f * threatHealthMultiplier, true);
                    EnsureAimLine(target);
                    EnsureComponent<SecurityTurret>(target).ConfigureVisual(turretVisual.RequirePart("Head"));
                    break;
                case EchoVaultStageContract.PatrolOrbKey:
                    BindDamageableEnemy(identity, 55f * threatHealthMultiplier, true);
                    PatrolOrb orb = EnsureComponent<PatrolOrb>(target);
                    orb.ConfigurePatrol(
                        identity.SpawnId.EndsWith("support", StringComparison.Ordinal)
                            ? Vector3.forward
                            : Vector3.right,
                        3f);
                    break;
                case EchoVaultStageContract.PowerCellKey:
                    HeroAssetLibrary.Attach(target, HeroAssetKind.PowerCell);
                    BindDamageableEnemy(identity, 38f * threatHealthMultiplier, false);
                    EnsureComponent<ExplosivePowerCell>(target);
                    break;
                case EchoVaultStageContract.DataCacheKey:
                    HeroAssetLibrary.Attach(target, HeroAssetKind.DataCache);
                    EnsureComponent<ScanTarget>(target);
                    EnsureComponent<NoraDataCache>(target).ConfigureStableId(identity.SpawnId);
                    break;
                default:
                    throw new InvalidOperationException("No binding exists for " + identity.ContentKey);
            }
        }

        // Enemy 또는 Destructible에 피해·스캔과 Stable ID 제거 기록을 연결합니다.
        private void BindDamageableEnemy(
            DungeonSpawnIdentity identity,
            float health,
            bool isEnemy)
        {
            GameObject target = identity.gameObject;
            DamageReceiver receiver = EnsureComponent<DamageReceiver>(target);
            receiver.Configure(health, false, true);
            EnsureComponent<ScanTarget>(target);
            DungeonSpawnLifecycle lifecycle = EnsureComponent<DungeonSpawnLifecycle>(target);
            lifecycle.Configure(generator, identity, receiver);
            if (!isEnemy && identity.Category != DungeonSpawnCategory.Destructible)
                throw new InvalidOperationException("Power cell category is not Destructible.");
            if (isEnemy && identity.Category != DungeonSpawnCategory.Enemy)
                throw new InvalidOperationException("Enemy Content Key has a non-Enemy category.");
        }

        // Trigger가 필요한 콘텐츠 루트에 독립 BoxCollider를 만들고 크기를 설정합니다.
        private static BoxCollider EnsureTriggerCollider(GameObject target, Vector3 size)
        {
            BoxCollider collider = target.GetComponent<BoxCollider>();
            if (collider == null)
                collider = target.AddComponent<BoxCollider>();
            collider.center = Vector3.up * (size.y * 0.5f);
            collider.size = size;
            collider.isTrigger = true;
            collider.enabled = true;
            return collider;
        }

        // 바인딩 대상에 컴포넌트가 없을 때만 새 인스턴스를 추가합니다.
        private static T EnsureComponent<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        // 감시 포탑이 기존 M1 예고 로직에 사용할 붉은 LineRenderer를 준비합니다.
        private static void EnsureAimLine(GameObject target)
        {
            LineRenderer line = target.GetComponent<LineRenderer>();
            if (line == null)
                line = target.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = 0.06f;
            line.endWidth = 0.03f;
            line.startColor = Color.red;
            line.endColor = new Color(1f, 0.1f, 0.1f, 0.25f);
            line.enabled = false;
        }
    }
}
