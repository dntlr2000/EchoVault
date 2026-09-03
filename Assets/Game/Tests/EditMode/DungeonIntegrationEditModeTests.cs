using System;
using System.Collections.Generic;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEditor;
using UnityEngine;

namespace CodexRemix1.Game.Tests.EditMode
{
    public sealed class DungeonIntegrationEditModeTests
    {
        private const string StagePath =
            "Assets/EchoVaultAuthoring/Stages/EchoVault_M2_BakedStage.asset";

        // imported 대표 StageDefinition을 에셋 경로에서 읽습니다.
        private static DungeonStageDefinition LoadStage()
        {
            DungeonStageDefinition stage =
                AssetDatabase.LoadAssetAtPath<DungeonStageDefinition>(StagePath);
            Assert.That(stage, Is.Not.Null);
            return stage;
        }

        // imported Definition의 ID, 모드, seed, 버전과 hash가 handoff 계약과 일치하는지 검증합니다.
        [Test]
        public void ImportedStageDefinition_MatchesHandoffContract()
        {
            DungeonStageDefinition stage = LoadStage();
            Assert.That(stage.stageId, Is.EqualTo(EchoVaultStageContract.StageId));
            Assert.That(stage.sourceMode, Is.EqualTo(DungeonStageSourceMode.SavedBlueprint));
            Assert.That(stage.buildMode, Is.EqualTo(DungeonStageBuildMode.BakedPrefab));
            Assert.That(stage.fixedSeed, Is.EqualTo(EchoVaultStageContract.Seed));
            Assert.That(stage.generatorVersion, Is.EqualTo(EchoVaultStageContract.GeneratorVersion));
            Assert.That(stage.missingContentPolicy, Is.EqualTo(DungeonMissingContentPolicy.Error));
            Assert.That(stage.bakeManifest.sourceBlueprintHash, Is.EqualTo(EchoVaultStageContract.SourceBlueprintHash));
            Assert.That(stage.bakeManifest.overrideHash, Is.EqualTo(EchoVaultStageContract.OverrideHash));
            Assert.That(stage.bakeManifest.finalBlueprintHash, Is.EqualTo(EchoVaultStageContract.FinalBlueprintHash));
        }

