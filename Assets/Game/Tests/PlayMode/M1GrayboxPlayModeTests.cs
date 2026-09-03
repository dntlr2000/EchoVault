using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CodexRemix1.Game.Tests.PlayMode
{
    public sealed class M1GrayboxPlayModeTests
    {
        // 각 테스트 전에 실제 M1 회색 상자 장면을 새로 로드합니다.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("M1_Graybox", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            while (!load.isDone)
                yield return null;
            yield return null;
        }

        // 실제 장면의 릴레이, 코어, 추출과 선택 연결이 완주 가능한지 검증합니다.
        [UnityTest]
        public IEnumerator SceneMissionFlow_ReachesBothObjectiveGateAndCompletion()
        {
            GameFlowController flow = Object.FindAnyObjectByType<GameFlowController>();
            MissionDirector director = Object.FindAnyObjectByType<MissionDirector>();
            Assert.That(flow, Is.Not.Null);
            Assert.That(director, Is.Not.Null);
            flow.StartMissionImmediately();
            yield return null;

            RelayGimmick[] relays = Object.FindObjectsByType<RelayGimmick>();
            Assert.That(relays.Length, Is.EqualTo(2));
            Assert.That(relays[0].CompleteActivation(), Is.True);
            Assert.That(relays[1].CompleteActivation(), Is.True);
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.VaultUnlocked));

            VaultCoreObjective core = Object.FindAnyObjectByType<VaultCoreObjective>();
            Assert.That(core, Is.Not.Null);
            Assert.That(core.Acquire(), Is.True);
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.AlarmEscape));

            ExtractionZone extraction = Object.FindAnyObjectByType<ExtractionZone>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            Assert.That(extraction, Is.Not.Null);
            Assert.That(player, Is.Not.Null);
            Assert.That(extraction.TryExtract(player.gameObject), Is.True);
            Assert.That(director.ResolveFinalChoice(MissionFinalChoice.DestroyCore), Is.True);
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.Completed));
            Assert.That(director.FinalChoice, Is.EqualTo(MissionFinalChoice.DestroyCore));
            yield return null;
        }

        // 플레이어 실패 뒤 장면 재시작이 이전 런의 상태를 남기지 않는지 검증합니다.
        [UnityTest]
        public IEnumerator RestartMission_LoadsCleanMissionState()
        {
            GameFlowController originalFlow = Object.FindAnyObjectByType<GameFlowController>();
            MissionDirector originalDirector = Object.FindAnyObjectByType<MissionDirector>();
            DamageReceiver playerHealth = Object.FindAnyObjectByType<PlayerDroneController>().GetComponent<DamageReceiver>();
            originalFlow.StartMissionImmediately();
            originalDirector.RegisterRelayActivation("temporary-relay");
            Assert.That(playerHealth.TakeDamage(1000f, null), Is.True);
            Assert.That(originalDirector.HasFailed, Is.True);

            originalFlow.RestartMission();
            GameFlowController reloadedFlow = null;
            for (int frame = 0; frame < 120; frame++)
            {
                yield return null;
                reloadedFlow = Object.FindAnyObjectByType<GameFlowController>();
                if (reloadedFlow != null && !ReferenceEquals(reloadedFlow, originalFlow))
                    break;
            }

            Assert.That(reloadedFlow, Is.Not.Null);
            MissionDirector reloadedDirector = Object.FindAnyObjectByType<MissionDirector>();
            Assert.That(reloadedDirector, Is.Not.Null);
            Assert.That(reloadedDirector.HasFailed, Is.False);
            Assert.That(reloadedDirector.ActivatedRelayCount, Is.Zero);
            Assert.That(reloadedDirector.FinalChoice, Is.EqualTo(MissionFinalChoice.None));
            Assert.That(
                reloadedDirector.Phase == MissionPhase.Briefing ||
                reloadedDirector.Phase == MissionPhase.ActivatingRelays,
                Is.True);
        }
    }
}
