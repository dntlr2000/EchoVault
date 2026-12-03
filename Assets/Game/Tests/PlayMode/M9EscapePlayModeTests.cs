using System.Collections;
using System.Linq;
using System.Reflection;
using AiCharacterKit.Core;
using AiCharacterKit.Unity.Actions;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CodexRemix1.Game.Tests.PlayMode
{
    public sealed class M9EscapePlayModeTests
    {
        private EditorInputTestScope inputScope;
        private DungeonStageBootstrap stage;
        private PlayerDroneController player;
        private MissionDirector mission;

        // 실제 대표 Stage를 초기화하고 전투만 경직시켜 탈출의 시간·충돌 계약을 격리합니다.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            inputScope = new EditorInputTestScope();
            Time.timeScale = 1f;
            EchoVaultRunCoordinator.RequestRepresentativeRun();
            yield return SceneManager.LoadSceneAsync("M2_EchoVault");
            yield return WaitForStage();
        }

        // 가속 시계·일시정지·입력 정책을 후속 테스트와 사용자에게 남기지 않습니다.
        [TearDown]
        public void TearDown()
        {
            GameSessionController.Instance?.SetPaused(false);
            Time.timeScale = 1f;
            inputScope?.Dispose();
            EchoVaultRunCoordinator.RequestRepresentativeRun();
        }

        // 회수 전 예고·자동 안내·닫힌 문 우회·완전 개방 후 단축·4Hz 상한을 검사합니다.
        [UnityTest]
        public IEnumerator Acquisition_StartsOnceAndFullyOpenGateShortensOnlyRoute()
        {
            MissionEscapeController escape = mission.Escape;
            Assert.That(escape.IsPrepared, Is.True);
            Assert.That(escape.Snapshot.TotalSeconds, Is.EqualTo(90f));
            Assert.That(escape.IsActive, Is.False);
            yield return new WaitForSeconds(0.3f);
            Assert.That(escape.Snapshot.RemainingSeconds, Is.EqualTo(90f));
            StartEscape();
            float initial = escape.Snapshot.RemainingSeconds;
            Assert.That(mission.AcquireCore(), Is.False);
            yield return new WaitForSeconds(0.3f);
            Assert.That(escape.Snapshot.RemainingSeconds, Is.LessThan(initial));
            Assert.That(Object.FindAnyObjectByType<MissionObjectivePresenter>().HasVisibleMarker, Is.True);
            Assert.That(Object.FindAnyObjectByType<EscapeRoutePresenter>().IsVisible, Is.True);
            int revision = escape.RouteRevision;
            yield return new WaitForSeconds(0.3f);
            Assert.That(escape.RouteRevision, Is.EqualTo(revision), "Stationary route should not rebuild each frame.");
            float closedDistance = escape.Snapshot.RouteDistanceMeters;
            VaultDoor gate = stage.ContentBinder.FindByStableId(EchoVaultStageContract.EmergencyGateStableId).GetComponent<VaultDoor>();
            Assert.That(gate.TryOpenEmergencyBypass(), Is.True);
            yield return new WaitForSeconds(0.3f);
            Assert.That(gate.IsFullyOpen, Is.False);
            Assert.That(escape.Snapshot.RouteDistanceMeters, Is.EqualTo(closedDistance).Within(0.05f));
            yield return new WaitForSeconds(2f);
            Assert.That(gate.IsFullyOpen, Is.True);
            Assert.That(escape.Snapshot.RouteDistanceMeters, Is.LessThan(closedDistance - 40f));
            Assert.That(escape.Snapshot.TotalSeconds, Is.EqualTo(90f));
        }

        // 메뉴·포커스 정지는 시간을 고정하지만 통신 패널을 열어도 카운트다운은 계속됩니다.
        [UnityTest]
        public IEnumerator PauseAndFocus_StopClockButChatIsRealtime()
        {
            StartEscape();
            var session = GameSessionController.Instance;
            session.SetPaused(true);
            float paused = mission.Escape.Snapshot.RemainingSeconds;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(mission.Escape.Snapshot.RemainingSeconds, Is.EqualTo(paused).Within(0.01f));
            session.SetPaused(false);
            yield return null;
            session.HandleFocusState(false);
            float focus = mission.Escape.Snapshot.RemainingSeconds;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(session.IsFocusPause, Is.True);
            Assert.That(mission.Escape.Snapshot.RemainingSeconds, Is.EqualTo(focus).Within(0.01f));
            session.HandleFocusState(true);
            Assert.That(session.IsPaused, Is.True, "Regaining focus must not auto-resume.");
            session.SetPaused(false);
            Object.FindAnyObjectByType<NoraPresentationDriver>().SetPanelOpen(true);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(mission.Escape.Snapshot.RemainingSeconds, Is.LessThan(focus - 0.4f));
        }

        // Update를 실행하지 않은 마감 프레임에도 추출 API가 0초 실패를 먼저 확정합니다.
        [UnityTest]
        public IEnumerator ZeroSecondExtraction_FailsOnceWithoutDestroyingDroneAndRestartsSameStage()
        {
            StartEscape();
            var escape = mission.Escape;
            escape.enabled = false;
            float health = player.GetComponent<DamageReceiver>().CurrentHealth;
            int failedEvents = 0;
            mission.MissionFailed += () => failedEvents++;
            Time.timeScale = 30f;
            yield return new WaitForSeconds(90.1f);
            Time.timeScale = 1f;
            Assert.That(mission.BeginFinalChoice(), Is.False);
            Assert.That(mission.FailureReason, Is.EqualTo(MissionFailureReason.EscapeTimeout));
            Assert.That(mission.FailMission(), Is.False);
            Assert.That(failedEvents, Is.EqualTo(1));
            Assert.That(player.GetComponent<DamageReceiver>().CurrentHealth, Is.EqualTo(health));
            Assert.That(escape.Snapshot.RemainingSeconds, Is.Zero);
            int seed = stage.CurrentStage.ActiveSeed;
            string hash = stage.CurrentStage.FinalBlueprintHash;
            Object.FindAnyObjectByType<GameFlowController>().RestartMission();
            yield return null;
            yield return WaitForStage();
            Assert.That(stage.CurrentStage.ActiveSeed, Is.EqualTo(seed));
            Assert.That(stage.CurrentStage.FinalBlueprintHash, Is.EqualTo(hash));
            Assert.That(mission.FailureReason, Is.EqualTo(MissionFailureReason.None));
            Assert.That(mission.Escape.IsActive, Is.False);
            Assert.That(mission.Escape.RouteWorldPoints, Is.Empty);
        }

        // 생존 추출은 시계를 멈추며 두 최종 선택 모두 기다린 뒤 정상 확정할 수 있습니다.
        [UnityTest]
        public IEnumerator Extraction_StopsClockForBothUntimedChoices()
        {
            foreach (MissionFinalChoice choice in new[] { MissionFinalChoice.ReleaseNora, MissionFinalChoice.DestroyCore })
            {
                StartEscape();
                Assert.That(mission.BeginFinalChoice(), Is.True);
                float remaining = mission.Escape.Snapshot.RemainingSeconds;
                Time.timeScale = 30f;
                yield return new WaitForSeconds(100f);
                Time.timeScale = 1f;
                Assert.That(mission.Escape.Snapshot.RemainingSeconds, Is.EqualTo(remaining));
                Assert.That(mission.HasFailed, Is.False);
                Assert.That(mission.ResolveFinalChoice(choice), Is.True);
                Assert.That(mission.FinalChoice, Is.EqualTo(choice));
                if (choice == MissionFinalChoice.ReleaseNora)
                {
                    EchoVaultRunCoordinator.RequestRepresentativeRun();
                    yield return SceneManager.LoadSceneAsync("M2_EchoVault");
                    yield return WaitForStage();
                }
            }
        }

        // 실제 피해 경로의 사망은 시간 초과와 구분되고 살아 있던 탈출 시계도 멈춥니다.
        [UnityTest]
        public IEnumerator DroneDeath_UsesExistingFailureReasonAndStopsTimer()
        {
            StartEscape();
            yield return null;
            Assert.That(player.GetComponent<DamageReceiver>().TakeDamage(1000f, null), Is.True);
            Assert.That(mission.FailureReason, Is.EqualTo(MissionFailureReason.DroneDestroyed));
            float remaining = mission.Escape.Snapshot.RemainingSeconds;
            yield return new WaitForSeconds(0.3f);
            Assert.That(mission.Escape.Snapshot.RemainingSeconds, Is.EqualTo(remaining));
        }

        // 주입한 지연 응답은 시간만 경과하면 표시하고 실패·추출 뒤에는 대사와 행동을 모두 거부합니다.
        [UnityTest]
        public IEnumerator NoraFreshness_AllowsTimeOnlyButRejectsTerminalResponsesAndActions()
        {
            foreach (bool fail in new[] { false, true })
            {
                StartEscape();
                var gate = stage.ContentBinder.FindByStableId(EchoVaultStageContract.EmergencyGateStableId);
                player.TeleportTo(gate.transform.position - gate.transform.forward * 2f + Vector3.up * 0.2f);
                yield return new WaitForSeconds(0.3f);
                var captured = NoraGameContextSnapshot.Capture(mission, player, stage);
                var grounding = new NpcGroundingSnapshot("", "", null, null, NoraRuntimeContextProvider.CreateFacts(captured));
                var coordinator = Object.FindAnyObjectByType<NpcActionCoordinator>();
                var definition = coordinator.CreateTriggerDefinitions().First(item => item.ActionId == NoraActionIds.OpenEmergencyGate);
                var request = new AiNpcRequest("nora", "NORA", "", "", "", NpcEmotion.Neutral, "비상문 열어줘", grounding);
                var response = new AiNpcResponse("복귀 경로를 확보하겠습니다.", NpcEmotion.Neutral, NpcGesture.None, new[] { definition.TriggerId });
                var context = new NpcActionContext(request, response, definition);
                var presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
                SetPresentationField(presentation, "lastContextSnapshot", captured);
                SetPresentationField(presentation, "expectingConversationPresentation", true);
                yield return new WaitForSeconds(1.1f);
                var current = NoraGameContextSnapshot.Capture(mission, player, stage);
                Assert.That(current.escapeRemainingSeconds, Is.LessThan(captured.escapeRemainingSeconds));
                Assert.That(current.snapshotId, Is.EqualTo(captured.snapshotId));
                Assert.That(NoraRuntimeContextProvider.MatchesCurrentState(grounding, mission, player, stage), Is.True);
                var handler = Object.FindAnyObjectByType<NoraOpenEmergencyGateHandler>();
                Assert.That(handler.CanExecute(context, out string reason), Is.True, reason);
                presentation.PresentDialogue("요청 시점 관찰에 근거한 AI 테스트 응답");
                Assert.That(presentation.DialogueText, Does.Contain("AI 테스트 응답"));
                if (fail) mission.FailMission(MissionFailureReason.EscapeTimeout);
                else Assert.That(mission.BeginFinalChoice(), Is.True);
                string before = presentation.DialogueText;
                presentation.PresentDialogue("종료 후 도착한 폐기 대상 응답");
                Assert.That(presentation.DialogueText, Is.EqualTo(before));
                Assert.That(NoraRuntimeContextProvider.MatchesCurrentState(grounding, mission, player, stage), Is.False);
                Assert.That(handler.CanExecute(context, out _), Is.False);
                Assert.That(handler.ExecutionCount, Is.Zero);
                if (!fail)
                {
                    EchoVaultRunCoordinator.RequestRepresentativeRun();
                    yield return SceneManager.LoadSceneAsync("M2_EchoVault");
                    yield return WaitForStage();
                }
            }
        }

        // 네트워크 연결 없이 표시 직전의 상태만 구성하며 실제 Backend 품질을 주장하지 않습니다.
        private static void SetPresentationField(NoraPresentationDriver target, string fieldName, object value)
        {
            FieldInfo field = typeof(NoraPresentationDriver).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(target, value);
        }

        // 출구 Trigger 밖의 코어 방에서 공개 미션 상호작용으로 카운트다운을 시작합니다.
        private void StartEscape()
        {
            foreach (var identity in stage.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey))
                Assert.That(identity.GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            var routes = new EscapeRouteService(stage.CurrentStage.Blueprint);
            player.TeleportTo(stage.CurrentStage.Root.transform.TransformPoint(routes.CellToLocal(stage.CurrentStage.Blueprint.exit)) + Vector3.up * 0.2f);
            var core = stage.ContentBinder.FindByStableId(EchoVaultStageContract.VaultCoreStableId).GetComponent<VaultCoreObjective>();
            Assert.That(core.InteractionPrompt, Does.Contain("90초"));
            Assert.That(core.Acquire(), Is.True);
            Assert.That(mission.Escape.IsActive, Is.True);
        }

        // Stage 준비와 전투 격리를 매 Scene 교체 뒤 같은 절차로 수행합니다.
        private IEnumerator WaitForStage()
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            do
            {
                stage = Object.FindAnyObjectByType<DungeonStageBootstrap>();
                if (stage != null && stage.IsReady) break;
                yield return null;
            } while (Time.realtimeSinceStartup < deadline);
            Assert.That(stage != null && stage.IsReady, Is.True, stage != null ? stage.FailureMessage : "Missing Stage");
            player = Object.FindAnyObjectByType<PlayerDroneController>();
            mission = MissionDirector.Instance;
            Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
            foreach (var turret in Object.FindObjectsByType<SecurityTurret>()) turret.Stun(600f);
            foreach (var orb in Object.FindObjectsByType<PatrolOrb>()) orb.Stun(600f);
            foreach (var laser in Object.FindObjectsByType<LaserGrid>()) { laser.SetActiveState(false); laser.enabled = false; }
            yield return null;
        }
    }
}
