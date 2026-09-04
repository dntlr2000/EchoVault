using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEditor;
using UnityEngine;

namespace CodexRemix1.Game.Tests.EditMode
{
    public sealed class M8EnvironmentArtEditModeTests
    {
        private const string StagePath =
            "Assets/EchoVaultAuthoring/Stages/EchoVault_M2_BakedStage.asset";
        private const string ProfilePath =
            "Assets/Game/Resources/Environment/M8/EchoVault_M8_Environment.asset";

        // 7종 Model Prefab Variant가 3m 모듈 치수·재질·시각 전용 계약을 만족하는지 검사합니다.
        [Test]
        public void EnvironmentKit_UsesReviewedScaleMaterialsAndNoGameplayComponents()
        {
            EchoVaultEnvironmentArtProfile profile = LoadProfile();
            Assert.DoesNotThrow(profile.ValidateOrThrow);
            Assert.That(profile.ProfileVersion, Is.EqualTo(1));
            Assert.That(profile.Variants.Count, Is.EqualTo(7));
            Assert.That(profile.FloorMaterial.shader.name, Is.EqualTo("Universal Render Pipeline/Simple Lit"));
            Assert.That(profile.WallMaterial.shader.name, Is.EqualTo("Universal Render Pipeline/Simple Lit"));
            Assert.That(profile.FloorMaterial.enableInstancing, Is.False);
            Assert.That(profile.WallMaterial.enableInstancing, Is.False);
            Assert.That(profile.FloorMaterial.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(profile.FloorMaterial.GetTexture("_BumpMap"), Is.Not.Null);
            Assert.That(profile.WallMaterial.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(profile.WallMaterial.GetTexture("_BumpMap"), Is.Not.Null);

            foreach (EchoVaultDecorationVariant variant in profile.Variants)
            {
                Assert.That(PrefabUtility.GetPrefabAssetType(variant.Prefab), Is.EqualTo(PrefabAssetType.Variant), variant.VariantId);
                Assert.That(variant.Prefab.transform.localPosition, Is.EqualTo(Vector3.zero), variant.VariantId);
                Assert.That(Quaternion.Angle(variant.Prefab.transform.localRotation, Quaternion.identity), Is.LessThan(0.01f), variant.VariantId);
                Assert.That(variant.Prefab.transform.localScale, Is.EqualTo(Vector3.one), variant.VariantId);
                Assert.That(variant.Prefab.GetComponentsInChildren<Collider>(true), Is.Empty, variant.VariantId);
                Assert.That(variant.Prefab.GetComponentsInChildren<Light>(true), Is.Empty, variant.VariantId);
                Renderer[] renderers = variant.Prefab.GetComponentsInChildren<Renderer>(true);
                Assert.That(renderers, Is.Not.Empty, variant.VariantId);
                Assert.That(renderers.SelectMany(renderer => renderer.sharedMaterials), Has.None.Null, variant.VariantId);

                Bounds bounds = CalculatePrefabBounds(variant.Prefab);
                if (variant.Placement == EchoVaultDecorationPlacement.Wall)
                {
                    Assert.That(bounds.size.x, Is.LessThanOrEqualTo(2.5f), variant.VariantId);
                    Assert.That(bounds.size.y, Is.LessThanOrEqualTo(2.5f), variant.VariantId);
                    Assert.That(bounds.size.z, Is.LessThanOrEqualTo(0.36f), variant.VariantId);
                }
                else if (variant.Placement == EchoVaultDecorationPlacement.RoomEdge)
                {
                    Assert.That(bounds.size.x, Is.LessThanOrEqualTo(1.6f), variant.VariantId);
                    Assert.That(bounds.size.z, Is.LessThanOrEqualTo(0.9f), variant.VariantId);
                }
                else
                {
                    Assert.That(bounds.size.x, Is.LessThanOrEqualTo(2.5f), variant.VariantId);
                    Assert.That(bounds.size.y, Is.LessThanOrEqualTo(0.09f), variant.VariantId);
                    Assert.That(bounds.size.z, Is.LessThanOrEqualTo(2.5f), variant.VariantId);
                }
            }
        }

        // 대표 Blueprint의 셀 직렬화 순서가 달라도 장식 ID·Variant·Transform과 서명이 동일한지 검사합니다.
        [Test]
        public void DecorationPlan_IsDeterministicAndDoesNotMutateBlueprintContract()
        {
            EchoVaultEnvironmentArtProfile profile = LoadProfile();
            DungeonBlueprint blueprint = LoadRepresentativeBlueprint();
            string originalHash = blueprint.blueprintHash;
            string[] originalSpawnIds = blueprint.spawns.Select(spawn => spawn.spawnId).ToArray();

            EchoVaultDecorationPlan first = EchoVaultDecorationPlanner.CreatePlan(blueprint, profile);
            DungeonBlueprint reordered = blueprint.DeepClone();
            reordered.cells.Reverse();
            EchoVaultDecorationPlan second = EchoVaultDecorationPlanner.CreatePlan(reordered, profile);

            Assert.That(first.Entries.Count, Is.GreaterThan(20));
            Assert.That(first.Entries.Count, Is.LessThanOrEqualTo(profile.MaximumDecorationCount));
            Assert.That(first.Entries.Select(entry => entry.DecorationId).Distinct(StringComparer.Ordinal).Count(),
                Is.EqualTo(first.Entries.Count));
            Assert.That(first.Entries.Any(entry => entry.Placement == EchoVaultDecorationPlacement.Wall), Is.True);
            Assert.That(first.Entries.Any(entry => entry.Placement == EchoVaultDecorationPlacement.RoomEdge), Is.True);
            Assert.That(first.Entries.Any(entry => entry.Placement == EchoVaultDecorationPlacement.FloorInset), Is.True);
            Assert.That(second.Signature, Is.EqualTo(first.Signature));
            CollectionAssert.AreEqual(
                first.Entries.Select(SerializeEntry).ToArray(),
                second.Entries.Select(SerializeEntry).ToArray());
            Assert.That(blueprint.blueprintHash, Is.EqualTo(originalHash));
            CollectionAssert.AreEqual(originalSpawnIds, blueprint.spawns.Select(spawn => spawn.spawnId).ToArray());
        }

        // gameplay spawn·입구·출구 여유 셀과 복도를 모든 입체·바닥 장식에서 제외하는지 검사합니다.
        [Test]
        public void DecorationPlan_ReservesGameplayClearanceAndRoomOnlyPlacement()
        {
            EchoVaultEnvironmentArtProfile profile = LoadProfile();
            DungeonBlueprint blueprint = LoadRepresentativeBlueprint();
            EchoVaultDecorationPlan plan = EchoVaultDecorationPlanner.CreatePlan(blueprint, profile);
            var roomByCell = blueprint.cells
                .Where(cell => cell != null)
                .ToDictionary(cell => cell.coordinate, cell => cell.roomId);

            foreach (EchoVaultDecorationPlanEntry entry in plan.Entries)
            {
                Assert.That(roomByCell.TryGetValue(entry.Cell, out string roomId), Is.True, entry.DecorationId);
                Assert.That(roomId, Is.Not.Empty, entry.DecorationId + " must remain inside a room.");
                Assert.That(ChebyshevDistance(entry.Cell, blueprint.entrance), Is.GreaterThan(profile.ReservedRadiusCells + 1), entry.DecorationId);
                Assert.That(ChebyshevDistance(entry.Cell, blueprint.exit), Is.GreaterThan(profile.ReservedRadiusCells + 1), entry.DecorationId);
                foreach (DungeonSpawnRecord spawn in blueprint.spawns)
                    Assert.That(ChebyshevDistance(entry.Cell, spawn.cell), Is.GreaterThan(profile.ReservedRadiusCells),
                        entry.DecorationId + " overlaps " + spawn.spawnId);
            }
        }

        // seed와 final hash가 다른 유효 Blueprint는 같은 프로필에서도 다른 장식 서명을 만드는지 검사합니다.
        [Test]
        public void DecorationPlan_ChangesWithBlueprintSeedWithoutChangingGameplayContent()
        {
            EchoVaultEnvironmentArtProfile profile = LoadProfile();
            DungeonBlueprint firstBlueprint = LoadRepresentativeBlueprint();
            DungeonBlueprint secondBlueprint = firstBlueprint.DeepClone();
            string[] spawnIds = secondBlueprint.spawns.Select(spawn => spawn.spawnId).ToArray();
            secondBlueprint.seed = unchecked(firstBlueprint.seed + 7919);
            secondBlueprint.RefreshHash();

            EchoVaultDecorationPlan first = EchoVaultDecorationPlanner.CreatePlan(firstBlueprint, profile);
            EchoVaultDecorationPlan second = EchoVaultDecorationPlanner.CreatePlan(secondBlueprint, profile);
            Assert.That(second.Signature, Is.Not.EqualTo(first.Signature));
            CollectionAssert.AreEqual(spawnIds, secondBlueprint.spawns.Select(spawn => spawn.spawnId).ToArray());
        }

        // 단일 Resources 자산에서 검증된 M8 환경 프로필을 읽습니다.
        private static EchoVaultEnvironmentArtProfile LoadProfile()
        {
            EchoVaultEnvironmentArtProfile profile =
                AssetDatabase.LoadAssetAtPath<EchoVaultEnvironmentArtProfile>(ProfilePath);
            Assert.That(profile, Is.Not.Null);
            return profile;
        }

        // 대표 Saved Blueprint에 현재 Override를 적용한 최종 논리 Stage를 반환합니다.
        private static DungeonBlueprint LoadRepresentativeBlueprint()
        {
            DungeonStageDefinition stage = AssetDatabase.LoadAssetAtPath<DungeonStageDefinition>(StagePath);
            Assert.That(stage, Is.Not.Null);
            DungeonStageOverrideApplyResult applied = DungeonStageOverrideApplier.Apply(stage.savedBlueprint, stage.stageOverrides);
            Assert.That(applied.IsValid, Is.True);
            return applied.FinalBlueprint;
        }

        // Prefab을 원점에 임시 생성해 모든 Renderer의 실제 월드 Bounds를 합칩니다.
        private static Bounds CalculatePrefabBounds(GameObject prefab)
        {
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
                Bounds bounds = renderers[0].bounds;
                for (int index = 1; index < renderers.Length; index++)
                    bounds.Encapsulate(renderers[index].bounds);
                return bounds;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        // 두 셀 사이의 정사각 안전 여유를 판단할 Chebyshev 거리를 계산합니다.
        private static int ChebyshevDistance(Vector2Int left, Vector2Int right)
        {
            return Mathf.Max(Mathf.Abs(left.x - right.x), Mathf.Abs(left.y - right.y));
        }

        // 결정성 비교에 필요한 ID, Variant와 Transform을 문화권 독립 문자열로 직렬화합니다.
        private static string SerializeEntry(EchoVaultDecorationPlanEntry entry)
        {
            return string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "{0}|{1}|{2:F4},{3:F4},{4:F4}|{5:F4},{6:F4},{7:F4},{8:F4}|{9:F4}",
                entry.DecorationId,
                entry.Variant.VariantId,
                entry.LocalPosition.x,
                entry.LocalPosition.y,
                entry.LocalPosition.z,
                entry.LocalRotation.x,
                entry.LocalRotation.y,
                entry.LocalRotation.z,
                entry.LocalRotation.w,
                entry.UniformScale);
        }
    }
}
