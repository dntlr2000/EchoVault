using System.Collections;
using System.Linq;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CodexRemix1.Game.Tests.PlayMode
{
    public sealed class M7RemixPlayModeTests
    {
        // 각 테스트를 해금된 첫 Remix Run의 깨끗한 진행 데이터와 Scene으로 시작합니다.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            EchoVaultRunProgression.ClearForTests();
            EchoVaultRunProgression.RecordCompletion(EchoVaultRunKind.Representative);
            EchoVaultRunCoordinator.RequestNextRemixRun();
            yield return SceneManager.LoadSceneAsync("M2_EchoVault");
            yield return WaitForReadyBootstrap();
            Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
        }

        // 다음 테스트와 수동 Play Mode에 Remix 예약이나 검증 진행도를 남기지 않습니다.
        [TearDown]
        public void TearDown()
        {
            EchoVaultRunCoordinator.RequestRepresentativeRun();
            EchoVaultRunProgression.ClearForTests();
        }

        // 실제 Scene Bootstrap이 Procedural RuntimeBuild, 동적 Binder, M8 표면·장식과 충돌체를 함께 구성하는지 검사합니다.
        [UnityTest]
        public IEnumerator FirstRemixRun_BindsMissionAndRuntimeGeometry()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            Assert.That(bootstrap.IsRemixRun, Is.True);
            Assert.That(bootstrap.ActiveDifficultyTier, Is.EqualTo(0));
            Assert.That(bootstrap.CurrentStage.SourceMode, Is.EqualTo(DungeonStageSourceMode.Procedural));
            Assert.That(bootstrap.CurrentStage.BuildMode, Is.EqualTo(DungeonStageBuildMode.RuntimeBuild));
            Assert.That(bootstrap.ActiveRunDescriptor, Is.Not.Null);
            Assert.That(bootstrap.ActiveRunDescriptor.finalBlueprintHash,
                Is.EqualTo(bootstrap.CurrentStage.FinalBlueprintHash));
            Assert.That(bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey).Count, Is.EqualTo(2));
            Assert.That(bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.VaultCoreKey).Count, Is.EqualTo(1));
            Assert.That(bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.ExtractionKey).Count, Is.EqualTo(1));

            Renderer runtimeFloor = FindNamedComponent<Renderer>(bootstrap.CurrentStage.Root, "Floor");
            Renderer runtimeWalls = FindNamedComponent<Renderer>(bootstrap.CurrentStage.Root, "Walls");
            EchoVaultEnvironmentArtProfile environment = bootstrap.EnvironmentArtProfile;
            Assert.That(runtimeFloor, Is.Not.Null);
            Assert.That(runtimeWalls, Is.Not.Null);
            Assert.That(runtimeFloor.GetComponent<MeshCollider>().sharedMesh, Is.Not.Null);
            Assert.That(runtimeWalls.GetComponent<MeshCollider>().sharedMesh, Is.Not.Null);
            Assert.That(environment, Is.Not.Null);
            Assert.That(runtimeFloor.sharedMaterial, Is.EqualTo(environment.FloorMaterial));
            Assert.That(runtimeWalls.sharedMaterial, Is.EqualTo(environment.WallMaterial));
            Assert.That(bootstrap.DecorationReport, Is.Not.Null);
            Assert.That(bootstrap.DecorationReport.DecorationCount, Is.GreaterThan(0));

            DungeonSpawnIdentity extraction = bootstrap.ContentBinder
                .FindByContentKey(EchoVaultStageContract.ExtractionKey)[0];
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            Assert.That(Vector3.Distance(player.transform.position,
                extraction.transform.position + Vector3.up * 0.2f), Is.LessThan(0.05f));
            yield return null;
        }

        // 동일 descriptor 재시작이 같은 seed, Blueprint hash와 Stable ID 집합을 복원하는지 검사합니다.
        [UnityTest]
        public IEnumerator CleanRestart_PreservesCurrentRemixDescriptor()
        {
            DungeonStageBootstrap first = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            EchoVaultRunDescriptor descriptor = first.ActiveRunDescriptor.DeepClone();
            string[] stableIds = CollectStableIds(first);
            string decorationSignature = first.DecorationReport.Signature;
            string[] decorationIds = CollectDecorationIds(first);

            EchoVaultRunCoordinator.RequestCurrentRunRestart();
            yield return SceneManager.LoadSceneAsync("M2_EchoVault");
            yield return WaitForReadyBootstrap();
            DungeonStageBootstrap restarted = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            Assert.That(restarted.IsRemixRun, Is.True);
            Assert.That(restarted.ActiveRunDescriptor.seed, Is.EqualTo(descriptor.seed));
            Assert.That(restarted.ActiveRunDescriptor.tier, Is.EqualTo(descriptor.tier));
            Assert.That(restarted.CurrentStage.FinalBlueprintHash, Is.EqualTo(descriptor.finalBlueprintHash));
            CollectionAssert.AreEqual(stableIds, CollectStableIds(restarted));
            Assert.That(restarted.DecorationReport.Signature, Is.EqualTo(decorationSignature));
            CollectionAssert.AreEqual(decorationIds, CollectDecorationIds(restarted));
        }

        // Remix 시간 초과 뒤 실제 재시작도 동일 seed·난이도·시간 예산을 보존합니다.
        [UnityTest]
        public IEnumerator M9_TimeoutRestart_PreservesRemixSeedAndResetsEscape()
        {
            var stage = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            var mission = MissionDirector.Instance;
            var before = stage.ActiveRunDescriptor.DeepClone();
            float budget = mission.Escape.Snapshot.TotalSeconds;
            Assert.That(mission.Escape.IsPrepared, Is.True);
            Assert.That(budget, Is.GreaterThanOrEqualTo(45f));
            Assert.That(mission.FailMission(MissionFailureReason.EscapeTimeout), Is.True);
            Object.FindAnyObjectByType<GameFlowController>().RestartMission();
            yield return null;
            yield return WaitForReadyBootstrap();
            var restarted = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            Assert.That(restarted.ActiveRunDescriptor.seed, Is.EqualTo(before.seed));
            Assert.That(restarted.ActiveRunDescriptor.tier, Is.EqualTo(before.tier));
            Assert.That(restarted.CurrentStage.FinalBlueprintHash, Is.EqualTo(before.finalBlueprintHash));
            Assert.That(MissionDirector.Instance.Escape.Snapshot.TotalSeconds, Is.EqualTo(budget));
            Assert.That(MissionDirector.Instance.Escape.IsActive, Is.False);
            Assert.That(MissionDirector.Instance.FailureReason, Is.EqualTo(MissionFailureReason.None));
        }

        // 연속 클리어가 runIndex와 Tier를 올리고 마지막 Tier에서 상한을 유지하는지 검사합니다.
        [UnityTest]
        public IEnumerator ConsecutiveClears_AdvanceDifficultyAndRespectTierCap()
        {
            string previousHash = string.Empty;
            for (int expectedRunIndex = 0; expectedRunIndex < 4; expectedRunIndex++)
            {
                DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
                EchoVaultRunDescriptor descriptor = bootstrap.ActiveRunDescriptor;
                Assert.That(descriptor.runIndex, Is.EqualTo(expectedRunIndex));
                Assert.That(descriptor.tier, Is.EqualTo(Mathf.Min(expectedRunIndex,
                    EchoVaultRemixTierPreset.MaximumTier)));
                if (!string.IsNullOrEmpty(previousHash))
                    Assert.That(descriptor.finalBlueprintHash, Is.Not.EqualTo(previousHash));
                previousHash = descriptor.finalBlueprintHash;

                CompleteMission(bootstrap);
                Assert.That(EchoVaultRunProgression.RemixClearCount, Is.EqualTo(expectedRunIndex + 1));
                if (expectedRunIndex == 3)
                    break;

                EchoVaultRunCoordinator.RequestNextRemixRun();
                yield return SceneManager.LoadSceneAsync("M2_EchoVault");
                yield return WaitForReadyBootstrap();
                Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
            }
        }

        // 동적 Stable ID를 사용해 중계기부터 최종 선택까지 기존 임무 상태 권한으로 완료합니다.
        private static void CompleteMission(DungeonStageBootstrap bootstrap)
        {
            MissionDirector mission = MissionDirector.Instance;
            foreach (DungeonSpawnIdentity identity in bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey))
                Assert.That(identity.GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            DungeonSpawnIdentity core = bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.VaultCoreKey)[0];
            Assert.That(core.GetComponent<VaultCoreObjective>().Acquire(), Is.True);
            DungeonSpawnIdentity extraction = bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.ExtractionKey)[0];
            Assert.That(extraction.GetComponent<ExtractionZone>().TryExtract(
                Object.FindAnyObjectByType<PlayerDroneController>().gameObject), Is.True);
            Assert.That(mission.ResolveFinalChoice(MissionFinalChoice.ReleaseNora), Is.True);
        }

        // 현재 Scene의 Bootstrap이 성공 또는 fail-closed 대표 fallback으로 준비될 때까지 기다립니다.
        private static IEnumerator WaitForReadyBootstrap()
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < deadline)
            {
                DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
                if (bootstrap != null && bootstrap.IsReady)
                    yield break;
                yield return null;
            }
            DungeonStageBootstrap failed = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            Assert.Fail("Remix Bootstrap did not become ready: " +
                (failed != null ? failed.FailureMessage : "missing Bootstrap"));
        }

        // 계층에서 정확한 이름의 첫 Component를 찾습니다.
        private static T FindNamedComponent<T>(GameObject root, string objectName) where T : Component
        {
            if (root == null)
                return null;
            return root.GetComponentsInChildren<T>(true)
                .FirstOrDefault(component => component != null && component.name == objectName);
        }

        // 현재 Blueprint의 Stable ID를 ordinal 순서로 수집합니다.
        private static string[] CollectStableIds(DungeonStageBootstrap bootstrap)
        {
            return bootstrap.CurrentStage.Blueprint.spawns
                .Where(spawn => spawn != null)
                .Select(spawn => spawn.spawnId)
                .OrderBy(stableId => stableId, System.StringComparer.Ordinal)
                .ToArray();
        }

        // 현재 Stage의 시각 전용 M8 장식 ID를 ordinal 순서로 수집합니다.
        private static string[] CollectDecorationIds(DungeonStageBootstrap bootstrap)
        {
            Transform root = bootstrap.CurrentStage.Root.transform.Find(EchoVaultStageDecorator.DecorationRootName);
            Assert.That(root, Is.Not.Null);
            return root.GetComponentsInChildren<EchoVaultDecorationMarker>(true)
                .Select(marker => marker.DecorationId)
                .OrderBy(id => id, System.StringComparer.Ordinal)
                .ToArray();
        }
    }
}
