using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using AiCharacterKit.Core;
using AiCharacterKit.Unity;
using AiCharacterKit.Unity.Actions;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CodexRemix1.Game.Tests.PlayMode
{
    public sealed class M7NoraContextPlayModeTests
    {
        // 각 검증을 고정 대표 Stage와 초기화된 진행 데이터에서 시작합니다.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            EchoVaultRunProgression.ClearForTests();
            EchoVaultRunCoordinator.RequestRepresentativeRun();
            yield return SceneManager.LoadSceneAsync("M2_EchoVault", LoadSceneMode.Single);
            yield return WaitForReadyBootstrap();
        }

        // 다른 테스트나 수동 Play Mode에 런 선택 상태를 남기지 않습니다.
        [TearDown]
        public void TearDown()
        {
            EchoVaultRunCoordinator.RequestRepresentativeRun();
            EchoVaultRunProgression.ClearForTests();
        }

        // 한 턴의 신뢰 컨텍스트가 실제 플레이어·임무·Stage 상태와 정적 게임 규칙을 함께 담는지 검증합니다.
        [UnityTest]
        public IEnumerator TrustedContext_ReflectsAuthoritativeGameStateAndOfflineRules()
        {
            GameFlowController flow = Object.FindAnyObjectByType<GameFlowController>();
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            flow.StartMissionImmediately();
            yield return null;

            NoraGameContextSnapshot snapshot = NoraGameContextSnapshot.Capture(
                MissionDirector.Instance,
                player,
                bootstrap);
            string trustedContext = presentation.GameKnowledgeProfile.BuildTrustedContext(
                snapshot,
                "내 다음 목표는 뭐야?");

            Assert.That(snapshot.health, Is.EqualTo(player.GetComponent<DamageReceiver>().CurrentHealth).Within(0.11f));
            Assert.That(snapshot.missionPhase, Is.EqualTo(MissionPhase.ActivatingRelays.ToString()));
            Assert.That(snapshot.relaysRequired, Is.EqualTo(2));
            Assert.That(snapshot.hasNextObjective, Is.True);
            Assert.That(snapshot.runKind, Is.EqualTo("Representative"));
            Assert.That(snapshot.runSeed, Is.EqualTo(EchoVaultStageContract.Seed));
            Assert.That(snapshot.voiceInputEnabled, Is.False);
            Assert.That(snapshot.voiceOutputEnabled, Is.False);
            Assert.That(Encoding.UTF8.GetByteCount(trustedContext), Is.LessThanOrEqualTo(16 * 1024));
            Assert.That(NoraGameContextSnapshot.TryReadSnapshotId(trustedContext, out string parsedId), Is.True);
            Assert.That(parsedId, Is.EqualTo(snapshot.snapshotId));
            Assert.That(trustedContext, Does.Contain("왼쪽 마우스 버튼 펄스 공격"));
            Assert.That(trustedContext, Does.Contain("장비 장착"));
            Assert.That(trustedContext, Does.Contain("\"generationMode\":\"backend_ai\""));
            Assert.That(trustedContext, Does.Contain("\"topic\":\"current_objective\""));
            Assert.That(trustedContext, Does.Contain("현재 다음 목표=전력 중계기 복구 (0/2)"));

            Assert.That(presentation.GameKnowledgeProfile.TryCreateLocalAnswer(
                "적은 어떻게 공격해?",
                snapshot,
                out string attackAnswer), Is.True);
            Assert.That(attackAnswer, Does.Contain("왼쪽 마우스 버튼"));
            Assert.That(attackAnswer, Does.Contain("장비 장착이나 탄약은 없으며"));
        }

        // 요청 이후 임무 상태가 바뀌면 이전 snapshotId의 행동을 부작용 없이 거부하는지 검증합니다.
        [UnityTest]
        public IEnumerator StaleContext_RejectsDelayedActionWithoutSideEffects()
        {
            GameFlowController flow = Object.FindAnyObjectByType<GameFlowController>();
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            NpcActionCoordinator coordinator = Object.FindAnyObjectByType<NpcActionCoordinator>();
            NoraRevealNearestRelayHandler handler = Object.FindAnyObjectByType<NoraRevealNearestRelayHandler>();
            flow.StartMissionImmediately();
            yield return null;

            NoraGameContextSnapshot before = NoraGameContextSnapshot.Capture(
                MissionDirector.Instance,
                player,
                bootstrap);
            string trustedContext = presentation.GameKnowledgeProfile.BuildTrustedContext(before);
            NpcTriggerDefinition definition = coordinator.CreateTriggerDefinitions()
                .First(candidate => candidate.ActionId == NoraActionIds.RevealNearestRelay);
            var request = new AiNpcRequest(
                "nora",
                "NORA",
                string.Empty,
                string.Empty,
                string.Empty,
                NpcEmotion.Neutral,
                "다음 중계기 표시",
                trustedContext);
            var response = new AiNpcResponse(
                "가장 가까운 중계기를 표시합니다.",
                NpcEmotion.Neutral,
                NpcGesture.None,
                new[] { definition.TriggerId });
            var context = new NpcActionContext(request, response, definition);

            RelayGimmick firstRelay = bootstrap.ContentBinder
                .FindByContentKey(EchoVaultStageContract.RelayKey)[0]
                .GetComponent<RelayGimmick>();
            Assert.That(firstRelay.CompleteActivation(), Is.True);
            Assert.That(handler.CanExecute(context, out string rejectionReason), Is.False);
            Assert.That(rejectionReason, Does.Contain("게임 상태가 변경"));
            Assert.That(handler.ExecutionCount, Is.Zero);
            Assert.That(NoraGameContextSnapshot.MatchesCurrentState(
                trustedContext,
                MissionDirector.Instance,
                player,
                bootstrap), Is.False);
        }

        // Backend 대사를 유지한 채 소비자 행동 결과가 별도 보조 문구로 기록되는지 검증합니다.
        [UnityTest]
        public IEnumerator BackendDialogue_IsNotOverwrittenByActionResultBadge()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            presentation.PresentDialogue("현재 상태를 반영한 Backend 응답입니다.");
            string dialogueBefore = presentation.DialogueText;
            var result = new NpcActionResult(
                NpcActionStatus.Succeeded,
                "reveal_nearest_relay",
                NoraActionIds.RevealNearestRelay,
                "Action completed.");
            MethodInfo presentActionResult = typeof(NoraPresentationDriver).GetMethod(
                "PresentActionResult",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(presentActionResult, Is.Not.Null);

            presentActionResult.Invoke(presentation, new object[] { result, false });
            yield return null;

            Assert.That(presentation.DialogueText, Is.EqualTo(dialogueBefore));
            Assert.That(presentation.ActionResultText, Does.Contain("목표 위치 표시"));
            Assert.That(presentation.ActionResultText, Does.Contain("완료"));
        }

        // 연결 불가 BackendActions 요청이 현재 상태 답변과 원문 초안을 복구하고 입력 잠금을 남기지 않는지 검증합니다.
        [UnityTest]
        public IEnumerator BackendFailure_RestoresDraftAndFallsBackWithoutExecutingAction()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            NpcConversationBehaviour conversation = Object.FindAnyObjectByType<NpcConversationBehaviour>();
            NoraRevealNearestRelayHandler reveal = Object.FindAnyObjectByType<NoraRevealNearestRelayHandler>();
            SetPrivateField(conversation, "actionBackendEndpoint", "http://127.0.0.1:1/v3/npc/respond");
            SetPrivateField(conversation, "backendTimeoutSeconds", 1);
            Assert.That(conversation.TrySetConversationMode(NpcConversationMode.BackendActions), Is.True);

            Task<bool> request = presentation.SubmitChatAsync("내 체력 상황 알려줘");
            yield return WaitForTask(request, 8f);

            Assert.That(request.Result, Is.False);
            Assert.That(presentation.IsBusy, Is.False);
            Assert.That(presentation.DraftText, Is.EqualTo("내 체력 상황 알려줘"));
            Assert.That(presentation.DialogueText, Does.Contain("현재 체력은"));
            Assert.That(presentation.StatusText, Does.Contain("OFFLINE 안전 응답"));
            Assert.That(presentation.BackendConnectionState,
                Is.EqualTo(NoraBackendConnectionState.Unreachable)
                    .Or.EqualTo(NoraBackendConnectionState.TimedOut));
            Assert.That(reveal.ExecutionCount, Is.Zero);
        }

        // 테스트 전용으로 직렬화 private 값을 바꿔 실제 연결 실패 경로를 제한 시간 안에 구성합니다.
        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        // 비동기 Backend 작업이 제한 시간 안에 정상 종료되고 예외가 누락되지 않았는지 확인합니다.
        private static IEnumerator WaitForTask(Task task, float timeoutSeconds)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(task.IsCompleted, Is.True, "NORA Backend task timed out.");
            Assert.That(task.IsFaulted, Is.False, task.Exception != null ? task.Exception.ToString() : string.Empty);
            Assert.That(task.IsCanceled, Is.False);
        }

        // 대표 Scene Bootstrap이 준비되거나 명시적 실패를 반환할 때까지만 기다립니다.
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
            Assert.Fail("Representative Bootstrap did not become ready: " +
                (failed != null ? failed.FailureMessage : "missing Bootstrap"));
        }
    }
}
