using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEditor;
using UnityEngine;

namespace CodexRemix1.Game.Tests.EditMode
{
    public sealed class M7RemixGenerationEditModeTests
    {
        private const string RepresentativeStagePath =
            "Assets/EchoVaultAuthoring/Stages/EchoVault_M2_BakedStage.asset";

        // 각 Tier가 제한된 seed 재시도 안에서 목표 방 수와 유효한 임무 배치를 생성하는지 검사합니다.
        [TestCase(0, 8)]
        [TestCase(1, 10)]
        [TestCase(2, 12)]
        public void EveryTier_BuildsValidMissionWithinBoundedAttempts(int tier, int minimumRoomCount)
        {
            DungeonStageInstance instance = LoadFirstValid(tier, tier, out RuntimeFixture fixture);
            try
            {
                Assert.That(instance.SourceMode, Is.EqualTo(DungeonStageSourceMode.Procedural));
                Assert.That(instance.BuildMode, Is.EqualTo(DungeonStageBuildMode.RuntimeBuild));
                Assert.That(instance.Blueprint.rooms.Count, Is.GreaterThanOrEqualTo(minimumRoomCount));
                Assert.That(DungeonBlueprintValidator.Validate(instance.Blueprint).IsValid, Is.True);
                Assert.That(EchoVaultRemixMissionPlanner.ValidateBlueprint(
                    instance.Blueprint,
                    EchoVaultRemixTierPreset.ForTier(tier),
                    out string failure), Is.True, failure);
            }
            finally
            {
                fixture.Dispose();
            }
        }

        // 같은 Tier와 RunSeed를 두 번 Build해 최종 hash, Stable ID와 배치가 정확히 같은지 검사합니다.
        [Test]
        public void SameTierAndRunSeed_ProducesIdenticalHashAndPlacements()
        {
            int seed = FindValidSeed(1, 4);
            DungeonStageInstance first = Load(1, seed, out RuntimeFixture firstFixture);
            DungeonStageInstance second = Load(1, seed, out RuntimeFixture secondFixture);
            try
            {
                Assert.That(second.FinalBlueprintHash, Is.EqualTo(first.FinalBlueprintHash));
                CollectionAssert.AreEqual(SpawnSignatures(first.Blueprint), SpawnSignatures(second.Blueprint));
            }
            finally
            {
                secondFixture.Dispose();
                firstFixture.Dispose();
            }
        }

        // 서로 다른 런 인덱스의 유효 seed가 다른 지형 또는 임무 hash를 만드는지 검사합니다.
        [Test]
        public void DifferentRunSeeds_ProduceDifferentBlueprintHashes()
        {
            int firstSeed = FindValidSeed(0, 1);
            int secondSeed = FindValidSeed(0, 2);
            Assert.That(secondSeed, Is.Not.EqualTo(firstSeed));
            DungeonStageInstance first = Load(0, firstSeed, out RuntimeFixture firstFixture);
            DungeonStageInstance second = Load(0, secondSeed, out RuntimeFixture secondFixture);
            try
            {
                Assert.That(second.FinalBlueprintHash, Is.Not.EqualTo(first.FinalBlueprintHash));
            }
            finally
            {
                secondFixture.Dispose();
                firstFixture.Dispose();
            }
        }