        // 새 handoff의 공간 크기와 16개 기존 Stable ID의 cell·실제 Baked Transform 배치를 함께 검사합니다.
        [Test]
        public void RebakedGeometryAndPlacements_MatchHandoff()
        {
            DungeonStageDefinition stage = LoadStage();
            DungeonBlueprint blueprint = LoadFinalBlueprint(stage);
            Assert.That(blueprint.grid.width, Is.EqualTo(41));
            Assert.That(blueprint.grid.depth, Is.EqualTo(40));
            Assert.That(blueprint.grid.cellSize, Is.EqualTo(3f));
            Assert.That(blueprint.grid.wallHeight, Is.EqualTo(3.01f).Within(0.0001f));
            Assert.That(blueprint.rooms.Count, Is.EqualTo(10));
            Assert.That(blueprint.cells.Count, Is.EqualTo(446));
            Dictionary<string, Vector2Int> expected = new Dictionary<string, Vector2Int>(StringComparer.Ordinal)
            {
                { "relay-a", new Vector2Int(22, 28) },
                { "relay-b", new Vector2Int(36, 15) },
                { "vault-core", new Vector2Int(33, 32) },
                { "extraction", new Vector2Int(14, 26) },
                { "emergency-gate", new Vector2Int(20, 9) },
                { "laser-grid-a", new Vector2Int(23, 14) },
                { "laser-grid-b", new Vector2Int(23, 13) },
                { "turret-relay-a", new Vector2Int(23, 28) },
                { "turret-relay-b", new Vector2Int(35, 15) },
                { "turret-vault", new Vector2Int(31, 32) },
                { "patrol-orb-hub", new Vector2Int(8, 9) },
                { "patrol-orb-support", new Vector2Int(23, 20) },
                { "power-cell-relay-a", new Vector2Int(21, 28) },
                { "power-cell-relay-b", new Vector2Int(37, 15) },
                { "power-cell-support", new Vector2Int(23, 21) },
                { "data-cache", new Vector2Int(7, 26) }
            };
            DungeonSpawnIdentity[] identities = stage.bakedPrefab.GetComponentsInChildren<DungeonSpawnIdentity>(true);
            foreach (KeyValuePair<string, Vector2Int> placement in expected)
            {
                string stableId = "override:v1:echo-vault-" + placement.Key;
                DungeonSpawnRecord spawn = blueprint.spawns.Find(item => item.spawnId == stableId);
                DungeonSpawnIdentity identity = Array.Find(identities, item => item.SpawnId == stableId);
                Assert.That(spawn, Is.Not.Null, stableId);
                Assert.That(identity, Is.Not.Null, stableId);
                Assert.That(spawn.cell, Is.EqualTo(placement.Value), stableId);
                Assert.That(identity.ContentKey, Is.EqualTo(spawn.contentKey), stableId);
                Vector3 bakedPosition = stage.bakedPrefab.transform.InverseTransformPoint(identity.transform.position);
                Assert.That(Vector3.Distance(bakedPosition, spawn.localPosition), Is.LessThan(0.001f), stableId);
                Quaternion bakedRotation = Quaternion.Inverse(stage.bakedPrefab.transform.rotation) * identity.transform.rotation;
                Assert.That(Quaternion.Angle(bakedRotation, Quaternion.Euler(spawn.pitchDegrees, spawn.yawDegrees, spawn.rollDegrees)),
                    Is.LessThan(0.01f), stableId);
                if (stableId == EchoVaultStageContract.EmergencyGateStableId)
                {
                    Assert.That(spawn.localPosition, Is.EqualTo(new Vector3(0f, 0f, -31.5f)));
                    Assert.That(spawn.yawDegrees, Is.EqualTo(90f));
                }
            }
        }

        // 비상문 셀을 제외해도 필수 목표가 연결되는지 검사하며 물리 문짝 통과 검증과 구분합니다.
        [Test]
        public void RebakedFloorGraph_PreservesAlternateRouteWhenGateCellIsBlocked()
        {
            DungeonBlueprint blueprint = LoadFinalBlueprint(LoadStage());
            DungeonSpawnRecord gate = blueprint.spawns.Find(item => item.spawnId == EchoVaultStageContract.EmergencyGateStableId);
            Dictionary<Vector2Int, int> open = MeasureFloorDistances(blueprint, blueprint.entrance, null);
            Dictionary<Vector2Int, int> closed = MeasureFloorDistances(blueprint, blueprint.entrance, gate.cell);
            Assert.That(open.Count, Is.EqualTo(446));
            Assert.That(closed.Count, Is.EqualTo(445));
            foreach (DungeonSpawnRecord spawn in blueprint.spawns)
            {
                if (spawn.spawnId != gate.spawnId)
                    Assert.That(closed.ContainsKey(spawn.cell), Is.True, spawn.spawnId);
            }
            Vector2Int core = blueprint.spawns.Find(item => item.spawnId == EchoVaultStageContract.VaultCoreStableId).cell;
            Vector2Int extraction = blueprint.spawns.Find(item => item.spawnId == EchoVaultStageContract.ExtractionStableId).cell;
            int openDistance = MeasureFloorDistances(blueprint, core, null)[extraction];
            int closedDistance = MeasureFloorDistances(blueprint, core, gate.cell)[extraction];
            Assert.That(openDistance, Is.EqualTo(73));
            Assert.That(closedDistance, Is.EqualTo(89));
            Assert.That((closedDistance - openDistance) * blueprint.grid.cellSize, Is.EqualTo(48f),
                "H-05: opening the gate must offer a meaningful shortcut, not an adjacent parallel passage.");
        }

