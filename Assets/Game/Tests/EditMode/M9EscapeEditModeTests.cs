using System;
using System.Collections.Generic;
using System.Text;
using AiCharacterKit.Core;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEditor;
using UnityEngine;

namespace CodexRemix1.Game.Tests.EditMode
{
    public sealed class M9EscapeEditModeTests
    {
        // 두 시설 신호의 합성 클립이 비어 있지 않고 클릭 없는 짧은 파형인지 검사합니다.
        [Test]
        public void EscapeSignals_UseBoundedProceduralAudio()
        {
            Assert.That(MissionAudioController.IsSynthesizedCue(MissionCue.EscapeWarning), Is.True);
            Assert.That(MissionAudioController.IsSynthesizedCue(MissionCue.EscapeTick), Is.True);
            Assert.That(MissionAudioController.IsSynthesizedCue(MissionCue.Failure), Is.False);
            AudioClip clip = MissionAudioController.CreateEscapePulse();
            try
            {
                Assert.That(clip.length, Is.EqualTo(0.22f).Within(0.001f));
                var samples = new float[clip.samples];
                Assert.That(clip.GetData(samples, 0), Is.True);
                float peak = 0f;
                foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
                Assert.That(peak, Is.InRange(0.3f, 0.56f));
                Assert.That(Mathf.Abs(samples[0]), Is.LessThan(0.001f));
                Assert.That(Mathf.Abs(samples[samples.Length - 1]), Is.LessThan(0.001f));
            }
            finally { UnityEngine.Object.DestroyImmediate(clip); }
        }

        // V4의 한 사실당 512바이트 제한을 탈출 Lore와 최악 길이의 요청 관찰에서도 지킵니다.
        [Test]
        public void NoraEscapeFacts_FitV4FactByteLimit()
        {
            Assert.That(Encoding.UTF8.GetByteCount(NoraGameKnowledgeProfile.EscapeRules),
                Is.LessThanOrEqualTo(NpcContextFact.MaxStatementUtf8Bytes));
            var snapshot = new NoraGameContextSnapshot
            {
                escapePrepared = true, escapeActive = true, escapeTotalSeconds = 99999f,
                escapeRemainingSeconds = 99999f, escapeUrgency = "Critical", failureReason = "DroneDestroyed",
                escapeRouteValid = true, escapeRouteDistanceMeters = 99999.9f
            };
            Assert.DoesNotThrow(() => NoraRuntimeContextProvider.CreateFacts(snapshot));
        }

        // 대표 90초와 5초 올림·최솟값을 고정된 입력으로 검증합니다.
        [TestCase(267f, 6f, 90f)]
        [TestCase(0f, 6f, 45f)]
        [TestCase(112.5f, 6f, 45f)]
        [TestCase(113f, 6f, 50f)]
        [TestCase(300f, 6f, 95f)]
        public void Duration_UsesClosedRouteBudget(float distance, float speed, float expected)
        {
            Assert.That(EscapeCountdown.CalculateDuration(distance, speed), Is.EqualTo(expected));
        }