        // Core가 후처리에서 seed 같은 불변 생성 메타데이터를 바꾸는 구현을 fail-closed 거부하는지 검사합니다.
        [Test]
        public void CorePostprocessor_RejectsImmutableMetadataMutation()
        {
            DungeonStageDefinition representative = LoadRepresentative();
            RogueDungeonSettings recipe = EchoVaultRemixTierPreset.ForTier(0)
                .CreateRuntimeRecipe(representative.recipe, 1234);
            MetadataMutatingPostprocessor processor = ScriptableObject.CreateInstance<MetadataMutatingPostprocessor>();
            DungeonStageDefinition definition = CreateDefinition(representative, recipe, processor);
            GameObject host = new GameObject("M7_InvalidPostprocess");
            try
            {
                DungeonLoadContext context = new DungeonLoadContext(definition, host.transform, recipe)
                {
                    RunSeed = 1234,
                    RequestId = "metadata-mutation"
                };
                DungeonStageLoadException exception = Assert.Throws<DungeonStageLoadException>(() =>
                    DungeonStageLoader.Load(context));
                Assert.That(exception.ValidationReport.ContainsCode(
                    DungeonStageDefinitionValidationCodes.BlueprintPostprocessFailed), Is.True);
                Assert.That(host.transform.childCount, Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                UnityEngine.Object.DestroyImmediate(definition);
                UnityEngine.Object.DestroyImmediate(processor);
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        // Tier별 10개 고정 런을 실제로 두 번 생성해 닫힌 문 경로와 탈출 시간의 결정성을 검사합니다.
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void M9_TenRunsPerTier_ReproduceClosedGateRouteAndBudget(int tier)
        {
            for (int run = 0; run < 10; run++)
            {
                DungeonStageInstance first = LoadFirstValid(tier, run, out RuntimeFixture firstFixture);
                RuntimeFixture secondFixture = null;
                try
                {
                    DungeonStageInstance second = Load(tier, first.ActiveSeed, out secondFixture);
                    var routes = new EscapeRouteService(first.Blueprint);
                    var repeated = new EscapeRouteService(second.Blueprint);
                    var blocked = new HashSet<Vector2Int>(routes.GateCells.Values);
                    var path = new List<Vector2Int>();
                    var again = new List<Vector2Int>();
                    Assert.That(routes.TryFindPath(routes.CoreCell, blocked, path), Is.True);
                    Assert.That(repeated.TryFindPath(repeated.CoreCell, blocked, again), Is.True);
                    CollectionAssert.AreEqual(path, again);
                    Assert.That(path.All(cell => !blocked.Contains(cell)), Is.True);
                    for (int index = 1; index < path.Count; index++)
                        Assert.That(Mathf.Abs(path[index].x - path[index - 1].x) +
                            Mathf.Abs(path[index].y - path[index - 1].y), Is.EqualTo(1));
                    float duration = EscapeCountdown.CalculateDuration(routes.BaselineDistanceMeters, 6f);
                    Assert.That(duration, Is.EqualTo(EscapeCountdown.CalculateDuration(repeated.BaselineDistanceMeters, 6f)));
                    Assert.That(duration, Is.GreaterThanOrEqualTo(45f));
                    TestContext.WriteLine("M9 tier=" + tier + " run=" + run + " seed=" + first.ActiveSeed +
                        " meters=" + routes.BaselineDistanceMeters + " seconds=" + duration);
                }
                finally { secondFixture?.Dispose(); firstFixture.Dispose(); }
            }
        }

        // 고정 기준 seed에서 한 Tier의 첫 유효 후보를 실제 RuntimeBuild로 찾습니다.
        private static DungeonStageInstance LoadFirstValid(
            int tier,
            int runIndex,
            out RuntimeFixture fixture)
        {
            fixture = null;
            Exception lastFailure = null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                int seed = EchoVaultRunProgression.DeriveCandidateSeed(0x13572468, runIndex, tier, attempt);
                RuntimeFixture candidateFixture = null;
                try
                {
                    DungeonStageInstance instance = Load(tier, seed, out candidateFixture);
                    fixture = candidateFixture;
                    return instance;
                }
                catch (Exception exception)
                {
                    candidateFixture?.Dispose();
                    lastFailure = exception;
                }
            }
            throw new AssertionException("No valid Remix seed was found: " + lastFailure?.Message);
        }

        // 테스트 런 인덱스의 제한 후보 중 실제 Planner 계약을 통과하는 seed를 반환합니다.
        private static int FindValidSeed(int tier, int runIndex)
        {
            for (int attempt = 0; attempt < 6; attempt++)
            {
                int seed = EchoVaultRunProgression.DeriveCandidateSeed(0x24681357, runIndex, tier, attempt);
                RuntimeFixture fixture = null;
                try
                {
                    DungeonStageInstance instance = Load(tier, seed, out fixture);
                    int activeSeed = instance.ActiveSeed;
                    fixture.Dispose();
                    return activeSeed;
                }
                catch (DungeonStageLoadException)
                {
                    fixture?.Dispose();
                }
            }
            Assert.Fail("No valid deterministic seed for tier " + tier + " run " + runIndex + ".");
            return 0;
        }

        // 실제 Content Catalog까지 거치는 Procedural RuntimeBuild fixture를 생성합니다.
        private static DungeonStageInstance Load(int tier, int seed, out RuntimeFixture fixture)
        {
            DungeonStageDefinition representative = LoadRepresentative();
            EchoVaultRemixTierPreset preset = EchoVaultRemixTierPreset.ForTier(tier);
            RogueDungeonSettings recipe = preset.CreateRuntimeRecipe(representative.recipe, seed);
            EchoVaultRemixMissionPlanner planner = EchoVaultRemixMissionPlanner.Create(preset);
            DungeonStageDefinition definition = CreateDefinition(representative, recipe, planner);
            GameObject host = new GameObject("M7_Remix_Tier_" + tier + "_Seed_" + seed);
            fixture = new RuntimeFixture(host, definition, planner, recipe);
            DungeonLoadContext context = new DungeonLoadContext(definition, host.transform, recipe)
            {
                RunSeed = seed,
                RequestId = "tier-" + tier,
                BlueprintPostprocessorOverride = planner
            };
            return DungeonStageLoader.Load(context);
        }

        // 대표 Catalog를 공유하고 Saved/Baked 참조가 없는 런타임 Remix Definition을 만듭니다.
        private static DungeonStageDefinition CreateDefinition(
            DungeonStageDefinition representative,
            RogueDungeonSettings recipe,
            ScriptableObject processor)
        {
            DungeonStageDefinition definition = ScriptableObject.CreateInstance<DungeonStageDefinition>();
            definition.stageId = EchoVaultStageContract.RemixStageId;
            definition.sourceMode = DungeonStageSourceMode.Procedural;
            definition.buildMode = DungeonStageBuildMode.RuntimeBuild;
            definition.recipe = recipe;
            definition.seedPolicy = DungeonStageSeedPolicy.RunSeed;
            definition.generatorVersion = DungeonGeneratorVersions.StableV2;
            definition.contentCatalog = representative.contentCatalog;
            definition.missingContentPolicy = DungeonMissingContentPolicy.Error;
            definition.blueprintPostprocessor = processor;
            definition.loadOnPlay = false;
            return definition;
        }

        // 프로젝트의 현재 대표 StageDefinition과 공유 Recipe 참조를 읽습니다.
        private static DungeonStageDefinition LoadRepresentative()
        {
            DungeonStageDefinition definition =
                AssetDatabase.LoadAssetAtPath<DungeonStageDefinition>(RepresentativeStagePath);
            Assert.That(definition, Is.Not.Null);
            Assert.That(definition.recipe, Is.Not.Null);
            return definition;
        }

        // Stable ID 순서로 Content Key·셀·회전을 직렬화해 배치 결정을 비교합니다.
        private static string[] SpawnSignatures(DungeonBlueprint blueprint)
        {
            return blueprint.spawns
                .Where(spawn => spawn != null)
                .OrderBy(spawn => spawn.spawnId, StringComparer.Ordinal)
                .Select(spawn => spawn.spawnId + "|" + spawn.contentKey + "|" +
                    spawn.cell.x + "," + spawn.cell.y + "|" + spawn.yawDegrees)
                .ToArray();
        }

        private sealed class RuntimeFixture : IDisposable
        {
            private readonly GameObject host;
            private readonly UnityEngine.Object[] assets;

            // 한 테스트 Build가 소유한 GameObject와 런타임 ScriptableObject를 보관합니다.
            public RuntimeFixture(GameObject hostObject, params UnityEngine.Object[] runtimeAssets)
            {
                host = hostObject;
                assets = runtimeAssets;
            }

            // 동적 Mesh와 모든 런타임 자산을 다음 테스트 전에 즉시 제거합니다.
            public void Dispose()
            {
                if (host != null)
                    UnityEngine.Object.DestroyImmediate(host);
                for (int index = 0; index < assets.Length; index++)
                {
                    if (assets[index] != null)
                        UnityEngine.Object.DestroyImmediate(assets[index]);
                }
            }
        }
    }

    public sealed class MetadataMutatingPostprocessor : ScriptableObject, IDungeonBlueprintPostprocessor
    {
        // Core 불변식 회귀 검사를 위해 입력 Blueprint의 seed만 의도적으로 변경합니다.
        public DungeonBlueprint Process(
            DungeonBlueprint source,
            DungeonBlueprintPostprocessContext context)
        {
            source.seed++;
            return source;
        }
    }
}