        // Stable ID·seed가 같아도 재배치 이전 final hash의 저장 상태를 새 Stage에 적용하지 않습니다.
        [TestCase(42639, "e4883b5c929b79cb5fe38138492b2b8ba0c8a6de2a74c167520510bb9c09d838")]
        [TestCase(1124437154, "1b4e8c99951d0f1014d8f88549d583cb6fc6dc34a68d04adae36ddc3ad9862c9")]
        public void PreviousStageRunState_IsRejectedOnRebakedStage(int previousSeed, string previousHash)
        {
            GameObject host = new GameObject("M2_LegacyRunStateRejection");
            try
            {
                DungeonRunState legacy = new DungeonRunState
                {
                    stageId = EchoVaultStageContract.StageId,
                    sourceMode = DungeonStageSourceMode.SavedBlueprint,
                    runSeed = previousSeed,
                    finalBlueprintHash = previousHash
                };
                legacy.AddRemovedSpawn("override:v1:echo-vault-turret-vault");
                DungeonLoadContext context = new DungeonLoadContext(LoadStage(), host.transform) { RunState = legacy };
                Assert.That(context.RunStateMismatchPolicy, Is.EqualTo(DungeonRunStateHashMismatchPolicy.Reject));
                Assert.Throws<DungeonStageLoadException>(() => DungeonStageLoader.Load(context));
                Assert.That(host.transform.childCount, Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        // 원본 Saved Blueprint에 현재 Override를 적용하고 검증된 최종 논리 배치를 반환합니다.
        private static DungeonBlueprint LoadFinalBlueprint(DungeonStageDefinition stage)
        {
            DungeonStageOverrideApplyResult applied = DungeonStageOverrideApplier.Apply(stage.savedBlueprint, stage.stageOverrides);
            Assert.That(applied.IsValid, Is.True);
            return applied.FinalBlueprint;
        }

        // 선택적으로 한 셀을 제외한 4방향 바닥 연결 그래프에서 최단 셀 거리를 계산합니다.
        private static Dictionary<Vector2Int, int> MeasureFloorDistances(
            DungeonBlueprint blueprint, Vector2Int start, Vector2Int? blockedCell)
        {
            HashSet<Vector2Int> floor = new HashSet<Vector2Int>();
            foreach (DungeonCellRecord cell in blueprint.cells)
            {
                if ((cell.flags & DungeonCellFlags.Floor) != 0)
                    floor.Add(cell.coordinate);
            }
            Dictionary<Vector2Int, int> distances = new Dictionary<Vector2Int, int> { { start, 0 } };
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int next = current + direction;
                    if (!floor.Contains(next) || distances.ContainsKey(next) ||
                        (blockedCell.HasValue && next == blockedCell.Value))
                        continue;
                    distances.Add(next, distances[current] + 1);
                    queue.Enqueue(next);
                }
            }
            return distances;
        }

        // Bake manifest가 imported source·Override·Prefab 참조에 대해 유효한지 검증합니다.
        [Test]
        public void ImportedBakeManifest_IsCurrentAndValid()
        {
            DungeonStageDefinition stage = LoadStage();
            DungeonValidationReport report = DungeonBakeManifestValidator.Validate(
                stage.bakeManifest,
                stage.savedBlueprint,
                stage.bakedPrefab,
                stage.stageOverrides);
            Assert.That(report.IsValid, Is.True);
        }

        // 같은 Saved Baked Definition을 두 번 로드해 hash와 Stable ID 집합이 동일한지 검증합니다.
        [Test]
        public void BakedStageRepeatedLoad_PreservesHashAndStableIds()
        {
            DungeonStageDefinition stage = LoadStage();
            GameObject firstHost = new GameObject("M2_FirstLoad");
            GameObject secondHost = new GameObject("M2_SecondLoad");
            try
            {
                DungeonStageInstance first = DungeonStageLoader.Load(
                    new DungeonLoadContext(stage, firstHost.transform));
                DungeonStageInstance second = DungeonStageLoader.Load(
                    new DungeonLoadContext(stage, secondHost.transform));
                Assert.That(first.FinalBlueprintHash, Is.EqualTo(EchoVaultStageContract.FinalBlueprintHash));
                Assert.That(second.FinalBlueprintHash, Is.EqualTo(first.FinalBlueprintHash));
                CollectionAssert.AreEquivalent(CollectStableIds(first), CollectStableIds(second));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(firstHost);
                UnityEngine.Object.DestroyImmediate(secondHost);
            }
        }

        // Binder가 16개 제품 spawn을 정확히 한 번씩 M1 컴포넌트에 연결하는지 검증합니다.
        [Test]
        public void ContentBinder_BindsExactCountsAndIsIdempotent()
        {
            DungeonStageDefinition stage = LoadStage();
            GameObject missionRoot = new GameObject("M2_TestMission");
            GameObject generatorRoot = new GameObject("M2_TestGenerator");
            try
            {
                missionRoot.AddComponent<MissionDirector>().ConfigureRequiredRelays(2);
                RogueDungeonGenerator generator = generatorRoot.AddComponent<RogueDungeonGenerator>();
                generator.stageDefinition = stage;
                generator.LoadStageDefinition();
                DungeonContentBinder binder = generatorRoot.AddComponent<DungeonContentBinder>();
                binder.Configure(generator);

                DungeonContentBindingReport first = binder.Bind(generator.CurrentStageInstance);
                DungeonContentBindingReport second = binder.Bind(generator.CurrentStageInstance);
                Assert.That(first.IsValid, Is.True, first.ToString());
                Assert.That(second.IsValid, Is.True, second.ToString());
                Assert.That(second.BoundObjectCount, Is.EqualTo(16));
                Assert.That(binder.StableIdentityCount, Is.EqualTo(18));

                DungeonSpawnIdentity relayA = binder.FindByStableId(EchoVaultStageContract.RelayAStableId);
                DungeonSpawnIdentity relayB = binder.FindByStableId(EchoVaultStageContract.RelayBStableId);
                Assert.That(relayA.GetComponents<RelayGimmick>().Length, Is.EqualTo(1));
                Assert.That(relayB.GetComponents<RelayGimmick>().Length, Is.EqualTo(1));
                Assert.That(relayA.GetComponent<RelayGimmick>().RelayId, Is.EqualTo(relayA.SpawnId));
                Assert.That(relayB.GetComponent<RelayGimmick>().RelayId, Is.EqualTo(relayB.SpawnId));

                DungeonSpawnIdentity emergencyGate =
                    binder.FindByStableId(EchoVaultStageContract.EmergencyGateStableId);
                DungeonSpawnIdentity dataCache =
                    binder.FindByStableId(EchoVaultStageContract.DataCacheStableId);
                Assert.That(emergencyGate, Is.Not.Null);
                Assert.That(emergencyGate.GetComponent<VaultDoor>().IsEmergencyGate, Is.True);
                Assert.That(emergencyGate.GetComponent<VaultDoor>().IsOpen, Is.False);
                Assert.That(dataCache, Is.Not.Null);
                Assert.That(dataCache.GetComponent<NoraDataCache>().StableId, Is.EqualTo(dataCache.SpawnId));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(generatorRoot);
                UnityEngine.Object.DestroyImmediate(missionRoot);
            }
        }

        // Stage Blueprint의 모든 spawn Stable ID를 문자열 집합으로 수집합니다.
        private static HashSet<string> CollectStableIds(DungeonStageInstance instance)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < instance.Blueprint.spawns.Count; i++)
            {
                DungeonSpawnRecord spawn = instance.Blueprint.spawns[i];
                Assert.That(spawn, Is.Not.Null);
                Assert.That(ids.Add(spawn.spawnId), Is.True, "Duplicate Stable ID: " + spawn.spawnId);
            }
            return ids;
        }
    }
}
