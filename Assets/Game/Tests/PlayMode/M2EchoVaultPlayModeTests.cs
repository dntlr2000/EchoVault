using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CodexRemix1.Game.Tests.PlayMode
{
    public sealed class M2EchoVaultPlayModeTests
    {
        // 각 테스트 전에 실제 M2 Baked Stage 대표 장면을 새로 로드합니다.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("M2_EchoVault", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            while (!load.isDone)
                yield return null;
            yield return WaitForReadyBootstrap();
        }

        // Baked Stage의 Stable relay, core, extraction과 코어 폐기 엔딩을 끝까지 검증합니다.
        [UnityTest]
        public IEnumerator BakedStageMissionFlow_ReachesDestroyCoreEnding()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            MissionDirector director = Object.FindAnyObjectByType<MissionDirector>();
            GameFlowController flow = Object.FindAnyObjectByType<GameFlowController>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            Assert.That(bootstrap.IsReady, Is.True, bootstrap.FailureMessage);
            Assert.That(bootstrap.CurrentStage.FinalBlueprintHash, Is.EqualTo(EchoVaultStageContract.FinalBlueprintHash));
            Assert.That(bootstrap.ContentBinder.LastReport.BoundObjectCount, Is.EqualTo(16));

            flow.StartMissionImmediately();
            IReadOnlyList<DungeonSpawnIdentity> relays =
                bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey);
            Assert.That(relays.Count, Is.EqualTo(2));
            Assert.That(relays[0].GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            Assert.That(relays[1].GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.VaultUnlocked));

            DungeonSpawnIdentity coreIdentity =
                bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.VaultCoreStableId);
            Assert.That(coreIdentity.GetComponent<VaultCoreObjective>().Acquire(), Is.True);
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.AlarmEscape));

            DungeonSpawnIdentity extractionIdentity =
                bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.ExtractionStableId);
            ExtractionZone extraction = extractionIdentity.GetComponent<ExtractionZone>();
            player.TeleportTo(extractionIdentity.transform.position + Vector3.up * 0.2f);
            Assert.That(extraction.TryExtract(player.gameObject), Is.True);
            Assert.That(director.ResolveFinalChoice(MissionFinalChoice.DestroyCore), Is.True);
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.Completed));
            yield return null;
        }

        // 첫 프레임 즉시 시작이 예약된 브리핑에 의해 다시 덮어써지지 않는지 검증합니다.
        [UnityTest]
        public IEnumerator ImmediateStart_RemainsInRelayPhaseOnNextFrame()
        {
            MissionDirector director = Object.FindAnyObjectByType<MissionDirector>();
            GameFlowController flow = Object.FindAnyObjectByType<GameFlowController>();
            flow.StartMissionImmediately();
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.ActivatingRelays));
            yield return null;
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.ActivatingRelays));
        }

        // 새 Stage 입구와 저장 Scene의 경보등이 이전 시드 좌표를 사용하지 않는지 검증합니다.
        [UnityTest]
        public IEnumerator RebakedStage_PlayerAndAlarmLightsUseCurrentAnchors()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            DungeonSpawnIdentity entrance = bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.ExtractionStableId);
            Assert.That(Vector3.Distance(player.transform.position, entrance.transform.position + Vector3.up * 0.2f), Is.LessThan(0.01f));
            Dictionary<string, string> anchors = new Dictionary<string, string>
            {
                { "Alarm_Entrance", EchoVaultStageContract.ExtractionStableId },
                { "Alarm_Hub", "override:v1:echo-vault-patrol-orb-hub" },
                { "Alarm_Vault", EchoVaultStageContract.VaultCoreStableId },
                { "Alarm_RelayB", EchoVaultStageContract.RelayBStableId }
            };
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            foreach (KeyValuePair<string, string> anchor in anchors)
            {
                Light light = System.Array.Find(lights, item => item.name == anchor.Key);
                DungeonSpawnRecord spawn = bootstrap.CurrentStage.Blueprint.spawns.Find(item => item.spawnId == anchor.Value);
                Assert.That(light, Is.Not.Null, anchor.Key);
                Assert.That(spawn, Is.Not.Null, anchor.Value);
                Vector3 expectedPosition = bootstrap.CurrentStage.Root.transform.TransformPoint(spawn.localPosition) + Vector3.up * 5f;
                Assert.That(Vector3.Distance(light.transform.position, expectedPosition), Is.LessThan(0.001f), anchor.Key);
                Assert.That(light.shadows, Is.EqualTo(LightShadows.None), anchor.Key + " must not allocate six shadow maps.");
            }
            yield return null;
        }

        // 대표 Baked Stage에도 M8 표면과 결정적 Collider 없는 환경 장식이 런타임 연결되는지 검증합니다.
        [UnityTest]
        public IEnumerator BakedStage_UsesM8EnvironmentArtWithoutChangingGameplayContract()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            EchoVaultEnvironmentArtProfile profile = bootstrap.EnvironmentArtProfile;
            EchoVaultDecorationReport report = bootstrap.DecorationReport;
            Transform root = bootstrap.CurrentStage.Root.transform.Find(EchoVaultStageDecorator.DecorationRootName);
            Assert.That(profile, Is.Not.Null);
            Assert.That(report, Is.Not.Null);
            Assert.That(report.DecorationCount, Is.GreaterThan(20));
            Assert.That(report.DecorationCount, Is.LessThanOrEqualTo(profile.MaximumDecorationCount));
            Assert.That(report.WallCount, Is.GreaterThan(0));
            Assert.That(report.RoomEdgeCount, Is.GreaterThan(0));
            Assert.That(report.FloorInsetCount, Is.GreaterThan(0));
            Assert.That(root, Is.Not.Null);
            EchoVaultDecorationMarker[] markers = root.GetComponentsInChildren<EchoVaultDecorationMarker>(true);
            Assert.That(markers.Length, Is.EqualTo(report.DecorationCount));
            Assert.That(markers.Select(marker => marker.DecorationId).Distinct().Count(), Is.EqualTo(markers.Length));
            Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(root.GetComponentsInChildren<Light>(true), Is.Empty);
            Assert.That(root.GetComponentsInChildren<Renderer>(true).Length, Is.EqualTo(report.RendererCount));
            Assert.That(FindNamedRenderer(bootstrap.CurrentStage.Root, "Floor").sharedMaterial, Is.EqualTo(profile.FloorMaterial));
            Assert.That(FindNamedRenderer(bootstrap.CurrentStage.Root, "Walls").sharedMaterial, Is.EqualTo(profile.WallMaterial));
            Assert.That(bootstrap.CurrentStage.FinalBlueprintHash, Is.EqualTo(EchoVaultStageContract.FinalBlueprintHash));
            yield return null;
        }

        // 감시구의 순찰 이동이 실제 CharacterController 충돌로 막혀 고정 벽을 관통하지 않는지 검증합니다.
        [UnityTest]
        public IEnumerator PatrolOrb_PatrolMovementCannotCrossSolidWall()
        {
            Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
            foreach (PatrolOrb existing in Object.FindObjectsByType<PatrolOrb>())
                existing.enabled = false;

            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            player.TeleportTo(new Vector3(1012f, 0f, 0f));
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "PatrolOrb_TestWall";
            wall.transform.SetPositionAndRotation(new Vector3(1000f, 1.5f, 0f), Quaternion.identity);
            wall.transform.localScale = new Vector3(0.5f, 3f, 8f);

            GameObject orbObject = new GameObject("PatrolOrb_CollisionProbe");
            orbObject.transform.position = new Vector3(996f, 0f, 0f);
            PatrolOrb orb = orbObject.AddComponent<PatrolOrb>();
            orb.ConfigurePatrol(Vector3.right, 12f);
            Physics.SyncTransforms();
            yield return null;

            float deadline = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < deadline)
                yield return null;

            CharacterController controller = orb.GetComponent<CharacterController>();
            BoxCollider wallCollider = wall.GetComponent<BoxCollider>();
            Assert.That(controller, Is.Not.Null);
            Assert.That(orb.transform.position.x, Is.GreaterThan(998f), "The orb did not attempt its configured patrol.");
            Assert.That(orb.transform.position.x, Is.LessThan(wallCollider.bounds.min.x), "The orb crossed the solid wall.");
            Assert.That(controller.bounds.Intersects(wallCollider.bounds), Is.False);
            Object.Destroy(orbObject);
            Object.Destroy(wall);
        }

        // 벽 뒤 플레이어는 감시구의 거리 탐지만으로 발각·추적·공격되지 않는지 검증합니다.
        [UnityTest]
        public IEnumerator PatrolOrb_PlayerBehindWallIsNotDetectedOrAttacked()
        {
            Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
            foreach (PatrolOrb existing in Object.FindObjectsByType<PatrolOrb>())
                existing.enabled = false;

            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            DamageReceiver playerHealth = player.GetComponent<DamageReceiver>();
            playerHealth.ResetHealth();
            player.TeleportTo(new Vector3(1004f, 0f, 0f));
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "PatrolOrb_LineOfSightWall";
            wall.transform.SetPositionAndRotation(new Vector3(1000f, 1.5f, 0f), Quaternion.identity);
            wall.transform.localScale = new Vector3(0.5f, 3f, 8f);

            GameObject orbObject = new GameObject("PatrolOrb_LineOfSightProbe");
            orbObject.transform.position = new Vector3(996f, 0f, 0f);
            PatrolOrb orb = orbObject.AddComponent<PatrolOrb>();
            orb.ConfigurePatrol(Vector3.forward, 1f);
            Physics.SyncTransforms();
            yield return null;

            float startingHealth = playerHealth.CurrentHealth;
            float deadline = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(Mathf.Abs(orb.transform.position.x - 996f), Is.LessThan(0.1f),
                "The orb abandoned patrol to chase a player it could not see.");
            Assert.That(playerHealth.CurrentHealth, Is.EqualTo(startingHealth));
            Object.Destroy(orbObject);
            Object.Destroy(wall);
        }

        // Enemy와 Destructible 사망이 각각 Stable ID를 Core RunState에 한 번 기록하는지 검증합니다.
        [UnityTest]
        public IEnumerator RemovedSpawns_AreRecordedOnceByStableId()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            DungeonSpawnIdentity turret =
                bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.TurretKey)[0];
            DungeonSpawnIdentity powerCell =
                bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.PowerCellKey)[0];
            string turretId = turret.SpawnId;
            string powerCellId = powerCell.SpawnId;
            Assert.That(turret.GetComponent<DamageReceiver>().TakeDamage(10000f, bootstrap.gameObject), Is.True);
            Assert.That(powerCell.GetComponent<DamageReceiver>().TakeDamage(10000f, bootstrap.gameObject), Is.True);
            yield return null;

            DungeonRunState state = bootstrap.Generator.ActiveRunState;
            Assert.That(state, Is.Not.Null);
            CollectionAssert.Contains(state.removedSpawnIds, turretId);
            CollectionAssert.Contains(state.removedSpawnIds, powerCellId);
            Assert.That(state.removedSpawnIds.Count, Is.EqualTo(2));
        }

        // 실패 후 Scene 재시작이 같은 Stage hash와 초기 목표 상태를 다시 로드하는지 검증합니다.
        [UnityTest]
        public IEnumerator RestartMission_ReloadsCleanBakedStage()
        {
            DungeonStageBootstrap originalBootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            MissionDirector originalDirector = Object.FindAnyObjectByType<MissionDirector>();
            GameFlowController originalFlow = Object.FindAnyObjectByType<GameFlowController>();
            originalFlow.StartMissionImmediately();
            DungeonSpawnIdentity relayA =
                originalBootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.RelayAStableId);
            Assert.That(relayA.GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            Assert.That(originalDirector.FailMission(), Is.True);

            originalFlow.RestartMission();
            DungeonStageBootstrap reloaded = null;
            for (int frame = 0; frame < 240; frame++)
            {
                yield return null;
                reloaded = Object.FindAnyObjectByType<DungeonStageBootstrap>();
                if (reloaded != null && !ReferenceEquals(reloaded, originalBootstrap) && reloaded.IsReady)
                    break;
            }

            Assert.That(reloaded, Is.Not.Null);
            Assert.That(reloaded.IsReady, Is.True, reloaded.FailureMessage);
            Assert.That(reloaded.CurrentStage.FinalBlueprintHash, Is.EqualTo(EchoVaultStageContract.FinalBlueprintHash));
            MissionDirector reloadedDirector = Object.FindAnyObjectByType<MissionDirector>();
            Assert.That(reloadedDirector.HasFailed, Is.False);
            Assert.That(reloadedDirector.ActivatedRelayCount, Is.Zero);
            DungeonSpawnIdentity reloadedRelay =
                reloaded.ContentBinder.FindByStableId(EchoVaultStageContract.RelayAStableId);
            Assert.That(reloadedRelay.GetComponent<RelayGimmick>().IsActivated, Is.False);
        }

        // Bootstrap이 준비 또는 명시적 실패 상태가 될 때까지 제한된 프레임만 기다립니다.
        private static IEnumerator WaitForReadyBootstrap()
        {
            DungeonStageBootstrap bootstrap = null;
            for (int frame = 0; frame < 240; frame++)
            {
                yield return null;
                bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
                if (bootstrap != null &&
                    (bootstrap.IsReady || !string.IsNullOrEmpty(bootstrap.FailureMessage)))
                {
                    break;
                }
            }
            Assert.That(bootstrap, Is.Not.Null);
            Assert.That(bootstrap.IsReady, Is.True, bootstrap.FailureMessage);
        }

        // Stage 계층에서 정확한 이름의 첫 Renderer를 찾아 M8 표면 재질을 비교합니다.
        private static Renderer FindNamedRenderer(GameObject root, string objectName)
        {
            return root.GetComponentsInChildren<Renderer>(true)
                .First(renderer => renderer != null && renderer.name == objectName);
        }
    }
}
