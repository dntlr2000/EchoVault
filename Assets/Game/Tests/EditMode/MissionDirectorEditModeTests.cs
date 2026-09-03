using NUnit.Framework;
using UnityEngine;

namespace CodexRemix1.Game.Tests.EditMode
{
    public sealed class MissionDirectorEditModeTests
    {
        private GameObject root;
        private MissionDirector director;

        // 각 테스트에 독립적인 MissionDirector를 생성합니다.
        [SetUp]
        public void SetUp()
        {
            root = new GameObject("MissionDirector_Test");
            director = root.AddComponent<MissionDirector>();
            director.ConfigureRequiredRelays(2);
        }

        // 테스트가 만든 장면 오브젝트를 즉시 정리합니다.
        [TearDown]
        public void TearDown()
        {
            if (root != null)
                Object.DestroyImmediate(root);
        }

        // 정상 임무 순서가 두 릴레이부터 최종 선택까지 완료되는지 검증합니다.
        [Test]
        public void FullMissionFlow_ReachesCompletedState()
        {
            Assert.That(director.BeginRelayPhase(), Is.True);
            Assert.That(director.RegisterRelayActivation("relay-a"), Is.True);
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.ActivatingRelays));
            Assert.That(director.RegisterRelayActivation("relay-b"), Is.True);
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.VaultUnlocked));
            Assert.That(director.AcquireCore(), Is.True);
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.AlarmEscape));
            Assert.That(director.BeginFinalChoice(), Is.True);
            Assert.That(director.ResolveFinalChoice(MissionFinalChoice.ReleaseNora), Is.True);
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.Completed));
            Assert.That(director.FinalChoice, Is.EqualTo(MissionFinalChoice.ReleaseNora));
        }

        // 중복 릴레이와 잘못된 순서의 진행 요청이 거부되는지 검증합니다.
        [Test]
        public void InvalidTransitions_AreRejectedWithoutSkippingObjectives()
        {
            Assert.That(director.AcquireCore(), Is.False);
            Assert.That(director.BeginFinalChoice(), Is.False);
            Assert.That(director.BeginRelayPhase(), Is.True);
            Assert.That(director.RegisterRelayActivation("relay-a"), Is.True);
            Assert.That(director.RegisterRelayActivation("relay-a"), Is.False);
            Assert.That(director.ActivatedRelayCount, Is.EqualTo(1));
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.ActivatingRelays));
        }

        // 임무 초기화가 실패와 진행 데이터를 모두 제거하는지 검증합니다.
        [Test]
        public void ResetMission_ClearsFailureProgressAndChoice()
        {
            director.BeginRelayPhase();
            director.RegisterRelayActivation("relay-a");
            director.FailMission();
            director.ResetMission();

            Assert.That(director.HasFailed, Is.False);
            Assert.That(director.ActivatedRelayCount, Is.Zero);
            Assert.That(director.FinalChoice, Is.EqualTo(MissionFinalChoice.None));
            Assert.That(director.Phase, Is.EqualTo(MissionPhase.Briefing));
        }
    }
}
