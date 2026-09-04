using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using AiCharacterKit.Core;
using AiCharacterKit.Unity;
using AiCharacterKit.Unity.Actions;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CodexRemix1.Game.Tests.PlayMode
{
    public sealed class M3NoraOfflinePlayModeTests
    {
        private EditorInputTestScope inputScope;

        // 배치 검증이 변경한 입력 정책은 각 테스트 직후 복원합니다.
        [TearDown]
        public void TearDown()
        {
            inputScope?.Dispose();
            inputScope = null;
        }

        // 각 M3 검증 전에 NORA가 연결된 실제 M2 대표 Baked Scene을 새로 로드합니다.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            inputScope = new EditorInputTestScope();
            AsyncOperation load = SceneManager.LoadSceneAsync("M2_EchoVault", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            while (!load.isDone)
                yield return null;
            yield return WaitForReadyBootstrap();
        }

        // 잘못된 단계의 목표 표시는 부작용 없이 거부되고 유효 단계에서는 한 대상만 강조하는지 검증합니다.
        [UnityTest]
        public IEnumerator RevealNearestRelay_RejectsWrongStateThenRevealsOnePendingTarget()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            NoraRevealNearestRelayHandler handler = Object.FindAnyObjectByType<NoraRevealNearestRelayHandler>();
            GameFlowController flow = Object.FindAnyObjectByType<GameFlowController>();
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            Assert.That(presentation, Is.Not.Null);

            Task<NpcActionResult> deniedTask =
                presentation.SubmitQuickCommandAsync(NoraActionIds.RevealNearestRelay);
            yield return WaitForTask(deniedTask);
            Assert.That(deniedTask.Result.Status, Is.EqualTo(NpcActionStatus.Rejected));
            Assert.That(handler.ExecutionCount, Is.Zero);
            Assert.That(CountRelayReveals(bootstrap), Is.Zero);

            flow.StartMissionImmediately();
            Task<NpcActionResult> allowedTask =
                presentation.SubmitQuickCommandAsync(NoraActionIds.RevealNearestRelay);
            yield return WaitForTask(allowedTask);
            Assert.That(allowedTask.Result.Status, Is.EqualTo(NpcActionStatus.Succeeded));
            Assert.That(handler.ExecutionCount, Is.EqualTo(1));
            Assert.That(CountRelayReveals(bootstrap), Is.EqualTo(1));
            Assert.That(handler.LastRevealedRelayId, Is.Not.Empty);
            Assert.That(presentation.DialogueText, Does.Contain("거리와 방향 표식"));
            Assert.That(presentation.DialogueText, Does.Not.Contain("강조 신호"));
        }

        // 같은 프레임의 중복 빠른 명령이 로컬 제출 게이트에서 거부되고 소비자 행동은 정확히 한 번만 실행되는지 검증합니다.
        [UnityTest]
        public IEnumerator DuplicateRevealRequests_ExecuteExactlyOnce()
        {
            GameFlowController flow = Object.FindAnyObjectByType<GameFlowController>();
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            NoraRevealNearestRelayHandler handler = Object.FindAnyObjectByType<NoraRevealNearestRelayHandler>();
            flow.StartMissionImmediately();

            Task<NpcActionResult> first =
                presentation.SubmitQuickCommandAsync(NoraActionIds.RevealNearestRelay);
            Task<NpcActionResult> duplicate =
                presentation.SubmitQuickCommandAsync(NoraActionIds.RevealNearestRelay);
            yield return WaitForTask(first);
            yield return WaitForTask(duplicate);

            Assert.That(first.Result, Is.Not.Null);
            Assert.That(first.Result.Status, Is.EqualTo(NpcActionStatus.Succeeded));
            Assert.That(duplicate.Result, Is.Null);
            Assert.That(handler.ExecutionCount, Is.EqualTo(1));
        }

        // Backend 대화 컴포넌트가 꺼져도 신뢰된 빠른 명령은 로컬 권한 라우터에서 정상 실행되는지 검증합니다.
        [UnityTest]
        public IEnumerator QuickCommand_DoesNotDependOnConversationBackend()
        {
            NpcConversationBehaviour conversation = Object.FindAnyObjectByType<NpcConversationBehaviour>();
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            NoraRevealNearestRelayHandler handler = Object.FindAnyObjectByType<NoraRevealNearestRelayHandler>();
            Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
            conversation.enabled = false;
            yield return null;

            Task<NpcActionResult> command =
                presentation.SubmitQuickCommandAsync(NoraActionIds.RevealNearestRelay);
            yield return WaitForTask(command);

            Assert.That(command.Result, Is.Not.Null);
            Assert.That(command.Result.Status, Is.EqualTo(NpcActionStatus.Succeeded));
            Assert.That(handler.ExecutionCount, Is.EqualTo(1));
        }

        // 비상문 우회가 잘못된 단계에서는 닫힌 상태를 보존하고 경보·거리 조건에서만 1회 열리는지 검증합니다.
        [UnityTest]
        public IEnumerator EmergencyGate_RejectsProgressSkipAndOpensOnceDuringAlarmEscape()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            NoraOpenEmergencyGateHandler handler = Object.FindAnyObjectByType<NoraOpenEmergencyGateHandler>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            GameFlowController flow = Object.FindAnyObjectByType<GameFlowController>();
            DungeonSpawnIdentity gateIdentity =
                bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.EmergencyGateStableId);
            VaultDoor gate = gateIdentity.GetComponent<VaultDoor>();
            flow.StartMissionImmediately();

            player.TeleportTo(gateIdentity.transform.position + Vector3.up * 0.2f);
            Task<NpcActionResult> deniedTask =
                presentation.SubmitQuickCommandAsync(NoraActionIds.OpenEmergencyGate);
            yield return WaitForTask(deniedTask);
            Assert.That(deniedTask.Result.Status, Is.EqualTo(NpcActionStatus.Rejected));
            Assert.That(gate.IsOpen, Is.False);
            Assert.That(handler.ExecutionCount, Is.Zero);

            CompleteRelaysAndAcquireCore(bootstrap);
            Assert.That(Object.FindAnyObjectByType<MissionDirector>().Phase, Is.EqualTo(MissionPhase.AlarmEscape));
            Assert.That(gate.IsOpen, Is.False);
            player.TeleportTo(gateIdentity.transform.position + Vector3.up * 0.2f);
            Task<NpcActionResult> allowedTask =
                presentation.SubmitQuickCommandAsync(NoraActionIds.OpenEmergencyGate);
            yield return WaitForTask(allowedTask);
            Assert.That(allowedTask.Result.Status, Is.EqualTo(NpcActionStatus.Succeeded));
            Assert.That(gate.IsOpen, Is.True);
            Assert.That(handler.ExecutionCount, Is.EqualTo(1));
            Assert.That(handler.LastOpenedGateStableId, Is.EqualTo(EchoVaultStageContract.EmergencyGateStableId));

            Task<NpcActionResult> repeatedTask =
                presentation.SubmitQuickCommandAsync(NoraActionIds.OpenEmergencyGate);
            yield return WaitForTask(repeatedTask);
            Assert.That(repeatedTask.Result.Status, Is.EqualTo(NpcActionStatus.Rejected));
            Assert.That(handler.ExecutionCount, Is.EqualTo(1));
        }

        // 긴급 수리가 실제 손상에만 1회 적용되고 Scene 재시작 뒤 새 사용권으로 초기화되는지 검증합니다.
        [UnityTest]
        public IEnumerator EmergencyRepair_RequiresDamageAndResetsUsageAfterRestart()
        {
            DungeonStageBootstrap originalBootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            GameFlowController flow = Object.FindAnyObjectByType<GameFlowController>();
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            NoraEmergencyRepairHandler handler = Object.FindAnyObjectByType<NoraEmergencyRepairHandler>();
            DamageReceiver health = Object.FindAnyObjectByType<PlayerDroneController>().GetComponent<DamageReceiver>();
            flow.StartMissionImmediately();

            Task<NpcActionResult> fullHealthTask =
                presentation.SubmitQuickCommandAsync(NoraActionIds.EmergencyRepair);
            yield return WaitForTask(fullHealthTask);
            Assert.That(fullHealthTask.Result.Status, Is.EqualTo(NpcActionStatus.Rejected));
            Assert.That(handler.ExecutionCount, Is.Zero);

            Assert.That(health.TakeDamage(60f, presentation.gameObject), Is.True);
            float damagedHealth = health.CurrentHealth;
            Task<NpcActionResult> repairTask =
                presentation.SubmitQuickCommandAsync(NoraActionIds.EmergencyRepair);
            yield return WaitForTask(repairTask);
            Assert.That(repairTask.Result.Status, Is.EqualTo(NpcActionStatus.Succeeded));
            Assert.That(health.CurrentHealth, Is.GreaterThan(damagedHealth));
            Assert.That(handler.ExecutionCount, Is.EqualTo(1));

            Task<NpcActionResult> repeatedTask =
                presentation.SubmitQuickCommandAsync(NoraActionIds.EmergencyRepair);
            yield return WaitForTask(repeatedTask);
            Assert.That(repeatedTask.Result.Status, Is.EqualTo(NpcActionStatus.Rejected));
            Assert.That(handler.ExecutionCount, Is.EqualTo(1));

            flow.RestartMission();
            yield return WaitForReloadedBootstrap(originalBootstrap);
            NoraEmergencyRepairHandler reloadedHandler = Object.FindAnyObjectByType<NoraEmergencyRepairHandler>();
            NoraPresentationDriver reloadedPresentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            DamageReceiver reloadedHealth =
                Object.FindAnyObjectByType<PlayerDroneController>().GetComponent<DamageReceiver>();
            Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
            Assert.That(reloadedHandler.ExecutionCount, Is.Zero);
            Assert.That(reloadedHealth.TakeDamage(20f, reloadedPresentation.gameObject), Is.True);
            Task<NpcActionResult> resetTask =
                reloadedPresentation.SubmitQuickCommandAsync(NoraActionIds.EmergencyRepair);
            yield return WaitForTask(resetTask);
            Assert.That(resetTask.Result.Status, Is.EqualTo(NpcActionStatus.Succeeded));
            Assert.That(reloadedHandler.ExecutionCount, Is.EqualTo(1));
        }

        // 복구 가능한 대화 오류가 요청 잠금을 남기지 않고 다음 유효 Mock 행동을 허용하는지 검증합니다.
        [UnityTest]
        public IEnumerator InvalidConversationRequest_DoesNotLockLaterOfflineAction()
        {
            NpcConversationBehaviour conversation = Object.FindAnyObjectByType<NpcConversationBehaviour>();
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            GameFlowController flow = Object.FindAnyObjectByType<GameFlowController>();
            MissionDirector mission = Object.FindAnyObjectByType<MissionDirector>();
            MissionPhase originalPhase = mission.Phase;

            Task<bool> invalidTask = conversation.SubmitAsync("   ");
            yield return WaitForTask(invalidTask);
            Assert.That(invalidTask.Result, Is.False);
            Assert.That(conversation.IsRequestInProgress, Is.False);
            Assert.That(mission.Phase, Is.EqualTo(originalPhase));

            flow.StartMissionImmediately();
            Task<NpcActionResult> validTask =
                presentation.SubmitQuickCommandAsync(NoraActionIds.RevealNearestRelay);
            yield return WaitForTask(validTask);
            Assert.That(validTask.Result.Status, Is.EqualTo(NpcActionStatus.Succeeded));
            Assert.That(conversation.IsRequestInProgress, Is.False);
        }

        // 명시적 Mock 자유 문장이 NORA 응답을 표시하되 행동이나 미션 진행을 실행하지 않는지 검증합니다.
        [UnityTest]
        public IEnumerator ExplicitMockFreeText_UsesConversationPathWithoutExecutingAnAction()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            NpcConversationBehaviour originalConversation =
                Object.FindAnyObjectByType<NpcConversationBehaviour>();
            NpcActionCoordinator actionCoordinator =
                Object.FindAnyObjectByType<NpcActionCoordinator>();
            MissionDirector mission = Object.FindAnyObjectByType<MissionDirector>();
            NoraRevealNearestRelayHandler reveal = Object.FindAnyObjectByType<NoraRevealNearestRelayHandler>();
            NoraOpenEmergencyGateHandler gate = Object.FindAnyObjectByType<NoraOpenEmergencyGateHandler>();
            NoraEmergencyRepairHandler repair = Object.FindAnyObjectByType<NoraEmergencyRepairHandler>();
            MissionPhase originalPhase = mission.Phase;

            CharacterProfile character = GetPrivateField<CharacterProfile>(
                originalConversation,
                "characterProfile");
            GameObject isolatedRoot = new GameObject("NORA_Explicit_Mock_Test");
            isolatedRoot.SetActive(false);
            NpcConversationBehaviour mockConversation =
                isolatedRoot.AddComponent<NpcConversationBehaviour>();
            SetPrivateField(mockConversation, "characterProfile", character);
            SetPrivateField(mockConversation, "presentationDriverSource", presentation);
            SetPrivateField(mockConversation, "conversationMode", NpcConversationMode.Mock);
            SetPrivateField(mockConversation, "actionCoordinator", actionCoordinator);
            SetPrivateField(presentation, "conversation", mockConversation);
            SetPrivateField(presentation, "conversationMode", NpcConversationMode.Mock);
            isolatedRoot.SetActive(true);
            yield return null;

            Task<bool> chatTask = presentation.SubmitChatAsync("안녕 NORA");
            yield return WaitForTask(chatTask);

            Assert.That(chatTask.Result, Is.True);
            Assert.That(presentation.LastActionResult, Is.Not.Null);
            Assert.That(presentation.LastActionResult.Status, Is.EqualTo(NpcActionStatus.NoMatch));
            Assert.That(mission.Phase, Is.EqualTo(originalPhase));
            Assert.That(reveal.ExecutionCount, Is.Zero);
            Assert.That(gate.ExecutionCount, Is.Zero);
            Assert.That(repair.ExecutionCount, Is.Zero);
            Assert.That(presentation.DialogueText, Does.StartWith("NORA:"));
            Assert.That(presentation.DialogueText, Does.Not.StartWith("DRONE:"));
            Object.Destroy(isolatedRoot);
        }

        // 테스트가 공식 컴포넌트의 직렬화 private 값을 제한된 격리 구성에 주입하게 합니다.
        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        // 테스트가 기존 Scene의 직렬화 private 참조를 읽어 격리 구성에서 재사용하게 합니다.
        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            return (T)field.GetValue(target);
        }

        // 실제 UI Toolkit TextField가 한글 문자열을 보존하고 포커스 해제 시 조작 차단을 복구하는지 검증합니다.
        [UnityTest]
        public IEnumerator KoreanText_IsAcceptedByRuntimeTextField()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            UIDocument document = presentation.GetComponent<UIDocument>();
            Assert.That(document, Is.Not.Null);
            TextField field = document.rootVisualElement.Q<TextField>("nora-chat-text-field");
            Assert.That(field, Is.Not.Null);

            field.Focus();
            yield return null;
            field.value = "한글 입력";

            Assert.That(presentation.DraftText, Is.EqualTo("한글 입력"));
            Assert.That(presentation.IsTextEntryFocused, Is.True);
            Assert.That(player.IsExternalInputSuppressed, Is.True);

            field.Blur();
            yield return null;
            Assert.That(presentation.IsTextEntryFocused, Is.False);
            Assert.That(player.IsExternalInputSuppressed, Is.False);
        }

        // 코드가 초안을 교체한 뒤 caret을 유효 범위로 복구해 다음 한글 입력에서 예외가 나지 않는지 검증합니다.
        [UnityTest]
        public IEnumerator ProgrammaticDraftRestore_RepairsSelectionBeforeFurtherKoreanInput()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            TextField field = RequireChatField(presentation);
            field.SetValueWithoutNotify("더 길었던 이전 초안");
            field.SelectRange(field.value.Length, field.value.Length);
            field.SetValueWithoutNotify(string.Empty);
            MethodInfo restore = typeof(NoraPresentationDriver).GetMethod(
                "RestoreSubmittedDraft",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(restore, Is.Not.Null);

            restore.Invoke(presentation, new object[] { "한글" });
            Assert.That(field.cursorIndex, Is.InRange(0, field.value.Length));
            Assert.That(field.selectIndex, Is.InRange(0, field.value.Length));
            Assert.That(field.maxLength, Is.LessThan(0), "IME composition must finish before submit-length validation.");

            field.Focus();
            yield return null;
            SendTextToFocusedEditor(field, " 입력");
            yield return null;

            Assert.That(presentation.DraftText, Is.EqualTo("한글 입력"));
        }

        // 테마·편집 영역의 실제 크기와 hit-test를 검사한 뒤 가상 마우스 클릭으로 한글 편집 포커스를 얻습니다.
        [UnityTest]
        public IEnumerator ChatInput_ReceivesPointerFocusAndTextEvents()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            UIDocument document = presentation.GetComponent<UIDocument>();
            Assert.That(document.panelSettings.themeStyleSheet, Is.Not.Null, "Runtime controls require the default theme.");
            yield return null;
            yield return null;
            TextField field = RequireChatField(presentation);
            VisualElement editor = field.Q<VisualElement>(className: TextField.inputUssClassName);
            Assert.That(editor, Is.Not.Null);
            Assert.That(editor.worldBound.width, Is.GreaterThan(200f));
            Assert.That(editor.worldBound.height, Is.GreaterThan(20f));
            Assert.That(field.worldBound.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(field.worldBound.xMax * MissionUiLayout.Scale, Is.LessThanOrEqualTo(Screen.width));
            VisualElement picked = field.panel.Pick(editor.worldBound.center);
            Assert.That(picked == field || field.Contains(picked), Is.True, "The visible editing area must receive pointer events.");

            yield return ClickChatInput(field);
            Assert.That(presentation.IsTextEntryFocused, Is.True, "Focus must come from Input System pointer events, not field.Focus().");
            SendTextToFocusedEditor(field, "한글 입력 테스트");
            yield return null;
            Assert.That(presentation.DraftText, Is.EqualTo("한글 입력 테스트"));
            Assert.That(Object.FindAnyObjectByType<PlayerDroneController>().IsExternalInputSuppressed, Is.True);
            yield return CaptureChatInputEvidence("nora-input-clicked");
        }

        // 응답 대기 중에도 편집과 포커스를 유지하고 오류·취소 뒤 전송 버튼만 정상 복구하는지 검증합니다.
        [UnityTest]
        public IEnumerator BusyChat_KeepsDraftEditableAndRecoversSendButton()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            TextField field = RequireChatField(presentation);
            var send = presentation.GetComponent<UIDocument>().rootVisualElement.Q<UnityEngine.UIElements.Button>("nora-chat-send-button");
            yield return ClickChatInput(field);
            presentation.SetBusy(true);
            yield return null;
            Assert.That(field.enabledInHierarchy, Is.True);
            Assert.That(field.isReadOnly, Is.False);
            Assert.That(send.enabledInHierarchy, Is.True);
            Assert.That(send.text, Is.EqualTo("취소"));
            Assert.That(presentation.IsTextEntryFocused, Is.True);
            SendTextToFocusedEditor(field, "응답 중 초안");
            yield return null;
            Assert.That(presentation.DraftText, Is.EqualTo("응답 중 초안"));

            presentation.PresentError("검증용 복구 가능한 오류");
            yield return null;
            Assert.That(send.enabledInHierarchy, Is.True);
            Assert.That(send.text, Is.EqualTo("전송"));
            Assert.That(presentation.DraftText, Is.EqualTo("응답 중 초안"));
            presentation.SetBusy(true);
            yield return null;
            presentation.PresentCancellation();
            yield return null;
            Assert.That(send.enabledInHierarchy, Is.True);
            Assert.That(send.text, Is.EqualTo("전송"));
            Assert.That(field.enabledInHierarchy, Is.True);
        }

        // 패널 닫기와 UIDocument 재활성화 뒤에도 초안·표시·실제 클릭 연결이 복구되는지 검증합니다.
        [UnityTest]
        public IEnumerator ReopenedChat_RebuildsDetachedDocumentAndPreservesDraft()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            UIDocument document = presentation.GetComponent<UIDocument>();
            TextField original = RequireChatField(presentation);
            yield return ClickChatInput(original);
            SendTextToFocusedEditor(original, "복구할 초안");
            presentation.SetPanelOpen(false);
            yield return null;
            Assert.That(document.rootVisualElement.Q("nora-chat-input-row").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(player.IsExternalInputSuppressed, Is.False);
            presentation.SetPanelOpen(true);
            yield return null;
            document.enabled = false;
            yield return null;
            document.enabled = true;
            yield return null;
            yield return null;
            TextField restored = RequireChatField(presentation);
            Assert.That(restored.value, Is.EqualTo("복구할 초안"));
            yield return ClickChatInput(restored);
            Assert.That(presentation.IsTextEntryFocused, Is.True);
            Assert.That(player.IsExternalInputSuppressed, Is.True);
            presentation.SetPanelOpen(false);
            yield return null;
            Assert.That(player.IsExternalInputSuppressed, Is.False);
        }

        // 현재 UIDocument에 연결되고 활성화된 실제 입력 컨트롤을 반환합니다.
        private static TextField RequireChatField(NoraPresentationDriver presentation)
        {
            UIDocument document = presentation.GetComponent<UIDocument>();
            TextField field = document.rootVisualElement.Q<TextField>("nora-chat-text-field");
            Assert.That(field, Is.Not.Null);
            Assert.That(field.panel, Is.Not.Null);
            Assert.That(field.enabledInHierarchy, Is.True);
            return field;
        }

        // 열린 패널에 WASD·방향키·Space·Enter·Tab을 보내도 클릭 전에는 채팅을 자동 선택하지 않는지 검사합니다.
        [UnityTest]
        public IEnumerator GameplayNavigation_DoesNotFocusVisibleChatOrReenterAfterEscape()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            TextField field = RequireChatField(presentation);
            Assert.That(field.tabIndex, Is.EqualTo(-1));
            Assert.That(presentation.IsTextEntryFocused, Is.False);
            yield return PressGameplayKeysWithoutChatFocus(presentation, player);

            field.Focus();
            yield return null;
            SendTextToFocusedEditor(field, "보존할 초안");
            VisualElement focused = field.panel.focusController.focusedElement as VisualElement;
            using (KeyUpEvent escape = KeyUpEvent.GetPooled('\0', KeyCode.Escape, EventModifiers.None))
                focused.SendEvent(escape);
            yield return null;
            Assert.That(presentation.IsTextEntryFocused, Is.False);
            yield return PressGameplayKeysWithoutChatFocus(presentation, player);
            Assert.That(presentation.DraftText, Is.EqualTo("보존할 초안"));
            presentation.SetPanelOpen(false);
            yield return null;
            presentation.SetPanelOpen(true);
            yield return null;
            Assert.That(presentation.IsTextEntryFocused, Is.False);
        }

        // 채팅창 클릭으로 IME 편집은 시작하지만 같은 클릭이 드론 발사로 흘러가지 않는지 검사합니다.
        [UnityTest]
        public IEnumerator ClickingChatInput_DoesNotFireDroneWeapon()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            player.Weapon.ResetWeapon();
            yield return ClickChatInput(RequireChatField(presentation));
            Assert.That(presentation.IsTextEntryFocused, Is.True);
            Assert.That(player.Weapon.HeatNormalized, Is.Zero);
        }

        // 공유 UI 탐색 키를 반복 주입하며 매 프레임 실제 입력 소유권이 드론에 남는지 검사합니다.
        private static IEnumerator PressGameplayKeysWithoutChatFocus(
            NoraPresentationDriver presentation, PlayerDroneController player)
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>("NoraFocusOwnershipKeyboard");
            string draft = presentation.DraftText;
            try
            {
                foreach (Key key in new[] { Key.W, Key.A, Key.S, Key.D, Key.UpArrow, Key.DownArrow, Key.Space, Key.Enter, Key.Tab })
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                    InputSystem.Update();
                    for (int frame = 0; frame < 4; frame++)
                    {
                        yield return null;
                        Assert.That(presentation.IsTextEntryFocused, Is.False, "Unexpected focus from " + key);
                        Assert.That(player.IsExternalInputSuppressed, Is.False, "Movement stolen by " + key);
                        Assert.That(presentation.DraftText, Is.EqualTo(draft));
                    }
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.Update();
                    yield return null;
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }

        // OS 조작 없이 Player 내부 가상 마우스를 통해 UI/Point와 UI/Click 입력 경로를 통과시킵니다.
        private static IEnumerator ClickChatInput(TextField field)
        {
            yield return null;
            Vector2 center = field.worldBound.center;
            Vector2 screenPosition = new Vector2(center.x * MissionUiLayout.Scale, Screen.height - center.y * MissionUiLayout.Scale);
            Mouse mouse = InputSystem.AddDevice<Mouse>("NoraUiTestMouse");
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPosition });
                InputSystem.Update();
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPosition }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
                InputSystem.Update();
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPosition });
                InputSystem.Update();
                yield return null;
                yield return null;
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        // 확정된 문자 이벤트를 실제 포커스 편집기에 전달하며 운영체제 IME 조합을 검증했다고 간주하지 않습니다.
        private static void SendTextToFocusedEditor(TextField field, string text)
        {
            var focused = field.panel.focusController.focusedElement as VisualElement;
            Assert.That(focused, Is.Not.Null);
            Assert.That(focused == field || field.Contains(focused), Is.True);
            foreach (char character in text)
            {
                using (KeyDownEvent keyEvent = KeyDownEvent.GetPooled(character, KeyCode.None, EventModifiers.None))
                    focused.SendEvent(keyEvent);
            }
        }

        // Skill Test Player 세션에서만 E 드라이브에 화면 증거를 남기며 자동 판정과 육안 검수는 구분합니다.
        private static IEnumerator CaptureChatInputEvidence(string captureName)
        {
            string sessionRoot = System.Environment.GetEnvironmentVariable("UPVR_SESSION_ROOT");
            if (string.IsNullOrEmpty(sessionRoot))
                yield break;
            string fullRoot = Path.GetFullPath(sessionRoot);
            Assert.That(fullRoot.StartsWith(@"E:\CodexValidation\", System.StringComparison.OrdinalIgnoreCase), Is.True);
            string evidenceRoot = Path.Combine(fullRoot, "ui-evidence");
            Directory.CreateDirectory(evidenceRoot);
            string screenshotPath = Path.Combine(evidenceRoot, captureName + ".png");
            ScreenCapture.CaptureScreenshot(screenshotPath);
            for (int frame = 0; frame < 120 && !File.Exists(screenshotPath); frame++)
                yield return null;
            Assert.That(File.Exists(screenshotPath), Is.True, "Player screenshot was not written.");
        }

        // M2 data cache가 선택 보상으로 한 번만 회수되고 필수 미션 단계를 변경하지 않는지 검증합니다.
        [UnityTest]
        public IEnumerator DataCache_IsOptionalIdempotentAndDoesNotAdvanceMission()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            MissionDirector mission = Object.FindAnyObjectByType<MissionDirector>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
            DungeonSpawnIdentity identity =
                bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.DataCacheStableId);
            NoraDataCache dataCache = identity.GetComponent<NoraDataCache>();
            ScanTarget scanTarget = identity.GetComponent<ScanTarget>();
            MissionPhase phaseBefore = mission.Phase;

            Assert.That(dataCache.CanInteract(player.gameObject), Is.True);
            dataCache.Interact(player.gameObject);
            Assert.That(dataCache.IsRecovered, Is.True);
            Assert.That(scanTarget.RevealCount, Is.EqualTo(1));
            Assert.That(mission.Phase, Is.EqualTo(phaseBefore));

            dataCache.Interact(player.gameObject);
            Assert.That(scanTarget.RevealCount, Is.EqualTo(1));
            Assert.That(mission.Phase, Is.EqualTo(phaseBefore));
            yield return null;
        }

        // AI Character Kit와 NORA GameObject가 없어도 대표 임무의 핵심 진행과 선택을 완료할 수 있는지 검증합니다.
        [UnityTest]
        public IEnumerator MissingNoraComponents_CoreMissionStillCompletesOffline()
        {
            NoraPresentationDriver presentation = Object.FindAnyObjectByType<NoraPresentationDriver>();
            Assert.That(presentation, Is.Not.Null);
            Object.Destroy(presentation.gameObject);
            yield return null;
            Assert.That(Object.FindAnyObjectByType<NoraPresentationDriver>(), Is.Null);
            Assert.That(Object.FindAnyObjectByType<NpcConversationBehaviour>(), Is.Null);

            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            MissionDirector mission = Object.FindAnyObjectByType<MissionDirector>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
            CompleteRelaysAndAcquireCore(bootstrap);
            DungeonSpawnIdentity extractionIdentity =
                bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.ExtractionStableId);
            player.TeleportTo(extractionIdentity.transform.position + Vector3.up * 0.2f);
            Assert.That(extractionIdentity.GetComponent<ExtractionZone>().TryExtract(player.gameObject), Is.True);
            Assert.That(mission.ResolveFinalChoice(MissionFinalChoice.DestroyCore), Is.True);
            Assert.That(mission.Phase, Is.EqualTo(MissionPhase.Completed));
        }

        // 현재 대표 Stage의 두 Relay와 Vault Core를 기존 게임 API로 완료합니다.
        private static void CompleteRelaysAndAcquireCore(DungeonStageBootstrap bootstrap)
        {
            IReadOnlyList<DungeonSpawnIdentity> relays =
                bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey);
            Assert.That(relays.Count, Is.EqualTo(2));
            Assert.That(relays[0].GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            Assert.That(relays[1].GetComponent<RelayGimmick>().CompleteActivation(), Is.True);
            DungeonSpawnIdentity core =
                bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.VaultCoreStableId);
            Assert.That(core.GetComponent<VaultCoreObjective>().Acquire(), Is.True);
        }

        // 모든 Relay ScanTarget의 누적 강조 횟수를 합산합니다.
        private static int CountRelayReveals(DungeonStageBootstrap bootstrap)
        {
            int count = 0;
            IReadOnlyList<DungeonSpawnIdentity> relays =
                bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey);
            for (int i = 0; i < relays.Count; i++)
                count += relays[i].GetComponent<ScanTarget>().RevealCount;
            return count;
        }

        // 일반 Task가 완료될 때까지 프레임을 양보하고 예외를 테스트 실패로 노출합니다.
        private static IEnumerator WaitForTask(Task task)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return new WaitForSecondsRealtime(0.01f);
            Assert.That(task.IsCompleted, Is.True, "NORA Task timed out.");
            Assert.That(task.IsFaulted, Is.False, task.Exception != null ? task.Exception.ToString() : string.Empty);
            Assert.That(task.IsCanceled, Is.False);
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

        // Scene 재시작 뒤 기존 인스턴스와 다른 준비 완료 Bootstrap이 생길 때까지 기다립니다.
        private static IEnumerator WaitForReloadedBootstrap(DungeonStageBootstrap original)
        {
            DungeonStageBootstrap reloaded = null;
            for (int frame = 0; frame < 300; frame++)
            {
                yield return null;
                reloaded = Object.FindAnyObjectByType<DungeonStageBootstrap>();
                if (reloaded != null && !ReferenceEquals(reloaded, original) && reloaded.IsReady)
                    break;
            }
            Assert.That(reloaded, Is.Not.Null);
            Assert.That(reloaded, Is.Not.SameAs(original));
            Assert.That(reloaded.IsReady, Is.True, reloaded.FailureMessage);
        }
    }
}
