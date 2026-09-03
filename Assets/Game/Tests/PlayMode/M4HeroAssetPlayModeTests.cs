using System.Collections;
using System.Linq;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CodexRemix1.Game.Tests.PlayMode
{
    public sealed class M4HeroAssetPlayModeTests
    {
        // 기존 M2 Scene에서 소비자 시각 교체가 완료될 때까지 기다립니다.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("M2_EchoVault");
            for (int frame = 0; frame < 240; frame++)
            {
                DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
                if (bootstrap != null && bootstrap.IsReady)
                {
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("M4 Stage did not become ready.");
        }

        // Stable ID를 유지한 11개 콘텐츠와 플레이어가 M4 모델·충돌체로 연결됐는지 검사합니다.
        [UnityTest]
        public IEnumerator HeroBindings_PreserveStageIdentityAndReplaceOnlyConsumerVisuals()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            HeroVisualController[] heroes = Object.FindObjectsByType<HeroVisualController>();
            Assert.That(heroes.Length, Is.EqualTo(12));
            Assert.That(heroes.Select(hero => hero.Kind).Distinct().Count(), Is.EqualTo(7));
            Assert.That(bootstrap.ContentBinder.StableIdentityCount, Is.EqualTo(18));
            Assert.That(bootstrap.CurrentStage.FinalBlueprintHash, Is.EqualTo(EchoVaultStageContract.FinalBlueprintHash));
            foreach (HeroVisualController hero in heroes)
            {
                Assert.That(hero.ModelRoot, Is.Not.Null);
                Assert.That(hero.ModelRoot.GetComponentsInChildren<Renderer>().All(renderer => renderer.enabled), Is.True);
                Assert.That(hero.GetComponentsInChildren<Collider>().Any(collider => collider.enabled && !collider.isTrigger), Is.True);
                foreach (Renderer renderer in hero.GetComponentsInChildren<Renderer>())
                {
                    if (renderer is LineRenderer || renderer.transform.IsChildOf(hero.ModelRoot))
                        continue;
                    Assert.That(renderer.enabled, Is.False, "Legacy placeholder stayed visible: " + renderer.name);
                }
            }
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            Assert.That(player.GetComponent<CharacterController>().radius, Is.EqualTo(0.55f));
            Assert.That(player.Weapon.Muzzle.IsChildOf(player.GetComponent<HeroVisualController>().ModelRoot), Is.True);
            yield return null;
        }

        // 중계기 복구와 스캔이 겹쳐도 녹색 발광이 복구되고 공유 재질 자산은 불변인지 검사합니다.
        [UnityTest]
        public IEnumerator RelayStateAndScan_PreserveActiveEmissionWithoutMutatingSharedMaterial()
        {
            Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
            DungeonSpawnIdentity identity = Object.FindAnyObjectByType<DungeonStageBootstrap>().ContentBinder
                .FindByStableId(EchoVaultStageContract.RelayAStableId);
            HeroVisualController visual = identity.GetComponent<HeroVisualController>();
            Renderer signal = visual.ModelRoot.GetComponentsInChildren<Renderer>().First(renderer =>
                renderer.sharedMaterial.name.StartsWith("M4_Emit_"));
            Color assetColor = signal.sharedMaterial.GetColor("_BaseColor");
            identity.GetComponent<ScanTarget>().Reveal(0.1f);
            Assert.That(identity.GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            yield return new WaitForSeconds(0.2f);
            Assert.That(visual.SignalColor.g, Is.GreaterThan(visual.SignalColor.r));
            var block = new MaterialPropertyBlock();
            signal.GetPropertyBlock(block, 0);
            Assert.That(block.GetColor("_EmissionColor").g, Is.GreaterThan(1f));
            Assert.That(signal.sharedMaterial.GetColor("_BaseColor"), Is.EqualTo(assetColor));
        }

        // 코어 회전체와 포탑 머리만 움직이고 Stable 루트·받침·회수 규칙이 유지되는지 검사합니다.
        [UnityTest]
        public IEnumerator AnimationPivots_DoNotMoveStableRootsAndCorePickupHidesOnlyRotor()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            DungeonSpawnIdentity coreIdentity = bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.VaultCoreStableId);
            VaultCoreObjective core = coreIdentity.GetComponent<VaultCoreObjective>();
            SecurityTurret turret = bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.TurretKey)[0]
                .GetComponent<SecurityTurret>();
            Quaternion stableCore = core.transform.rotation;
            Quaternion stableTurret = turret.transform.rotation;
            Quaternion rotor = core.VisualRoot.localRotation;
            yield return new WaitForSeconds(0.15f);
            Assert.That(Quaternion.Angle(core.VisualRoot.localRotation, rotor), Is.GreaterThan(1f));
            Assert.That(Quaternion.Angle(core.transform.rotation, stableCore), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(turret.transform.rotation, stableTurret), Is.LessThan(0.01f));
            Assert.That(turret.AimPivot, Is.Not.SameAs(turret.transform));
            Assert.That(core.Acquire(), Is.False);
            Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
            foreach (DungeonSpawnIdentity relay in bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey))
                Assert.That(relay.GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            player.TeleportTo(core.transform.position + Vector3.forward * 1.8f + Vector3.up * 0.2f);
            Physics.SyncTransforms();
            Assert.That(player.Interactor.TryInteract(), Is.True);
            Assert.That(core.IsAcquired, Is.True);
            Assert.That(core.VisualRoot.gameObject.activeSelf, Is.False);
            Assert.That(core.GetComponent<HeroVisualController>().ModelRoot.gameObject.activeInHierarchy, Is.True);
        }
    }
}
