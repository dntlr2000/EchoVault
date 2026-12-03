using System;
using System.Threading;
using System.Threading.Tasks;
using AiCharacterKit.Core;
using AiCharacterKit.Unity;
using AiCharacterKit.Unity.Actions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CodexRemix1.Game
{
    public enum NoraBackendConnectionState
    {
        OfflineMock = 0,
        Configured = 1,
        Requesting = 2,
        Online = 3,
        Unreachable = 4,
        TimedOut = 5,
        Cancelled = 6,
        ContextError = 7,
        StaleResponseDiscarded = 8
    }

    [DisallowMultipleComponent]
    public sealed class NoraPresentationDriver : MonoBehaviour, INpcPresentationDriver
    {
        private const int MaxInputLength = 256;
        private const float PanelWidth = 470f;
        private const float PanelHeight = 402f;
        private const float PanelTop = 18f;
        private const float PanelRight = 18f;
        private const float ChatInputTop = 259f;
        private const float ChatInputWidth = 434f;
        private const float ChatInputHeight = 36f;
        private const int ConfiguredBackendTimeoutSeconds = 35;
        private const string ChatPanelResourcePath = "Nora/NoraRuntimePanelSettings";
        private static readonly Color PanelColor = new Color(0.018f, 0.04f, 0.065f, 0.98f);
        private static readonly Color PanelBorderColor = new Color(0.25f, 0.82f, 1f, 0.96f);
        private static readonly Color TranscriptColor = new Color(0.006f, 0.017f, 0.028f, 0.99f);
        private static readonly Color InputColor = new Color(0.93f, 0.98f, 1f, 1f);
        private static readonly Color InputTextColor = new Color(0.015f, 0.045f, 0.065f, 1f);
        private static readonly Color ButtonColor = new Color(0.045f, 0.22f, 0.31f, 1f);
        private static readonly Color ButtonHoverColor = new Color(0.07f, 0.38f, 0.49f, 1f);
        private static readonly Color ButtonDisabledColor = new Color(0.055f, 0.09f, 0.11f, 1f);

        [SerializeField] private NoraMissionContextProfile missionContextProfile;
        [SerializeField] private NoraGameKnowledgeProfile gameKnowledgeProfile;
        [SerializeField] private MissionDirector missionDirector;
        [SerializeField] private PlayerDroneController player;
        [SerializeField] private NpcConversationBehaviour conversation;
        [SerializeField] private NpcActionCoordinator actionCoordinator;
        [SerializeField] private NoraRuntimeContextProvider runtimeContextProvider;
        [SerializeField] private NpcConversationMode conversationMode = NpcConversationMode.BackendContext;
        [SerializeField] private bool panelOpen = true;

        private bool busy;
        private bool subscribed;
        private bool textEntryFocused;
        private bool submitScheduled;
        private bool inputUiInitializationFailed;
        private bool ownsRuntimeKnowledgeProfile;
        private bool expectingConversationPresentation;
        private bool discardConversationPresentation;
        private int quickCommandInProgress;
        private string draftText = string.Empty;
        private string dialogueText = "NORA: 오프라인 안정 모드를 초기화하는 중입니다.";
        private string statusText = "오프라인 안정 모드 · 준비 중";
        private string actionResultText = string.Empty;
        private string lastPresentationError = string.Empty;
        private string lastSubmittedText = string.Empty;
        private NoraGameContextSnapshot lastContextSnapshot;
        private NoraBackendConnectionState backendConnectionState = NoraBackendConnectionState.OfflineMock;
        private NpcEmotion emotion = NpcEmotion.Neutral;
        private NpcGesture gesture = NpcGesture.None;
        private UIDocument chatInputDocument;
        private PanelSettings runtimePanelSettings;
        private VisualElement chatPanelBackground;
        private VisualElement chatInputRow;
        private TextField chatInputField;
        private UnityEngine.UIElements.Button chatSendButton;
        private IVisualElementScheduledItem scheduledChatSubmit;
        private InputAction uiPointAction;
        private InputAction uiClickAction;
        private GUIStyle titleStyle;
        private GUIStyle smallStyle;
        private GUIStyle dialogueStyle;
        private GUIStyle buttonStyle;

        public bool IsPanelOpen { get { return panelOpen; } }
        public bool IsBusy { get { return busy; } }
        public bool IsTextEntryFocused { get { return textEntryFocused; } }
        public string DialogueText { get { return dialogueText; } }
        public string StatusText { get { return statusText; } }
        public string ActionResultText { get { return actionResultText; } }
        public string DraftText { get { return draftText; } }
        public string ImeCompositionText { get { return string.Empty; } }
        public NpcConversationMode ConversationMode
        {
            get { return conversationMode; }
        }
        public NoraBackendConnectionState BackendConnectionState { get { return backendConnectionState; } }
        public NoraGameContextSnapshot LastContextSnapshot { get { return lastContextSnapshot; } }
        public string LastGroundingRevision
        {
            get { return conversation != null ? conversation.LastContextRevision : string.Empty; }
        }
        public string LastSubmittedText { get { return lastSubmittedText; } }
        public NoraGameKnowledgeProfile GameKnowledgeProfile { get { return gameKnowledgeProfile; } }
        public bool IsVoiceInputEnabled { get { return false; } }
        public bool IsVoiceOutputEnabled { get { return false; } }
        public NpcEmotion CurrentEmotion { get { return emotion; } }
        public NpcGesture CurrentGesture { get { return gesture; } }
        public NpcActionResult LastActionResult { get; private set; }
        private bool IsScreenSuppressed => (GameSessionController.Instance != null && GameSessionController.Instance.IsPaused) ||
            (missionDirector != null && (missionDirector.HasFailed || missionDirector.Phase == MissionPhase.FinalChoice ||
                missionDirector.Phase == MissionPhase.Completed));

        // Scene Builder가 NORA의 대화 모드, 표시, 권한 라우터와 게임 상태 참조를 연결하게 합니다.
        public void Configure(
            NoraMissionContextProfile contextProfile,
            MissionDirector mission,
            PlayerDroneController playerController,
            NpcConversationBehaviour conversationBehaviour,
            NpcActionCoordinator coordinator,
            NpcConversationMode configuredMode)
        {
            missionContextProfile = contextProfile;
            missionDirector = mission;
            player = playerController;
            conversation = conversationBehaviour;
            actionCoordinator = coordinator;
            conversationMode = configuredMode;
            runtimeContextProvider = GetComponent<NoraRuntimeContextProvider>();
        }

        // Scene Builder가 정적 게임 지식까지 포함한 NORA 구성을 한 번에 연결하게 합니다.
        public void Configure(
            NoraMissionContextProfile contextProfile,
            NoraGameKnowledgeProfile knowledgeProfile,
            MissionDirector mission,
            PlayerDroneController playerController,
            NpcConversationBehaviour conversationBehaviour,
            NpcActionCoordinator coordinator,
            NpcConversationMode configuredMode)
        {
            Configure(
                contextProfile,
                mission,
                playerController,
                conversationBehaviour,
                coordinator,
                configuredMode);
            if (ownsRuntimeKnowledgeProfile
                && gameKnowledgeProfile != null
                && gameKnowledgeProfile != knowledgeProfile)
            {
                if (Application.isPlaying)
                    Destroy(gameKnowledgeProfile);
                else
                    DestroyImmediate(gameKnowledgeProfile);
            }
            gameKnowledgeProfile = knowledgeProfile;
            ownsRuntimeKnowledgeProfile = false;
        }

        // 직렬화되지 않은 장면 참조를 보강하고 현재 단계의 최초 안내를 준비합니다.
        private void Awake()
        {
            ResolveReferences();
            InitializeBackendState();
            ApplyCurrentPhaseGuidance();
            EnsureChatInputUi();
        }

        // 플레이어 통신 입력과 미션 단계 변경 이벤트를 구독합니다.
        private void OnEnable()
        {
            ResolveReferences();
            SubscribeEvents();
            EnsureChatInputUi();
        }

        // NORA 패널이 사라질 때 이벤트 구독과 텍스트 입력 소유권을 정리합니다.
        private void OnDisable()
        {
            UnsubscribeEvents();
            ReleaseTextEntryFocus();
            SetChatInputVisible(false);
        }

        // 런타임 TextField의 연결, 표시와 전송 버튼의 요청 중 상태를 매 프레임 동기화합니다.
        private void Update()
        {
            EnsureChatInputUi();
            if (runtimePanelSettings != null) runtimePanelSettings.scale = MissionUiLayout.Scale;
            if (IsScreenSuppressed && textEntryFocused) ReleaseTextEntryFocus();
            UpdateChatInputUi();
            ReleaseFocusOnOutsideClick();
        }

        // 채팅을 편집 중일 때 화면 밖 영역을 클릭하면 초안은 보존하고 드론 조작으로 돌아갑니다.
        private void ReleaseFocusOnOutsideClick()
        {
            if (!textEntryFocused || chatInputField == null || chatInputField.panel == null)
                return;

            if (uiPointAction == null || uiClickAction == null)
            {
                uiPointAction = InputSystem.actions?.FindAction("UI/Point", false);
                uiClickAction = InputSystem.actions?.FindAction("UI/Click", false);
            }
            if (uiPointAction == null || uiClickAction == null || !uiClickAction.WasPressedThisFrame())
                return;

            Vector2 position = uiPointAction.ReadValue<Vector2>();
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(
                chatInputField.panel, new Vector2(position.x, Screen.height - position.y));
            if (!chatInputField.worldBound.Contains(panelPosition) &&
                (chatSendButton == null || !chatSendButton.worldBound.Contains(panelPosition)))
                ReleaseTextEntryFocus();
        }

        // NORA UI 클릭이 같은 프레임의 드론 발사로 전달되지 않도록 포인터 소유 영역을 반환합니다.
        public bool BlocksGameplayPointer(Vector2 screenPosition)
        {
            if (!isActiveAndEnabled || IsScreenSuppressed)
                return false;

            Vector2 guiPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y) / MissionUiLayout.Scale;
            Rect bounds = panelOpen
                ? new Rect(MissionUiLayout.Width - PanelWidth - PanelRight, PanelTop, PanelWidth, PanelHeight)
                : new Rect(MissionUiLayout.Width - 198f, 18f, 180f, 36f);
            return bounds.Contains(guiPosition);
        }

        // 런타임에 만든 PanelSettings를 소유 컴포넌트와 함께 정리합니다.
        private void OnDestroy()
        {
            if (runtimePanelSettings != null)
                Destroy(runtimePanelSettings);
            if (ownsRuntimeKnowledgeProfile && gameKnowledgeProfile != null)
                Destroy(gameKnowledgeProfile);
        }

        // 우측 상단에 최신 대화, 한글 IME 자유 입력과 세 빠른 명령을 표시합니다.
        private void OnGUI()
        {
            if (!Application.isPlaying || IsScreenSuppressed)
                return;

            EnsureStyles();
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = MissionUiLayout.Matrix();
            try
            {
                if (!panelOpen)
                {
                    Rect openButton = new Rect(MissionUiLayout.Width - 198f, 18f, 180f, 36f);
                    if (DrawHighContrastButton(openButton, "T · NORA 통신 열기")) SetPanelOpen(true);
                    return;
                }
                DrawPanel();
            }
            finally { GUI.matrix = previousMatrix; }
        }

        // 통신 패널의 상태, 최신 대화, 입력창과 빠른 명령 컨트롤을 그립니다.
        private void DrawPanel()
        {
            const float width = PanelWidth;
            Rect panel = new Rect(MissionUiLayout.Width - width - PanelRight, PanelTop, width, PanelHeight);
            // 배경은 TextField보다 뒤의 UI Toolkit 요소가 그리므로 IMGUI가 입력창을 덮지 않습니다.
            GUI.Label(
                new Rect(panel.x + 18f, panel.y + 13f, 300f, 28f),
                "NORA · " + GetConversationModeLabel(),
                titleStyle);
            if (DrawHighContrastButton(new Rect(panel.x + width - 88f, panel.y + 11f, 70f, 30f), "닫기 T"))
            {
                SetPanelOpen(false);
                return;
            }

            string phaseLabel = missionDirector != null ? GetPhaseLabel(missionDirector.Phase) : "연결 대기";
            GUI.Label(
                new Rect(panel.x + 18f, panel.y + 48f, width - 36f, 22f),
                phaseLabel + " · " + statusText,
                smallStyle);
            GUI.Label(new Rect(panel.x + 18f, panel.y + 73f, width - 36f, 20f), "최근 대화", smallStyle);
            DrawLatestDialogue(new Rect(panel.x + 18f, panel.y + 94f, width - 36f, 116f));
            GUI.Label(
                new Rect(panel.x + 18f, panel.y + 216f, width - 36f, 20f),
                "감정 " + emotion + " · 제스처 " + gesture,
                smallStyle);
            if (!string.IsNullOrWhiteSpace(actionResultText))
            {
                GUI.Label(
                    new Rect(panel.x + 18f, panel.y + 237f, width - 36f, 18f),
                    actionResultText,
                    smallStyle);
            }
            DrawQuickCommands(panel);
            GUI.Label(
                new Rect(panel.x + 18f, panel.y + 374f, width - 36f, 20f),
                missionDirector != null && missionDirector.Phase == MissionPhase.AlarmEscape
                    ? "통신 중에도 탈출 시간 진행 · ENTER 전송 · ESC 편집 종료"
                    : "입력칸 클릭: 편집 · ENTER 전송 · ESC 편집 종료 · T 통신",
                smallStyle);
        }

        // 스크롤이나 과거 기록 없이 가장 최근 대화 한 건만 표시합니다.
        private void DrawLatestDialogue(Rect rect)
        {
            DrawSolidRect(rect, TranscriptColor);
            DrawOutline(rect, new Color(0.13f, 0.42f, 0.53f, 1f), 1f);
            string latest = string.IsNullOrWhiteSpace(dialogueText)
                ? "NORA 연결을 기다리는 중입니다."
                : dialogueText;
            GUI.Label(
                new Rect(rect.x + 12f, rect.y + 9f, rect.width - 24f, rect.height - 18f),
                latest,
                dialogueStyle);
        }

        // 세 제한 행동을 자유 입력의 단축 매크로로 표시합니다.
        private void DrawQuickCommands(Rect panel)
        {
            GUI.Label(new Rect(panel.x + 18f, panel.y + 285f, panel.width - 36f, 20f), "빠른 명령", smallStyle);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && !busy;
            DrawQuickCommandButton(
                new Rect(panel.x + 18f, panel.y + 308f, 136f, 52f),
                "목표 위치 표시",
                NoraActionIds.RevealNearestRelay);
            DrawQuickCommandButton(
                new Rect(panel.x + 167f, panel.y + 308f, 136f, 52f),
                "비상문 우회",
                NoraActionIds.OpenEmergencyGate);
            DrawQuickCommandButton(
                new Rect(panel.x + 316f, panel.y + 308f, 136f, 52f),
                "긴급 수리",
                NoraActionIds.EmergencyRepair);
            GUI.enabled = previousEnabled;
        }

        // 하나의 빠른 명령 버튼을 그리고 클릭을 소비자 권한 라우터로 전달합니다.
        private void DrawQuickCommandButton(Rect rect, string label, string actionId)
        {
            if (!DrawHighContrastButton(rect, label))
                return;

            ReleaseTextEntryFocus();
            SubmitQuickCommandFromButton(actionId);
        }

        // IMGUI 클릭을 안전한 비동기 빠른 명령 제출로 연결합니다.
        private async void SubmitQuickCommandFromButton(string actionId)
        {
            try
            {
                await SubmitQuickCommandAsync(actionId);
            }
            catch (Exception exception)
            {
                PresentError("빠른 명령 처리에 실패했습니다: " + exception.Message);
            }
        }

        // 실제 UI Toolkit TextField의 확정 문자열을 비우고 비동기 대화 제출 경로로 전달합니다.
        private async void SubmitChatFromInput()
        {
            if (busy)
            {
                CancelActiveConversation();
                return;
            }

            string fieldText = chatInputField != null ? chatInputField.value : draftText;
            string submittedText = PrepareSubmittedText(fieldText);
            if (submittedText.Length == 0 || busy)
                return;

            draftText = string.Empty;
            SetChatInputValueWithoutNotify(string.Empty);
            ReleaseTextEntryFocus();
            try
            {
                await SubmitChatAsync(submittedText);
            }
            catch (Exception exception)
            {
                PresentError("대화 처리에 실패했습니다: " + exception.Message);
            }
        }

        // 요청 중 전송 버튼을 명시적 취소로 전환해 입력창과 게임 진행을 즉시 복구합니다.
        public void CancelActiveConversation()
        {
            if (!busy || conversation == null)
                return;
            statusText = "요청 취소 중";
            bool restoreEnabled = conversation.enabled;
            conversation.enabled = false;
            if (restoreEnabled && conversation.gameObject.activeInHierarchy)
                conversation.enabled = true;
        }

        // 자유 문장을 현재 Conversation과 Action Router에 제출하고 성공 여부를 반환합니다.
        public async Task<bool> SubmitChatAsync(string userText)
        {
            return await SubmitConversationAsync(userText);
        }

        // 신뢰된 버튼의 Action ID를 정확한 Trigger ID로 변환한 뒤 동일한 소비자 권한 라우터에 제출합니다.
        public async Task<NpcActionResult> SubmitQuickCommandAsync(string actionId)
        {
            if (!NoraActionIds.TryGetQuickCommandText(actionId, out string commandText))
            {
                PresentError("알 수 없는 NORA 빠른 명령입니다.");
                return null;
            }

            ResolveReferences();
            if (busy || Interlocked.CompareExchange(ref quickCommandInProgress, 1, 0) != 0)
                return null;
            if (actionCoordinator == null)
            {
                PresentError("NORA 행동 라우터가 준비되지 않았습니다.");
                Interlocked.Exchange(ref quickCommandInProgress, 0);
                return null;
            }
            if (!actionCoordinator.TryValidateConfiguration(out string configurationError))
            {
                PresentError(configurationError);
                Interlocked.Exchange(ref quickCommandInProgress, 0);
                return null;
            }
            if (!TryFindActionDefinition(actionId, out NpcTriggerDefinition definition))
            {
                PresentError("빠른 명령에 대응하는 NORA Trigger가 없습니다.");
                Interlocked.Exchange(ref quickCommandInProgress, 0);
                return null;
            }

            panelOpen = true;
            dialogueText = "DRONE: " + commandText;
            SetBusy(true);
            try
            {
                await Task.Yield();
                var request = new AiNpcRequest(
                    "nora-local-quick-command",
                    "NORA",
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    NpcEmotion.Neutral,
                    commandText);
                var response = new AiNpcResponse(
                    "빠른 명령을 소비자 권한 라우터에 전달합니다.",
                    NpcEmotion.Neutral,
                    NpcGesture.None,
                    new[] { definition.TriggerId });
                await actionCoordinator.ObserveAsync(
                    new NpcTurnContext(request, response),
                    destroyCancellationToken);
                LastActionResult = actionCoordinator.LastResult;
                SetBusy(false);
                PresentActionResult(LastActionResult, true);
                return LastActionResult;
            }
            catch (OperationCanceledException)
            {
                PresentCancellation();
                return null;
            }
            catch (Exception exception)
            {
                PresentError("빠른 명령 처리에 실패했습니다: " + exception.Message);
                return null;
            }
            finally
            {
                if (busy)
                    SetBusy(false);
                Interlocked.Exchange(ref quickCommandInProgress, 0);
            }
        }

        // 공식 V4 Provider가 읽을 현재 상태를 캡처하고 Backend/Mock 응답과 행동 결과를 처리합니다.
        private async Task<bool> SubmitConversationAsync(string userText)
        {
            ResolveReferences();
            string trimmed = userText != null ? userText.Trim() : string.Empty;
            if (trimmed.Length == 0)
            {
                PresentError("대화 내용을 입력해 주세요.");
                return false;
            }
            if (conversation == null || !conversation.enabled)
            {
                PresentError("NORA 대화 구성이 준비되지 않았습니다.");
                return false;
            }

            panelOpen = true;
            actionResultText = string.Empty;
            lastSubmittedText = trimmed;
            dialogueText = "DRONE: " + trimmed;
            if (!TryCaptureRuntimeContext(out NoraGameContextSnapshot snapshot))
            {
                backendConnectionState = NoraBackendConnectionState.ContextError;
                RestoreSubmittedDraft(trimmed);
                PresentLocalFallback(trimmed, null, "게임 상태 변환 실패");
                return false;
            }

            lastContextSnapshot = snapshot;
            if (ConversationMode == NpcConversationMode.Mock
                && gameKnowledgeProfile != null
                && gameKnowledgeProfile.TryCreateLocalAnswer(trimmed, snapshot, out string localAnswer))
            {
                PresentDialogue(localAnswer);
                backendConnectionState = NoraBackendConnectionState.OfflineMock;
                statusText = "OFFLINE MOCK · 현재 상태 응답";
                return true;
            }

            expectingConversationPresentation = true;
            discardConversationPresentation = false;
            if (ConversationMode != NpcConversationMode.Mock)
                backendConnectionState = NoraBackendConnectionState.Requesting;
            bool conversationSucceeded;
            try
            {
                lastPresentationError = string.Empty;
                conversationSucceeded = await conversation.SubmitAsync(trimmed);
            }
            catch (Exception exception)
            {
                PresentError("대화 처리에 실패했습니다: " + exception.Message);
                UpdateBackendFailureState();
                RestoreSubmittedDraft(trimmed);
                if (ConversationMode != NpcConversationMode.Mock)
                    PresentLocalFallback(trimmed, snapshot, GetBackendFailureLabel());
                return false;
            }
            finally
            {
                expectingConversationPresentation = false;
            }
            if (!conversationSucceeded)
            {
                UpdateBackendFailureState();
                RestoreSubmittedDraft(trimmed);
                if (ConversationMode != NpcConversationMode.Mock
                    && backendConnectionState != NoraBackendConnectionState.Cancelled)
                    PresentLocalFallback(trimmed, snapshot, GetBackendFailureLabel());
                return false;
            }

            if (!discardConversationPresentation && ConversationMode != NpcConversationMode.Mock)
            {
                backendConnectionState = NoraBackendConnectionState.Online;
            }

            LastActionResult = actionCoordinator != null ? actionCoordinator.LastResult : null;
            PresentActionResult(LastActionResult, false);
            if (discardConversationPresentation)
            {
                backendConnectionState = NoraBackendConnectionState.StaleResponseDiscarded;
                statusText = "게임 상태 변경 · 오래된 응답 폐기";
                actionResultText = "↻ 상태가 바뀌어 Backend 대사와 행동을 적용하지 않음";
            }
            return true;
        }

        // 공식 V4 Provider와 같은 권한 참조에서 요청 직전의 현재 게임 상태를 캡처합니다.
        private bool TryCaptureRuntimeContext(out NoraGameContextSnapshot snapshot)
        {
            snapshot = null;
            if (runtimeContextProvider == null)
                return false;
            try
            {
                runtimeContextProvider.CaptureFacts();
                snapshot = runtimeContextProvider.LastCapturedSnapshot;
                return snapshot != null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("NORA V4 runtime context를 생성하지 못했습니다: " + exception.Message, this);
                snapshot = null;
                return false;
            }
        }

        // 실패한 자유 입력을 TextField와 내부 초안에 복구해 수정하거나 다시 보낼 수 있게 합니다.
        private void RestoreSubmittedDraft(string submittedText)
        {
            draftText = submittedText ?? string.Empty;
            SetChatInputValueWithoutNotify(draftText);
        }

        // Backend 실패 시 행동을 재실행하지 않는 현재 상태 기반 오프라인 답변을 표시합니다.
        private void PresentLocalFallback(
            string userText,
            NoraGameContextSnapshot snapshot,
            string failureLabel)
        {
            string answer;
            if (snapshot != null
                && gameKnowledgeProfile != null
                && gameKnowledgeProfile.TryCreateLocalAnswer(userText, snapshot, out answer))
            {
                SetDialogueImmediately("NORA: " + answer);
            }
            else if (snapshot != null)
            {
                SetDialogueImmediately(
                    "NORA: 로컬 Backend 응답을 사용할 수 없습니다. 현재 목표는 " +
                    snapshot.nextObjective + "입니다. 제한 행동은 빠른 명령으로 안전하게 요청할 수 있습니다.");
            }
            else
            {
                SetDialogueImmediately("SYSTEM: NORA 게임 상태를 읽지 못했습니다. 임무는 계속 진행할 수 있습니다.");
            }
            statusText = failureLabel + " · OFFLINE 안전 응답";
        }

        // 공식 Framework가 표시한 안전 오류 문구를 UI용 연결 상태로 변환합니다.
        private void UpdateBackendFailureState()
        {
            string message = lastPresentationError ?? string.Empty;
            if (message.IndexOf("시간", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0)
                backendConnectionState = NoraBackendConnectionState.TimedOut;
            else if (backendConnectionState == NoraBackendConnectionState.Cancelled)
                return;
            else if (ConversationMode == NpcConversationMode.Mock)
                backendConnectionState = NoraBackendConnectionState.OfflineMock;
            else
                backendConnectionState = NoraBackendConnectionState.Unreachable;
        }

        // 현재 연결 실패 상태를 사용자에게 보여 줄 짧은 원인으로 변환합니다.
        private string GetBackendFailureLabel()
        {
            switch (backendConnectionState)
            {
                case NoraBackendConnectionState.TimedOut:
                    return "BACKEND 시간 초과";
                case NoraBackendConnectionState.Cancelled:
                    return "요청 취소";
                case NoraBackendConnectionState.ContextError:
                    return "게임 상태 변환 실패";
                default:
                    return "BACKEND 연결 실패";
            }
        }

        // 테스트와 통신 입력이 패널 표시 상태를 명시적으로 지정하게 합니다.
        public void SetPanelOpen(bool shouldOpen)
        {
            if (shouldOpen && IsScreenSuppressed) return;
            bool changed = panelOpen != shouldOpen;
            panelOpen = shouldOpen;
            if (!shouldOpen)
                ReleaseTextEntryFocus();
            SetChatInputVisible(panelOpen && !IsScreenSuppressed);
            if (changed) MissionFeedback.Emit(MissionCue.UiConfirm, Vector3.zero);
        }

        // 플레이어의 T 입력으로 현재 통신 패널 표시 상태를 전환합니다.
        public void TogglePanel()
        {
            SetPanelOpen(!panelOpen);
        }

        // AI Character Kit 요청 처리 여부를 상태 문구에 반영합니다.
        public void SetBusy(bool isBusy)
        {
            busy = isBusy;
            if (isBusy && ConversationMode != NpcConversationMode.Mock)
                backendConnectionState = NoraBackendConnectionState.Requesting;
            statusText = isBusy
                ? ConversationMode == NpcConversationMode.Mock
                    ? "OFFLINE MOCK · 응답 계산 중"
                    : "BACKEND 요청 중 · 제한 " + GetBackendTimeoutSeconds() + "초 · 취소 가능"
                : GetIdleStatusText();
        }

        // AI Character Kit가 생성한 자막으로 화면의 최신 대화 한 건을 교체합니다.
        public void PresentDialogue(string dialogue)
        {
            if (string.IsNullOrWhiteSpace(dialogue))
                return;

            if (expectingConversationPresentation && !IsActiveContextCurrent())
            {
                discardConversationPresentation = true;
                return;
            }

            string trimmed = dialogue.Trim();
            SetDialogueImmediately(trimmed.StartsWith("NORA:", StringComparison.OrdinalIgnoreCase)
                ? trimmed
                : "NORA: " + trimmed);
            MissionFeedback.Emit(MissionCue.NoraMessage, Vector3.zero);
        }

        // 활성 요청 직전의 snapshotId를 현재 주요 게임 상태와 비교해 오래된 표시를 차단합니다.
        private bool IsActiveContextCurrent()
        {
            if (lastContextSnapshot == null)
                return true;
            DungeonStageBootstrap stage = FindAnyObjectByType<DungeonStageBootstrap>();
            NoraGameContextSnapshot current = NoraGameContextSnapshot.Capture(
                missionDirector,
                player,
                stage);
            return string.Equals(
                lastContextSnapshot.snapshotId,
                current.snapshotId,
                StringComparison.Ordinal);
        }

        // Backend 신선도 필터를 거치지 않아야 하는 게임 이벤트·안전 대체 문구를 즉시 표시합니다.
        private void SetDialogueImmediately(string dialogue)
        {
            if (!string.IsNullOrWhiteSpace(dialogue))
                dialogueText = dialogue.Trim();
        }

        // AI Character Kit가 선택한 감정 상태를 진단 표시용으로 저장합니다.
        public void PresentEmotion(NpcEmotion nextEmotion)
        {
            if (expectingConversationPresentation && discardConversationPresentation)
                return;
            emotion = nextEmotion;
        }

        // AI Character Kit가 선택한 제스처 상태를 진단 표시용으로 저장합니다.
        public void PresentGesture(NpcGesture nextGesture)
        {
            if (expectingConversationPresentation && discardConversationPresentation)
                return;
            gesture = nextGesture;
        }

        // 복구 가능한 요청 오류를 기록하되 미션 입력이나 상태는 잠그지 않습니다.
        public void PresentError(string message)
        {
            busy = false;
            lastPresentationError = message ?? string.Empty;
            statusText = "요청 거부 또는 오류";
            dialogueText = string.IsNullOrWhiteSpace(message)
                ? "요청을 처리하지 못했습니다. 임무는 계속 진행할 수 있습니다."
                : message.Trim();
            dialogueText = "SYSTEM: " + dialogueText;
        }

        // 취소된 요청을 기록하고 즉시 다음 요청이 가능한 상태로 복귀합니다.
        public void PresentCancellation()
        {
            busy = false;
            backendConnectionState = NoraBackendConnectionState.Cancelled;
            statusText = "요청 취소 · 임무 진행 가능";
            dialogueText = "SYSTEM: NORA 요청을 취소했습니다.";
        }

        // 선택 data cache 회수 결과를 진행 상태와 분리된 정보 보상으로 표시합니다.
        public void PresentDataCacheRecovered(string stableId)
        {
            panelOpen = true;
            statusText = "선택 데이터 캐시 복구";
            PresentDialogue(
                "보조 기록을 복원했습니다. 코어 회수 뒤 경보 경로에서 비상문 우회를 사용할 수 있습니다.\n" +
                "Stable ID: " + stableId);
        }

        // 라우터 결과를 별도 보조 문구로 저장하고 빠른 명령에서만 최신 대화를 교체합니다.
        private void PresentActionResult(NpcActionResult result, bool replaceDialogue)
        {
            if (result == null || result.Status == NpcActionStatus.NoMatch)
            {
                statusText = "대화 완료 · 행동 없음";
                actionResultText = string.Empty;
                return;
            }

            switch (result.Status)
            {
                case NpcActionStatus.Succeeded:
                    statusText = "행동 승인 · " + result.ActionId;
                    actionResultText = "✓ " + GetActionLabel(result.ActionId) + " · 완료";
                    if (replaceDialogue)
                        PresentDialogue(GetActionSuccessText(result.ActionId));
                    break;
                case NpcActionStatus.Rejected:
                    statusText = "행동 거부 · 부작용 없음";
                    actionResultText = "✕ " + GetActionLabel(result.ActionId) + " · " + NormalizeActionMessage(result.Message);
                    if (replaceDialogue)
                        PresentSystemResult(result.Message);
                    break;
                case NpcActionStatus.Busy:
                    statusText = "중복 요청 거부";
                    actionResultText = "… 중복 행동 요청 거부";
                    if (replaceDialogue)
                        PresentSystemResult(result.Message);
                    break;
                default:
                    statusText = "행동 미실행 · " + result.Status;
                    actionResultText = "✕ " + GetActionLabel(result.ActionId) + " · " + NormalizeActionMessage(result.Message);
                    if (replaceDialogue)
                        PresentSystemResult(result.Message);
                    break;
            }
        }

        // 비어 있거나 영문인 Framework 기본 문구를 짧은 소비자 표시로 안전하게 정규화합니다.
        private static string NormalizeActionMessage(string message)
        {
            return string.IsNullOrWhiteSpace(message) ? "실행되지 않음" : message.Trim();
        }

        // 소비자 Action ID를 UI 배지에 사용할 한국어 이름으로 변환합니다.
        private static string GetActionLabel(string actionId)
        {
            switch (actionId)
            {
                case NoraActionIds.RevealNearestRelay:
                    return "목표 위치 표시";
                case NoraActionIds.OpenEmergencyGate:
                    return "비상문 우회";
                case NoraActionIds.EmergencyRepair:
                    return "긴급 수리";
                default:
                    return string.IsNullOrWhiteSpace(actionId) ? "제한 행동" : actionId;
            }
        }

        // 내부 행동 결과를 NORA 대사와 구분되는 최신 시스템 문구로 표시합니다.
        private void PresentSystemResult(string message)
        {
            dialogueText = string.IsNullOrWhiteSpace(message) ? "행동을 실행하지 않았습니다." : message.Trim();
            dialogueText = "SYSTEM: " + dialogueText;
        }

        // 성공한 제한 행동별로 짧고 명확한 NORA 확인 문구를 반환합니다.
        private static string GetActionSuccessText(string actionId)
        {
            switch (actionId)
            {
                case NoraActionIds.RevealNearestRelay:
                    return "가장 가까운 미완료 중계기의 거리와 방향 표식을 잠시 표시했습니다.";
                case NoraActionIds.OpenEmergencyGate:
                    return "가까운 비상문의 우회 회로를 한 번 개방했습니다.";
                case NoraActionIds.EmergencyRepair:
                    return "긴급 수리 프로토콜을 적용했습니다. 이번 임무의 수리 권한은 소진됐습니다.";
                default:
                    return "요청한 제한 행동을 완료했습니다.";
            }
        }

        // 미션 단계 변경 시 네트워크 없이 항상 제공되는 필수 진행 안내를 최신 대화로 표시합니다.
        private void HandleMissionPhaseChanged(MissionPhase phase)
        {
            if (missionContextProfile == null)
                return;

            if (expectingConversationPresentation)
                discardConversationPresentation = true;
            SetDialogueImmediately("NORA: " + missionContextProfile.GetGuidance(phase));
            if (phase == MissionPhase.AlarmEscape)
                emotion = NpcEmotion.Concerned;
            else if (phase == MissionPhase.Completed)
                emotion = NpcEmotion.Happy;
            else
                emotion = NpcEmotion.Neutral;
        }

        // 현재 미션 단계의 안내문을 초기 최신 대화에 적용합니다.
        private void ApplyCurrentPhaseGuidance()
        {
            if (missionDirector != null)
                HandleMissionPhaseChanged(missionDirector.Phase);
        }

        // 대화 모드별로 패널 헤더에 표시할 짧은 연결 상태를 반환합니다.
        private string GetConversationModeLabel()
        {
            switch (ConversationMode)
            {
                case NpcConversationMode.Backend:
                    return "BACKEND";
                case NpcConversationMode.BackendSession:
                    return "BACKEND SESSION";
                case NpcConversationMode.BackendActions:
                    return "BACKEND ACTIONS";
                case NpcConversationMode.BackendContext:
                    return "BACKEND CONTEXT V4";
                default:
                    return "OFFLINE MOCK";
            }
        }

        // 대화 모드에 맞는 유휴 상태 문구를 반환합니다.
        private string GetIdleStatusText()
        {
            if (ConversationMode == NpcConversationMode.Mock)
                return "OFFLINE MOCK · 대기";

            switch (backendConnectionState)
            {
                case NoraBackendConnectionState.Online:
                    return "BACKEND 연결 확인 · 대기";
                case NoraBackendConnectionState.Unreachable:
                    return "BACKEND 연결 실패 · OFFLINE 안전 모드";
                case NoraBackendConnectionState.TimedOut:
                    return "BACKEND 시간 초과 · OFFLINE 안전 모드";
                case NoraBackendConnectionState.Cancelled:
                    return "BACKEND 요청 취소 · 재시도 가능";
                case NoraBackendConnectionState.ContextError:
                    return "게임 상태 변환 실패 · OFFLINE 안전 모드";
                case NoraBackendConnectionState.StaleResponseDiscarded:
                    return "게임 상태 변경 · 오래된 응답 폐기";
                case NoraBackendConnectionState.Requesting:
                    return "BACKEND 요청 중 · 취소 가능";
                default:
                    return ConversationMode == NpcConversationMode.BackendContext
                        ? "BACKEND CONTEXT V4 구성됨 · 최초 응답 대기"
                        : "BACKEND 구성됨 · 최초 응답 대기";
            }
        }

        // 직렬화된 실제 Conversation 모드에서 최초 연결 표시 상태를 초기화합니다.
        private void InitializeBackendState()
        {
            backendConnectionState = ConversationMode == NpcConversationMode.Mock
                ? NoraBackendConnectionState.OfflineMock
                : NoraBackendConnectionState.Configured;
            statusText = GetIdleStatusText();
        }

        // 표시용 요청 제한 시간을 초기화 전에도 안전한 양수로 반환합니다.
        private int GetBackendTimeoutSeconds()
        {
            return ConfiguredBackendTimeoutSeconds;
        }

        // 미션 단계의 짧은 한국어 상태 이름을 반환합니다.
        private static string GetPhaseLabel(MissionPhase phase)
        {
            switch (phase)
            {
                case MissionPhase.Briefing:
                    return "브리핑";
                case MissionPhase.ActivatingRelays:
                    return "중계기 복구";
                case MissionPhase.VaultUnlocked:
                    return "금고 개방";
                case MissionPhase.CoreAcquired:
                    return "코어 확보";
                case MissionPhase.AlarmEscape:
                    return "경보 탈출";
                case MissionPhase.FinalChoice:
                    return "최종 선택";
                case MissionPhase.Completed:
                    return "임무 완료";
                default:
                    return phase.ToString();
            }
        }

        // 소비자 Action ID에 대응하는 저작된 Trigger 정의를 정확히 한 개 찾습니다.
        private bool TryFindActionDefinition(
            string actionId,
            out NpcTriggerDefinition definition)
        {
            if (actionCoordinator != null)
            {
                foreach (NpcTriggerDefinition candidate in actionCoordinator.CreateTriggerDefinitions())
                {
                    if (string.Equals(candidate.ActionId, actionId, StringComparison.Ordinal))
                    {
                        definition = candidate;
                        return true;
                    }
                }
            }

            definition = null;
            return false;
        }

        // 기본 테마가 연결된 입력 UI를 만들고 UIDocument 재활성화로 끊긴 visual tree도 복구합니다.
        private void EnsureChatInputUi()
        {
            if (inputUiInitializationFailed)
                return;
            if (GetComponent<NoraUiInputBridge>() == null)
                gameObject.AddComponent<NoraUiInputBridge>();
            if (chatInputDocument != null && chatInputField != null &&
                chatInputDocument.rootVisualElement != null &&
                chatInputDocument.rootVisualElement.Contains(chatInputField))
                return;

            ReleaseTextEntryFocus();
            if (chatInputDocument == null)
            {
                chatInputDocument = GetComponent<UIDocument>();
                if (chatInputDocument == null)
                    chatInputDocument = gameObject.AddComponent<UIDocument>();
            }

            if (chatInputDocument.panelSettings == null)
            {
                PanelSettings template = Resources.Load<PanelSettings>(ChatPanelResourcePath);
                if (template == null || template.themeStyleSheet == null)
                {
                    inputUiInitializationFailed = true;
                    Debug.LogError("NORA 입력 UI의 패널 설정 또는 기본 테마를 찾을 수 없습니다: " + ChatPanelResourcePath, this);
                    return;
                }

                // 저작 자산의 ICU·텍스트 셰이더 의존성을 빌드에 포함하고 원본 설정은 수정하지 않습니다.
                runtimePanelSettings = Instantiate(template);
                runtimePanelSettings.name = "NORA Runtime Input Panel";
                chatInputDocument.panelSettings = runtimePanelSettings;
            }

            chatInputDocument.sortingOrder = 1000f;
            VisualElement root = chatInputDocument.rootVisualElement;
            if (root == null)
                return;

            root.Clear();
            root.UnregisterCallback<NavigationMoveEvent>(HandleChatNavigationMove, TrickleDown.TrickleDown);
            root.UnregisterCallback<NavigationSubmitEvent>(HandleChatNavigationSubmit, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationMoveEvent>(HandleChatNavigationMove, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(HandleChatNavigationSubmit, TrickleDown.TrickleDown);
            root.pickingMode = PickingMode.Ignore;
            root.style.position = Position.Absolute;
            root.style.left = 0f;
            root.style.right = 0f;
            root.style.top = 0f;
            root.style.bottom = 0f;
            chatPanelBackground = CreateChatPanelBackground();
            root.Add(chatPanelBackground);
            chatInputRow = CreateChatInputRow();
            root.Add(chatInputRow);
            SetChatInputVisible(panelOpen && isActiveAndEnabled && !IsScreenSuppressed);
        }

        // 입력창과 같은 렌더러의 뒤쪽에 배경을 두어 IMGUI와의 불투명 레이어 충돌을 없앱니다.
        private static VisualElement CreateChatPanelBackground()
        {
            var background = new VisualElement
            {
                name = "nora-panel-background",
                pickingMode = PickingMode.Ignore
            };
            background.style.position = Position.Absolute;
            background.style.right = PanelRight;
            background.style.top = PanelTop;
            background.style.width = PanelWidth;
            background.style.height = PanelHeight;
            background.style.backgroundColor = PanelColor;
            background.style.borderLeftColor = PanelBorderColor;
            background.style.borderRightColor = PanelBorderColor;
            background.style.borderTopColor = PanelBorderColor;
            background.style.borderBottomColor = PanelBorderColor;
            background.style.borderLeftWidth = 2f;
            background.style.borderRightWidth = 2f;
            background.style.borderTopWidth = 2f;
            background.style.borderBottomWidth = 2f;
            return background;
        }

        // 화면 우측 NORA 패널 좌표에 IME 편집 컨텍스트를 갖는 입력 행을 구성합니다.
        private VisualElement CreateChatInputRow()
        {
            var row = new VisualElement
            {
                name = "nora-chat-input-row",
                pickingMode = PickingMode.Position
            };
            row.style.position = Position.Absolute;
            row.style.right = PanelRight + 18f;
            row.style.top = ChatInputTop;
            row.style.width = ChatInputWidth;
            row.style.height = ChatInputHeight;
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Stretch;

            chatInputField = new TextField
            {
                name = "nora-chat-text-field",
                multiline = false,
                isDelayed = false,
                tabIndex = -1,
                value = draftText
            };
            chatInputField.textEdition.placeholder = "NORA에게 메시지 입력…";
            chatInputField.textEdition.hidePlaceholderOnFocus = true;
            chatInputField.selectAllOnFocus = false;
            chatInputField.selectAllOnMouseUp = false;
            ApplyChatInputStyle(chatInputField);
            // TextField의 내부 편집기는 delegatesFocus 대상이므로 기본 tabIndex를 보존합니다.
            chatInputField.RegisterValueChangedCallback(HandleChatInputValueChanged);
            chatInputField.RegisterCallback<FocusInEvent>(HandleChatInputFocusIn);
            chatInputField.RegisterCallback<FocusOutEvent>(HandleChatInputFocusOut);
            chatInputField.RegisterCallback<KeyDownEvent>(HandleChatInputKeyDown, TrickleDown.TrickleDown);
            chatInputField.RegisterCallback<KeyUpEvent>(HandleChatInputKeyUp);
            chatInputField.RegisterCallback<PointerDownEvent>(HandleChatInputPointerDown, TrickleDown.TrickleDown);
            SetChatInputValueWithoutNotify(draftText);
            row.Add(chatInputField);

            chatSendButton = new UnityEngine.UIElements.Button(SubmitChatFromInput)
            {
                name = "nora-chat-send-button",
                focusable = false,
                tabIndex = -1,
                text = "전송"
            };
            ApplyChatSendButtonStyle(chatSendButton);
            row.Add(chatSendButton);
            return row;
        }

        // TextField와 내부 편집 요소에 고대비 색상, 여백과 폰트 크기를 적용합니다.
        private static void ApplyChatInputStyle(TextField field)
        {
            field.style.width = 338f;
            field.style.height = ChatInputHeight;
            field.style.marginLeft = 0f;
            field.style.marginRight = 8f;
            field.style.marginTop = 0f;
            field.style.marginBottom = 0f;
            field.style.paddingLeft = 0f;
            field.style.paddingRight = 0f;
            field.style.paddingTop = 0f;
            field.style.paddingBottom = 0f;
            field.style.backgroundColor = InputColor;
            field.style.color = InputTextColor;
            field.style.fontSize = 14f;
            field.style.borderLeftWidth = 2f;
            field.style.borderRightWidth = 2f;
            field.style.borderTopWidth = 2f;
            field.style.borderBottomWidth = 2f;

            VisualElement textInput = field.Q<VisualElement>(className: TextField.inputUssClassName);
            if (textInput == null)
                return;

            textInput.style.flexGrow = 1f;
            textInput.style.height = ChatInputHeight - 4f;
            textInput.style.paddingLeft = 8f;
            textInput.style.paddingRight = 8f;
            textInput.style.paddingTop = 6f;
            textInput.style.paddingBottom = 4f;
            textInput.style.marginLeft = 0f;
            textInput.style.marginRight = 0f;
            textInput.style.marginTop = 0f;
            textInput.style.marginBottom = 0f;
            textInput.style.backgroundColor = InputColor;
            textInput.style.color = InputTextColor;
            textInput.style.fontSize = 14f;
            textInput.style.unityTextAlign = TextAnchor.MiddleLeft;
        }

        // UI Toolkit 전송 버튼을 기존 NORA 빠른 명령과 같은 고대비 톤으로 맞춥니다.
        private static void ApplyChatSendButtonStyle(UnityEngine.UIElements.Button button)
        {
            button.style.width = 88f;
            button.style.height = ChatInputHeight;
            button.style.marginLeft = 0f;
            button.style.marginRight = 0f;
            button.style.marginTop = 0f;
            button.style.marginBottom = 0f;
            button.style.backgroundColor = ButtonColor;
            button.style.color = Color.white;
            button.style.fontSize = 13f;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            button.style.borderLeftColor = PanelBorderColor;
            button.style.borderRightColor = PanelBorderColor;
            button.style.borderTopColor = PanelBorderColor;
            button.style.borderBottomColor = PanelBorderColor;
            button.style.borderLeftWidth = 1f;
            button.style.borderRightWidth = 1f;
            button.style.borderTopWidth = 1f;
            button.style.borderBottomWidth = 1f;
        }

        // 응답 중에도 초안 편집은 유지하고 중복 전송만 잠그며 포커스 외곽선을 갱신합니다.
        private void UpdateChatInputUi()
        {
            if (chatInputRow == null || chatInputField == null || chatSendButton == null)
                return;

            SetChatInputVisible(panelOpen && isActiveAndEnabled);
            chatInputField.SetEnabled(true);
            chatSendButton.SetEnabled(true);
            chatSendButton.text = busy ? "취소" : "전송";
            Color border = textEntryFocused
                ? PanelBorderColor
                : new Color(0.35f, 0.55f, 0.62f, 1f);
            chatInputField.style.borderLeftColor = border;
            chatInputField.style.borderRightColor = border;
            chatInputField.style.borderTopColor = border;
            chatInputField.style.borderBottomColor = border;
        }

        // NORA 패널의 배경과 입력 행을 함께 표시하거나 포커스 대상에서 제거합니다.
        private void SetChatInputVisible(bool visible)
        {
            if (chatPanelBackground != null)
                chatPanelBackground.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (chatInputRow == null)
                return;

            chatInputRow.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // TextField가 보낸 확정 편집값을 대화 제출용 문자열과 동기화합니다.
        private void HandleChatInputValueChanged(ChangeEvent<string> change)
        {
            draftText = change.newValue ?? string.Empty;
        }

        // UI Toolkit IME가 키를 처리하기 전에 프로그램 갱신 뒤 남은 잘못된 선택 범위만 안전하게 복구합니다.
        private void HandleChatInputKeyDown(KeyDownEvent keyEvent)
        {
            if (string.IsNullOrEmpty(Input.compositionString))
                NormalizeChatInputSelection();
        }

        // Gameplay와 공유하는 WASD/방향키 탐색으로 채팅 입력창이 자동 선택되는 것을 막습니다.
        private void HandleChatNavigationMove(NavigationMoveEvent navigationEvent)
        {
            navigationEvent.StopImmediatePropagation();
        }

        // 비편집 상태의 Enter/Space가 UI의 기본 입력창이나 전송 버튼을 선택하지 않게 합니다.
        private void HandleChatNavigationSubmit(NavigationSubmitEvent navigationEvent)
        {
            navigationEvent.StopImmediatePropagation();
        }

        // 실제 입력창의 왼쪽 클릭만 명시적인 편집 시작으로 처리하고 IME 기본 편집 동작은 유지합니다.
        private void HandleChatInputPointerDown(PointerDownEvent pointerEvent)
        {
            if (pointerEvent.button == 0 && panelOpen && chatInputField != null)
                chatInputField.Focus();
        }

        // 실제 텍스트 편집기가 포커스를 얻으면 드론 입력을 잠시 억제합니다.
        private void HandleChatInputFocusIn(FocusInEvent focusEvent)
        {
            NormalizeChatInputSelection();
            textEntryFocused = true;
            if (player != null)
                player.SetExternalInputSuppressed(true);
        }

        // 실제 텍스트 편집기가 포커스를 잃으면 드론 입력을 즉시 복구합니다.
        private void HandleChatInputFocusOut(FocusOutEvent focusEvent)
        {
            textEntryFocused = false;
            if (player != null)
                player.SetExternalInputSuppressed(false);
        }

        // IME가 KeyDown에서 조합을 확정한 뒤 KeyUp 시점에 Enter 전송 또는 Escape 해제를 예약합니다.
        private void HandleChatInputKeyUp(KeyUpEvent keyEvent)
        {
            if (keyEvent.keyCode == KeyCode.Escape)
            {
                ReleaseTextEntryFocus();
                return;
            }

            if (keyEvent.keyCode == KeyCode.Return || keyEvent.keyCode == KeyCode.KeypadEnter)
                ScheduleChatSubmit();
        }

        // 같은 키 입력에서 중복 예약하지 않고 다음 UI tick에 확정된 문자열을 제출합니다.
        private void ScheduleChatSubmit()
        {
            if (submitScheduled || busy || chatInputField == null)
                return;

            submitScheduled = true;
            scheduledChatSubmit = chatInputField.schedule.Execute(SubmitScheduledChat);
            scheduledChatSubmit.ExecuteLater(1L);
        }

        // 예약 플래그를 해제한 뒤 TextField의 현재 확정값을 대화 경로로 보냅니다.
        private void SubmitScheduledChat()
        {
            submitScheduled = false;
            scheduledChatSubmit = null;
            SubmitChatFromInput();
        }

        // 예약된 전송, 실제 TextField 포커스와 플레이어 입력 차단을 함께 해제합니다.
        private void ReleaseTextEntryFocus()
        {
            textEntryFocused = false;
            submitScheduled = false;
            scheduledChatSubmit?.Pause();
            scheduledChatSubmit = null;
            if (chatInputField != null && chatInputField.panel != null)
            {
                VisualElement focused = chatInputField.panel.focusController.focusedElement as VisualElement;
                if (focused == chatInputField || (focused != null && chatInputField.Contains(focused)))
                    focused.Blur();
                else
                    chatInputField.Blur();
            }
            if (player != null)
                player.SetExternalInputSuppressed(false);
        }

        // 코드에서 TextField 값을 바꿀 때 caret과 selection도 같은 문자열 끝으로 맞춰 IME 상태 불일치를 막습니다.
        private void SetChatInputValueWithoutNotify(string value)
        {
            if (chatInputField == null)
                return;

            string safeValue = value ?? string.Empty;
            chatInputField.SetValueWithoutNotify(safeValue);
            chatInputField.SelectRange(safeValue.Length, safeValue.Length);
        }

        // TextField의 선택 인덱스가 현재 확정 문자열 범위를 벗어난 경우에만 정상 범위로 줄입니다.
        private void NormalizeChatInputSelection()
        {
            if (chatInputField == null)
                return;

            int length = (chatInputField.value ?? string.Empty).Length;
            int cursor = Mathf.Clamp(chatInputField.cursorIndex, 0, length);
            int selection = Mathf.Clamp(chatInputField.selectIndex, 0, length);
            if (cursor != chatInputField.cursorIndex || selection != chatInputField.selectIndex)
                chatInputField.SelectRange(cursor, selection);
        }

        // IME 조합은 제한 없이 마치게 두고 Backend로 보낼 확정 문자열만 계약 길이로 정규화합니다.
        private static string PrepareSubmittedText(string value)
        {
            string trimmed = value != null ? value.Trim() : string.Empty;
            return trimmed.Length <= MaxInputLength
                ? trimmed
                : trimmed.Substring(0, MaxInputLength);
        }

        // 마우스 및 비활성 상태가 분명한 고대비 버튼을 그리고 클릭 여부를 반환합니다.
        private bool DrawHighContrastButton(Rect rect, string label)
        {
            bool hovered = GUI.enabled && rect.Contains(Event.current.mousePosition);
            Color background = !GUI.enabled
                ? ButtonDisabledColor
                : hovered ? ButtonHoverColor : ButtonColor;
            DrawSolidRect(rect, background);
            DrawOutline(rect, GUI.enabled ? PanelBorderColor : new Color(0.2f, 0.3f, 0.34f, 1f), 1f);
            return GUI.Button(rect, label, buttonStyle);
        }

        // 흰 텍스처를 지정 색으로 칠해 스킨에 영향받지 않는 단색 사각형을 그립니다.
        private static void DrawSolidRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill);
            GUI.color = previous;
        }

        // 네 개의 얇은 단색 사각형으로 지정 영역의 외곽선을 그립니다.
        private static void DrawOutline(Rect rect, Color color, float thickness)
        {
            DrawSolidRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawSolidRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            DrawSolidRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawSolidRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        // 통신 입력과 미션 단계 이벤트를 한 번만 구독합니다.
        private void SubscribeEvents()
        {
            if (subscribed)
                return;
            if (player != null)
                player.CommunicateRequested += TogglePanel;
            if (missionDirector != null)
                missionDirector.PhaseChanged += HandleMissionPhaseChanged;
            subscribed = true;
        }

        // 현재 구독한 플레이어와 미션 이벤트를 중복 없이 해제합니다.
        private void UnsubscribeEvents()
        {
            if (!subscribed)
                return;
            if (player != null)
                player.CommunicateRequested -= TogglePanel;
            if (missionDirector != null)
                missionDirector.PhaseChanged -= HandleMissionPhaseChanged;
            subscribed = false;
        }

        // 장면 로드 순서에 따라 비어 있는 NORA, 미션과 플레이어 참조를 보강합니다.
        private void ResolveReferences()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null
                    ? MissionDirector.Instance
                    : FindAnyObjectByType<MissionDirector>();
            if (player == null)
                player = FindAnyObjectByType<PlayerDroneController>();
            if (conversation == null)
                conversation = GetComponent<NpcConversationBehaviour>();
            if (actionCoordinator == null)
                actionCoordinator = GetComponent<NpcActionCoordinator>();
            if (runtimeContextProvider == null)
                runtimeContextProvider = GetComponent<NoraRuntimeContextProvider>();
            if (gameKnowledgeProfile == null)
            {
                gameKnowledgeProfile = ScriptableObject.CreateInstance<NoraGameKnowledgeProfile>();
                gameKnowledgeProfile.name = "NORA Runtime Game Knowledge v0.1";
                gameKnowledgeProfile.ConfigurePrototypeV01();
                ownsRuntimeKnowledgeProfile = true;
            }
        }

        // 현재 해상도에 맞는 고대비 NORA IMGUI 스타일을 한 번 생성합니다.
        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold
            };
            titleStyle.normal.textColor = new Color(0.48f, 0.92f, 1f, 1f);
            smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true
            };
            smallStyle.normal.textColor = new Color(0.72f, 0.88f, 0.94f, 1f);
            dialogueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true
            };
            dialogueStyle.normal.textColor = new Color(0.94f, 0.98f, 1f, 1f);
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            buttonStyle.normal.background = null;
            buttonStyle.hover.background = null;
            buttonStyle.active.background = null;
            buttonStyle.focused.background = null;
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Color.white;
            buttonStyle.focused.textColor = Color.white;
        }
    }
}