        // 잘못된 이동 속도나 거리로 정상 준비를 통과하지 못하게 합니다.
        [TestCase(-1f, 6f)]
        [TestCase(267f, 0f)]
        [TestCase(float.NaN, 6f)]
        [TestCase(267f, float.PositiveInfinity)]
        public void Duration_RejectsInvalidInputs(float distance, float speed)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EscapeCountdown.CalculateDuration(distance, speed));
        }

        // 50%와 20%의 정확한 순간을 다음 경보 단계에 포함합니다.
        [TestCase(46f, EscapeUrgency.Alarm)]
        [TestCase(45f, EscapeUrgency.Warning)]
        [TestCase(18.01f, EscapeUrgency.Warning)]
        [TestCase(18f, EscapeUrgency.Critical)]
        [TestCase(0f, EscapeUrgency.Critical)]
        public void Urgency_IncludesBoundary(float remaining, EscapeUrgency expected)
        {
            Assert.That(EscapeCountdown.GetUrgency(remaining, 90f, true), Is.EqualTo(expected));
            Assert.That(EscapeCountdown.GetUrgency(remaining, 90f, false), Is.EqualTo(EscapeUrgency.None));
        }

        // 중복 시작·0초 하한·정지·새 임무 초기화를 실제 deadline 계산으로 검사합니다.
        [Test]
        public void Countdown_StartsOnceStopsAndResets()
        {
            var clock = new EscapeCountdown();
            clock.Reset(90f);
            Assert.That(clock.Remaining(1000d), Is.EqualTo(90f));
            Assert.That(clock.Start(1000d), Is.True);
            Assert.That(clock.Start(1010d), Is.False);
            Assert.That(clock.Remaining(1090d), Is.Zero);
            Assert.That(clock.Remaining(1091d), Is.Zero);
            clock.Stop(1091d);
            Assert.That(clock.IsRunning, Is.False);
            Assert.That(clock.Start(1092d), Is.False);
            clock.Reset(45f);
            Assert.That(clock.Start(2000d), Is.True);
            clock.Stop(2010d);
            Assert.That(clock.Remaining(9999d), Is.EqualTo(35f));
        }

        // 고정 최종 Blueprint의 닫힌 문 복귀 267m와 열린 문 지름길 219m를 재현합니다.
        [Test]
        public void Representative_FinalBlueprintHasNinetySecondBudgetAndShortcut()
        {
            var source = AssetDatabase.LoadAssetAtPath<DungeonBlueprintAsset>(
                "Assets/EchoVaultAuthoring/Blueprints/EchoVault_M2_Blueprint.asset");
            var overrides = AssetDatabase.LoadAssetAtPath<DungeonStageOverrides>(
                "Assets/EchoVaultAuthoring/Overrides/EchoVault_M2_Overrides.asset");
            var final = DungeonStageOverrideApplier.Apply(source, overrides);
            Assert.That(final.IsValid, Is.True);
            var routes = new EscapeRouteService(final.FinalBlueprint);
            Assert.That(routes.BaselineDistanceMeters, Is.EqualTo(267f));
            Assert.That(EscapeCountdown.CalculateDuration(routes.BaselineDistanceMeters, 6f), Is.EqualTo(90f));
            var path = new List<Vector2Int>();
            Assert.That(routes.TryFindPath(routes.CoreCell, null, path), Is.True);
            Assert.That((path.Count - 1) * routes.CellSize, Is.EqualTo(219f));
            Assert.That(routes.BaselineDistanceMeters, Is.EqualTo(267f), "Opening a gate cannot increase or reset the budget.");
        }

        // 닫힌 문이 필수 통로를 막는 자산은 준비 실패로 처리합니다.
        [Test]
        public void MissingClosedGateRoute_RejectsStage()
        {
            var blueprint = new DungeonBlueprint { grid = new DungeonGridRecord { width = 3, depth = 1 } };
            for (int x = 0; x < 3; x++) blueprint.cells.Add(new DungeonCellRecord { coordinate = new Vector2Int(x, 0) });
            blueprint.spawns.Add(new DungeonSpawnRecord { contentKey = EchoVaultStageContract.VaultCoreKey, cell = Vector2Int.zero });
            blueprint.spawns.Add(new DungeonSpawnRecord { contentKey = EchoVaultStageContract.ExtractionKey, cell = new Vector2Int(2, 0) });
            blueprint.spawns.Add(new DungeonSpawnRecord { contentKey = EchoVaultStageContract.EmergencyGateKey, spawnId = "gate", cell = Vector2Int.right });
            Assert.Throws<InvalidOperationException>(() => new EscapeRouteService(blueprint));
        }

        // 기존 사망 API와 신규 시간 초과 API 모두 첫 원인과 단일 실패 이벤트를 보존합니다.
        [Test]
        public void FailureReason_IsRecordedExactlyOnceAndClearedOnReset()
        {
            var host = new GameObject("M9_Failure_Test");
            try
            {
                var mission = host.AddComponent<MissionDirector>();
                int failures = 0;
                mission.MissionFailed += () => failures++;
                Assert.That(mission.FailMission(MissionFailureReason.EscapeTimeout), Is.True);
                Assert.That(mission.FailMission(), Is.False);
                Assert.That(failures, Is.EqualTo(1));
                Assert.That(mission.FailureReason, Is.EqualTo(MissionFailureReason.EscapeTimeout));
                mission.ResetMission();
                Assert.That(mission.FailureReason, Is.EqualTo(MissionFailureReason.None));
                Assert.That(mission.FailMission(), Is.True);
                Assert.That(mission.FailureReason, Is.EqualTo(MissionFailureReason.DroneDestroyed));
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }
    }
}
