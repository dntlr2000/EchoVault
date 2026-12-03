using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class MissionHUD : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color(0.018f, 0.043f, 0.063f, 0.97f);
        private static readonly Color BorderColor = new Color(0.22f, 0.78f, 0.94f, 0.95f);
        private static readonly Color HealthColor = new Color(0.12f, 1f, 0.42f);
        private static readonly Color DangerColor = new Color(1f, 0.28f, 0.16f);
        private static readonly Color ButtonColor = new Color(0.06f, 0.22f, 0.3f);
        private static readonly Color HoverColor = new Color(0.09f, 0.38f, 0.48f);
        private static readonly Rect StatusRect = new Rect(18f, 18f, 402f, 252f);
        private static readonly string[] ResolutionLabels = { "1280 × 720", "1600 × 900", "1920 × 1080" };
        private static readonly int[] ResolutionWidths = { 1280, 1600, 1920 };
        private static readonly int[] ResolutionHeights = { 720, 900, 1080 };
        private static readonly string[] PhaseLabels = { "전력 복구", "코어 회수", "입구 추출" };

        [SerializeField] private MissionDirector missionDirector;
        [SerializeField] private GameFlowController gameFlowController;
        private DamageReceiver playerHealth;
        private PlayerDroneController player;
        private MissionEndingDirector ending;
        private MissionObjectivePresenter objective;
        private GUIStyle titleStyle;
        private GUIStyle escapeTimerStyle;
        private GUIStyle bodyStyle;
        private GUIStyle centeredStyle;
        private GUIStyle smallStyle;
        private GUIStyle valueStyle;
        private GUIStyle buttonStyle;
        private string banner = string.Empty;
        private float bannerDeadline;
        private string confirmAction = string.Empty;
        private int resolutionIndex;
        private bool fullscreen;

        // 미션과 플레이어를 찾고 기본 해상도 선택을 현재 화면에 맞춥니다.
        private void Awake()
        {
            ResolveReferences();
            fullscreen = Screen.fullScreen;
            resolutionIndex = Screen.width >= 1920 ? 2 : Screen.width >= 1600 ? 1 : 0;
        }

        // 주요 사건의 짧은 확인 배너를 표시할 구독을 설정합니다.
        private void Start()
        {
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented += HandleFeedback;
        }

        // Scene 재시작 시 이전 HUD의 신호 구독을 해제합니다.
        private void OnDestroy()
        {
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented -= HandleFeedback;
        }

        // 같은 가상 화면 배율로 HUD와 모든 메뉴를 그린 후 전역 GUI 행렬을 복구합니다.
        private void OnGUI()
        {
            if (!Application.isPlaying) return;
            EnsureStyles();
            ResolveReferences();
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = MissionUiLayout.Matrix();
            try
            {
                DrawStatusPanel();
                DrawEscapeStatus();
                DrawControlsAndPrompt();
                DrawObjectiveMarker();
                GameSessionController session = GameSessionController.Instance;
                if (session != null && session.IsPaused)
                {
                    DrawScrim();
                    if (session.OptionsOpen) DrawOptionsPanel(session); else DrawPausePanel(session);
                    if (session.ResolutionPending) DrawResolutionConfirmation(session);
                    return;
                }
                confirmAction = string.Empty;
                if (missionDirector == null) return;
                if (missionDirector.HasFailed) { DrawScrim(); DrawFailurePanel(); }
                else if (missionDirector.Phase == MissionPhase.FinalChoice) { DrawScrim(); DrawChoicePanel(); }
                else if (missionDirector.Phase == MissionPhase.Completed)
                {
                    DrawScrim();
                    if (ending != null && ending.IsPlaying) DrawEndingPanel(); else DrawCompletedPanel();
                }
                else if (Time.time < bannerDeadline)
                {
                    Rect notification = MissionUiLayout.FeedbackBanner;
                    DrawPanelBackground(notification);
                    GUI.Label(Inset(notification, 12f), banner, centeredStyle);
                }
            }
            finally { GUI.matrix = previousMatrix; }
        }

        // HUD 버튼과 정보 패널 위 포인터는 UI Toolkit 이벤트보다 앞서 전투 입력에서 제외합니다.
        public static bool BlocksGameplayPointer(Vector2 screenPosition)
        {
            if (GameSessionController.IsSimulationSuspended) return true;
            Vector2 point = new Vector2(screenPosition.x, Screen.height - screenPosition.y) / MissionUiLayout.Scale;
            bool escapeActive = MissionDirector.Instance != null && MissionDirector.Instance.Escape != null && MissionDirector.Instance.Escape.IsActive;
            return StatusRect.Contains(point) || (escapeActive && MissionUiLayout.EscapeStatus.Contains(point)) ||
                new Rect(18f, MissionUiLayout.Height - 68f, MissionUiLayout.Width - 36f, 50f).Contains(point);
        }

        // 전용 영역의 카운트다운과 절제된 최종 경고를 표시하며 기존 상태 막대는 어둡게 하지 않습니다.
        private void DrawEscapeStatus()
        {
            MissionEscapeController escape = missionDirector != null ? missionDirector.Escape : null;
            if (escape == null || !escape.IsActive) return;
            MissionEscapeSnapshot state = escape.Snapshot;
            Rect rect = MissionUiLayout.EscapeStatus;
            Color accent = state.Urgency == EscapeUrgency.Critical ? DangerColor :
                state.Urgency == EscapeUrgency.Warning ? new Color(1f, 0.8f, 0.2f) : BorderColor;
            DrawPanelBackground(rect); DrawOutline(rect, accent, 2f);
            GUI.Label(new Rect(rect.x + 14f, rect.y + 8f, rect.width - 28f, 24f), "시설 봉쇄까지", bodyStyle);
            escapeTimerStyle.normal.textColor = accent;
            GUI.Label(new Rect(rect.x + 14f, rect.y + 30f, rect.width - 28f, 43f),
                FormatTime(Mathf.Ceil(state.RemainingSeconds)), escapeTimerStyle);
            string status = state.Urgency == EscapeUrgency.Critical ? "최종 경고 · 즉시 추출" :
                state.Urgency == EscapeUrgency.Warning ? "봉쇄 임박 · 복귀 서두르기" : "청록 경로를 따라 입구로 복귀";
            GUI.Label(new Rect(rect.x + 14f, rect.y + 74f, rect.width - 28f, 24f),
                state.RouteValid ? status : "경로 재계산 중 · 출구 방향 확인", smallStyle);
            GameSessionController session = GameSessionController.Instance;
            if (state.Urgency != EscapeUrgency.Critical || session == null || session.IsPaused) return;
            PresentationOptions options = session.Options;
            float pulse = options.reduceFlashes ? 0.12f : 0.1f + 0.07f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3f));
            Color edge = new Color(1f, 0.15f, 0.05f, pulse * options.effectIntensity);
            DrawOutline(new Rect(0f, 0f, MissionUiLayout.Width, MissionUiLayout.Height), edge, 7f);
        }

        // 현재 단계·실제 체력·과열 잠금·대시·스캔을 밝은 막대와 수치로 함께 표시합니다.
        private void DrawStatusPanel()
        {
            DrawPanelBackground(StatusRect);
            GUI.Label(new Rect(34f, 30f, 360f, 28f), "EV // ECHO VAULT", titleStyle);
            GUI.Label(new Rect(34f, 62f, 366f, 40f), GetObjectiveText(), bodyStyle);
            int phase = missionDirector == null ? 0 : missionDirector.Phase >= MissionPhase.FinalChoice ? 3 :
                missionDirector.Phase >= MissionPhase.AlarmEscape ? 2 : missionDirector.Phase >= MissionPhase.VaultUnlocked ? 1 : 0;
            for (int index = 0; index < PhaseLabels.Length; index++)
            {
                DrawSolidRect(new Rect(34f + index * 122f, 109f, 112f, 3f), index <= phase ? BorderColor : ButtonColor);
                GUI.Label(new Rect(34f + index * 122f, 114f, 112f, 18f), PhaseLabels[index], smallStyle);
            }
            float health = playerHealth != null ? playerHealth.NormalizedHealth : 0f;
            float heat = player != null && player.Weapon != null ? player.Weapon.HeatNormalized : 0f;
            bool overheated = player != null && player.Weapon != null && player.Weapon.IsOverheated;
            DrawBar(140f, health, health <= 0.3f ? DangerColor : HealthColor, "기체",
                playerHealth != null ? Mathf.CeilToInt(playerHealth.CurrentHealth) + "/" + Mathf.CeilToInt(playerHealth.MaxHealth) : "—");
            DrawBar(167f, 1f - heat, overheated ? DangerColor : BorderColor, overheated ? "냉각 중" : "열 여유", Mathf.RoundToInt((1f - heat) * 100f) + "%");
            DrawBar(194f, player != null && player.Dash != null ? 1f - player.Dash.CooldownNormalized : 0f,
                new Color(0.35f, 0.64f, 1f), "대시", player != null && player.Dash != null && player.Dash.IsReady ? "SPACE" : "충전 중");
            DrawBar(221f, player != null && player.Scanner != null ? 1f - player.Scanner.CooldownNormalized : 0f,
                new Color(0.75f, 0.55f, 1f), "스캔", player != null && player.Scanner != null && player.Scanner.IsReady ? "Q" : "충전 중");
        }

        // 밝기 대비가 있는 막대와 별도 숫자를 그려 색만으로 상태를 판단하지 않아도 됩니다.
        private void DrawBar(float y, float amount, Color color, string label, string value)
        {
            Rect rect = new Rect(108f, y, 208f, 18f);
            GUI.Label(new Rect(34f, y - 2f, 74f, 22f), label, bodyStyle);
            DrawSolidRect(rect, new Color(0.008f, 0.018f, 0.026f));
            DrawSolidRect(new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * Mathf.Clamp01(amount), rect.height - 4f), color);
            DrawOutline(rect, BorderColor, 1f);
            GUI.Label(new Rect(324f, y - 2f, 78f, 22f), value, valueStyle);
        }

        // 항상 접근 가능한 메뉴와 기본 조작표·근처 상호작용·실제 런 시간을 표시합니다.
        private void DrawControlsAndPrompt()
        {
            GameSessionController session = GameSessionController.Instance;
            float bottom = MissionUiLayout.Height - 68f;
            DrawPanelBackground(new Rect(18f, bottom, MissionUiLayout.Width - 36f, 50f));
            bool showHelp = session == null || session.Options.showControls;
            DungeonStageBootstrap bootstrap = FindAnyObjectByType<DungeonStageBootstrap>();
            string runLabel = bootstrap != null && bootstrap.IsRemixRun
                ? "REMIX · TIER " + bootstrap.ActiveDifficultyTier
                : "대표 임무";
            string text = showHelp ? "WASD 이동  ·  마우스 조준 / 클릭 발사  ·  SPACE 대시  ·  Q 스캔  ·  E 상호작용  ·  T NORA" : "ECHO VAULT · " + runLabel;
            GUI.Label(new Rect(34f, bottom + 8f, MissionUiLayout.Width - 320f, 34f), text, bodyStyle);
            GUI.Label(new Rect(MissionUiLayout.Width - 264f, bottom + 12f, 80f, 24f), FormatTime(session != null ? session.RunSeconds : 0f), valueStyle);
            if (DrawButton(new Rect(MissionUiLayout.Width - 164f, bottom + 8f, 130f, 34f), "ESC · 메뉴")) session?.SetPaused(true);
            if (GameSessionController.IsSimulationSuspended) return;
            string prompt = player != null && player.Interactor != null ? player.Interactor.CurrentPrompt : string.Empty;
            if (!string.IsNullOrEmpty(prompt))
            {
                Rect promptRect = MissionUiLayout.InteractionPrompt;
                DrawPanelBackground(promptRect);
                GUI.Label(Inset(promptRect, 6f), prompt, centeredStyle);
            }
        }

        // 탐지된 목표의 거리와 8방향을 화면 가장자리 안에 표시해 벽 밖 목표도 추적할 수 있게 합니다.
        private void DrawObjectiveMarker()
        {
            if (objective == null || !objective.HasVisibleMarker || GameSessionController.IsSimulationSuspended || Camera.main == null) return;
            Vector3 screen = Camera.main.WorldToScreenPoint(objective.TargetPosition + Vector3.up * 3.2f);
            Vector2 virtualPoint = new Vector2(
                screen.x / MissionUiLayout.Scale,
                (Screen.height - screen.y) / MissionUiLayout.Scale);
            Vector2 center = new Vector2(MissionUiLayout.Width * 0.5f, MissionUiLayout.Height * 0.5f);
            if (screen.z <= 0f)
                virtualPoint = center - (virtualPoint - center);
            Vector2 direction = virtualPoint - center;
            float x = Mathf.Clamp(virtualPoint.x - 85f, 24f, MissionUiLayout.Width - 194f);
            float y = Mathf.Clamp(virtualPoint.y - 36f, 30f, MissionUiLayout.ObjectiveMarkerMaximumY);
            if (x < 426f && y < 278f) y = 280f;
            if (objective.IsEscapeRoute && new Rect(x, y, 170f, 36f).Overlaps(MissionUiLayout.EscapeStatus)) y = 134f;
            NoraPresentationDriver nora = FindAnyObjectByType<NoraPresentationDriver>();
            if (nora != null && nora.IsPanelOpen && x + 170f > MissionUiLayout.Width - 500f && y < 432f) y = 434f;
            Rect marker = new Rect(x, y, 170f, 36f);
            DrawSolidRect(marker, PanelColor);
            DrawOutline(marker, BorderColor, 1f);
            GUI.Label(
                Inset(marker, 3f),
                GetDirectionGlyph(direction) + "  " + (objective.IsEscapeRoute ? "탈출 경로" : objective.Label) + " · " +
                    (objective.IsEscapeRoute && !missionDirector.Escape.HasValidRoute ? "확인 중" : Mathf.CeilToInt(objective.Distance) + "m"),
                smallStyle);
        }

        // 화면 중심에서 목표로 향하는 벡터를 읽기 쉬운 8방향 문자로 양자화합니다.
        public static string GetDirectionGlyph(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0.0001f)
                return "◎";

            float angle = Mathf.Atan2(-direction.y, direction.x) * Mathf.Rad2Deg;
            int sector = Mathf.RoundToInt(angle / 45f);
            if (sector < 0)
                sector += 8;
            switch (sector % 8)
            {
                case 0: return "→";
                case 1: return "↗";
                case 2: return "↑";
                case 3: return "↖";
                case 4: return "←";
                case 5: return "↙";
                case 6: return "↓";
                default: return "↘";
            }
        }

        // 두 결과의 의미를 설명하고 각 버튼을 기존 최종 선택 API에 연결합니다.
        private void DrawChoicePanel()
        {
            Rect panel = CenteredPanel(600f, 300f);
            DrawPanelBackground(panel);
            Label(panel, 24f, "최종 선택 // 이 신호를 어디로 보낼까요?", centeredStyle, 40f);
            Label(panel, 76f, "코어를 전송하면 NORA가 시설 밖으로 나갑니다.\n코어를 폐기하면 신호와 함께 위험도 사라집니다.\n두 선택 모두 임무를 완료합니다.", centeredStyle, 88f);
            if (DrawButton(new Rect(panel.x + 30f, panel.y + 192f, 255f, 64f), "코어 전송\nNORA 해방"))
                missionDirector.ResolveFinalChoice(MissionFinalChoice.ReleaseNora);
            if (DrawButton(new Rect(panel.x + 315f, panel.y + 192f, 255f, 64f), "코어 폐기\n위험 차단"))
                missionDirector.ResolveFinalChoice(MissionFinalChoice.DestroyCore);
        }

        // 선택에 따라 독립된 세 개의 자막 장면과 진행률을 24초 동안 보여줍니다.
        private void DrawEndingPanel()
        {
            Rect panel = CenteredPanel(670f, 430f);
            DrawPanelBackground(panel);
            Label(panel, 22f, ending.Title, centeredStyle, 42f);
            DrawEndingSignal(new Vector2(panel.center.x, panel.y + 142f));
            Label(panel, 214f, ending.BeatLabel, centeredStyle, 30f);
            Label(panel, 258f, ending.Narrative, centeredStyle, 74f);
            Rect progress = new Rect(panel.x + 40f, panel.y + 350f, panel.width - 80f, 3f);
            DrawSolidRect(progress, ButtonColor);
            DrawSolidRect(new Rect(progress.x, progress.y, progress.width * ending.Progress, progress.height), BorderColor);
            GUI.enabled = ending.CanSkip;
            if (DrawButton(new Rect(panel.x + 235f, panel.y + 374f, 200f, 36f), "연출 건너뛰기")) ending.Skip();
            GUI.enabled = true;
        }

        // 해방은 확장·상승 신호, 폐기는 수축·분해 신호로 표현하며 빠른 점멸 없이 서로 구분합니다.
        private void DrawEndingSignal(Vector2 center)
        {
            bool release = ending.Choice == MissionFinalChoice.ReleaseNora;
            float progress = ending.Progress;
            Color signal = release ? BorderColor : new Color(1f, 0.58f, 0.24f);
            float radius = release ? Mathf.Lerp(30f, 58f, progress) : Mathf.Lerp(58f, 12f, progress);
            for (int index = 0; index < 40; index++)
            {
                float angle = index / 40f * Mathf.PI * 2f + ending.Elapsed * (release ? 0.22f : -0.15f);
                Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                DrawSolidRect(new Rect(point.x - 2f, point.y - 2f, 4f, 4f), signal);
            }
            for (int index = 0; index < 7; index++)
            {
                float phase = Mathf.Repeat(ending.Elapsed * 0.16f + index / 7f, 1f);
                float x = release ? center.x + (index - 3) * 12f : center.x + (index - 3) * (18f + progress * 12f);
                float y = release ? center.y + 38f - phase * 86f : center.y + Mathf.Sin(index * 3f) * phase * 45f;
                DrawSolidRect(new Rect(x - 2f, y - 4f, 4f, release ? 9f : 4f), signal);
            }
            float coreSize = release ? 18f : Mathf.Lerp(22f, 3f, progress);
            DrawOutline(new Rect(center.x - coreSize, center.y - coreSize, coreSize * 2f, coreSize * 2f), signal, 2f);
        }

        // 실패 사유와 재시도·메뉴 경로를 한 화면에서 안내합니다.
        private void DrawFailurePanel()
        {
            Rect panel = CenteredPanel(550f, 250f);
            DrawPanelBackground(panel);
            bool timeout = missionDirector.FailureReason == MissionFailureReason.EscapeTimeout;
            Label(panel, 26f, timeout ? "시설 봉쇄 — 추출 연결 차단" : "드론 신호 소실", centeredStyle, 40f);
            Label(panel, 80f, timeout ? "제한 시간 안에 추출 구역에 도달하지 못했습니다.\n같은 임무를 처음부터 다시 시작할 수 있습니다." :
                "기체가 파괴되었습니다.\n스캔으로 위협을 확인하고 대시로 레이저를 통과해 보세요.", centeredStyle, 70f);
            if (DrawButton(new Rect(panel.x + 40f, panel.y + 172f, 230f, 44f), "임무 재시작")) gameFlowController?.RestartMission();
            if (DrawButton(new Rect(panel.x + 286f, panel.y + 172f, 224f, 44f), "옵션 / 조작 안내")) GameSessionController.Instance?.SetOptionsOpen(true);
        }

        // 실제 런 통계와 선택 결과를 표시하고 초기화된 다음 임무로 연결합니다.
        private void DrawCompletedPanel()
        {
            Rect panel = CenteredPanel(590f, 310f);
            DrawPanelBackground(panel);
            Label(panel, 24f, "MISSION COMPLETE // 임무 완료", centeredStyle, 42f);
            Label(panel, 78f, missionDirector.FinalChoice == MissionFinalChoice.ReleaseNora
                ? "NORA가 시설 밖으로 전송되었습니다." : "에코 코어를 폐기해 위험을 차단했습니다.", centeredStyle, 42f);
            GameSessionController session = GameSessionController.Instance;
            if (session != null)
                Label(panel, 136f, "작전 시간 " + FormatTime(session.RunSeconds) + "  ·  중계기 " + missionDirector.ActivatedRelayCount + "/" + missionDirector.RequiredRelayCount + "\n" +
                    "펄스 " + session.ShotsFired + "회  ·  스캔 " + session.ScansUsed + "회  ·  대시 " + session.DashesUsed + "회", centeredStyle, 62f);
            if (DrawButton(new Rect(panel.x + 35f, panel.y + 232f, 250f, 44f), "같은 임무 다시 시작")) gameFlowController?.RestartMission();
            if (DrawButton(new Rect(panel.x + 305f, panel.y + 232f, 250f, 44f), "다음 Remix Run")) gameFlowController?.StartNextRemixRun();
        }

        // 일시정지에서 재개·옵션·재시작·종료를 제공하고 파괴적 선택은 한 번 더 확인합니다.
        private void DrawPausePanel(GameSessionController session)
        {
            Rect panel = CenteredPanel(620f, 490f);
            DrawPanelBackground(panel);
            Label(panel, 22f, session.IsFocusPause ? "일시정지 // 화면 포커스 상실" : "일시정지 // 작전 대기", centeredStyle, 40f);
            Label(panel, 72f, "두 중계기 복구 → 코어 회수 → 입구 추출 → 최종 선택\nNORA 없이도 모든 필수 목표를 완료할 수 있습니다.", centeredStyle, 65f);
            Label(panel, 142f, "WASD 이동 · 마우스 조준 · 클릭 발사 · SPACE 대시\nQ 스캔 · E 상호작용 · T 통신 · ESC 재개\n채팅은 입력칸을 직접 클릭해 편집합니다. ESC는 편집부터 종료합니다.", bodyStyle, 78f);
            if (!string.IsNullOrEmpty(confirmAction))
            {
                Label(panel, 238f, confirmAction == "restart" ? "현재 임무 진행을 버리고 다시 시작할까요?" : "게임을 종료할까요? 현재 임무는 저장되지 않습니다.", centeredStyle, 66f);
                if (DrawButton(new Rect(panel.x + 34f, panel.y + 324f, 264f, 48f), "취소")) confirmAction = string.Empty;
                if (DrawButton(new Rect(panel.x + 322f, panel.y + 324f, 264f, 48f), "확인"))
                {
                    if (confirmAction == "restart") gameFlowController?.RestartMission();
                    else { session.PrepareToLeave(); Application.Quit(); }
                }
                return;
            }
            if (DrawButton(new Rect(panel.x + 34f, panel.y + 248f, 552f, 46f), "작전 재개")) session.SetPaused(false);
            if (DrawButton(new Rect(panel.x + 34f, panel.y + 306f, 552f, 46f), "음향 · 화면 · 접근성 옵션")) session.SetOptionsOpen(true);
            if (DrawButton(new Rect(panel.x + 34f, panel.y + 364f, 264f, 46f), "임무 재시작")) confirmAction = "restart";
            if (DrawButton(new Rect(panel.x + 322f, panel.y + 364f, 264f, 46f), "게임 종료")) confirmAction = "quit";
            Label(panel, 434f, "옵션은 이번 실행 동안 유지됩니다. 런 저장은 지원하지 않습니다.", smallStyle, 30f);
        }

        // 음향·카메라·효과와 화면 설정을 즉시 반영하며 미확정 해상도는 별도 확인을 요구합니다.
        private void DrawOptionsPanel(GameSessionController session)
        {
            Rect panel = CenteredPanel(670f, 610f);
            DrawPanelBackground(panel);
            Label(panel, 20f, "OPTIONS // 음향 · 화면 · 접근성", centeredStyle, 42f);
            bool oldEnabled = GUI.enabled;
            GUI.enabled = !session.ResolutionPending;
            PresentationOptions options = session.Options;
            options.masterVolume = DrawSlider(panel, 86f, "전체 음량", options.masterVolume);
            options.musicVolume = DrawSlider(panel, 130f, "탐사 / 경보 음악", options.musicVolume);
            options.effectsVolume = DrawSlider(panel, 174f, "효과음 / 통신", options.effectsVolume);
            options.cameraFeedback = DrawSlider(panel, 218f, "카메라 피드백", options.cameraFeedback);
            options.effectIntensity = DrawSlider(panel, 262f, "효과 밀도", options.effectIntensity);
            options.reduceFlashes = DrawToggle(new Rect(panel.x + 34f, panel.y + 310f, 602f, 36f), "광량 변화 줄이기 · 환경 펄스 고정", options.reduceFlashes);
            options.showControls = DrawToggle(new Rect(panel.x + 34f, panel.y + 356f, 602f, 36f), "하단 조작 안내 표시", options.showControls);
            if (!options.Equals(session.Options)) session.ApplyOptions(options);
            for (int index = 0; index < ResolutionLabels.Length; index++)
                if (DrawButton(new Rect(panel.x + 34f + index * 205f, panel.y + 410f, 192f, 36f),
                    (index == resolutionIndex ? "● " : string.Empty) + ResolutionLabels[index])) resolutionIndex = index;
            fullscreen = DrawToggle(new Rect(panel.x + 34f, panel.y + 458f, 356f, 36f), "전체 화면 (테두리 없음)", fullscreen);
            if (DrawButton(new Rect(panel.x + 412f, panel.y + 458f, 224f, 36f), Application.isEditor ? "화면 적용 · Player 전용" : "화면 설정 적용"))
                session.TryResolution(ResolutionWidths[resolutionIndex], ResolutionHeights[resolutionIndex], fullscreen);
            if (DrawButton(new Rect(panel.x + 34f, panel.y + 532f, 288f, 42f), "기본 옵션으로 복원")) session.ResetOptions();
            if (DrawButton(new Rect(panel.x + 348f, panel.y + 532f, 288f, 42f), "메뉴로 돌아가기")) session.SetOptionsOpen(false);
            GUI.enabled = oldEnabled;
        }

        // 슬라이더의 수치와 실제 채움 위치를 함께 보여줘 음소거·효과 끄기를 분명히 합니다.
        private float DrawSlider(Rect panel, float y, string label, float value)
        {
            GUI.Label(new Rect(panel.x + 34f, panel.y + y - 6f, 195f, 32f), label, bodyStyle);
            float result = GUI.HorizontalSlider(new Rect(panel.x + 248f, panel.y + y, 305f, 25f), value, 0f, 1f);
            GUI.Label(new Rect(panel.x + 566f, panel.y + y - 6f, 62f, 30f), Mathf.RoundToInt(result * 100f) + "%", valueStyle);
            return result;
        }

        // 체크 상태가 색과 텍스트 모두로 구분되는 큰 접근성 토글을 제공합니다.
        private bool DrawToggle(Rect rect, string label, bool value)
        {
            return DrawButton(rect, (value ? "[ON]  " : "[OFF]  ") + label) ? !value : value;
        }

        // 해상도 변경 후 보이는 화면을 확인하지 않으면 15초 뒤 자동 복원됨을 안내합니다.
        private void DrawResolutionConfirmation(GameSessionController session)
        {
            DrawScrim();
            Rect panel = CenteredPanel(580f, 250f);
            DrawPanelBackground(panel);
            Label(panel, 30f, "이 화면 설정을 유지할까요?", centeredStyle, 38f);
            Label(panel, 82f, Mathf.CeilToInt(session.ResolutionSecondsLeft) + "초 뒤 이전 화면으로 돌아갑니다.\nESC 또는 포커스 상실 시에도 자동 복원합니다.", centeredStyle, 72f);
            if (DrawButton(new Rect(panel.x + 30f, panel.y + 177f, 250f, 44f), "이전 설정 복원")) session.RevertResolution();
            if (DrawButton(new Rect(panel.x + 300f, panel.y + 177f, 250f, 44f), "이 설정 유지")) session.ConfirmResolution();
        }

        // 중요한 사건만 짧은 배너로 알려 발사·스캔의 반복 알림이 목표를 덮지 않게 합니다.
        private void HandleFeedback(MissionFeedbackEvent feedback)
        {
            switch (feedback.Cue)
            {
                case MissionCue.RelayRestored: banner = "전력 중계기 복구 · 구역 전원이 돌아왔습니다"; break;
                case MissionCue.CoreAcquired: banner = "코어 회수 · 경보 발생! 입구 추출 지점으로 복귀하세요"; break;
                case MissionCue.GateOpen: banner = "비상문 개방 · 가까운 단축 통로를 사용할 수 있습니다"; break;
                case MissionCue.CacheRecovered: banner = "선택 데이터 캐시 복구 · NORA의 기록을 확인하세요"; break;
                case MissionCue.Repair: banner = "응급 수리 완료 · 이번 임무의 수리 기회를 사용했습니다"; break;
                case MissionCue.EscapeWarning: banner = feedback.Strength >= (float)EscapeUrgency.Critical
                    ? "시설 시스템: 봉쇄 임박 · 즉시 추출하세요"
                    : "시설 시스템: 절반 경과 · 복귀를 서두르세요"; break;
                default: return;
            }
            bannerDeadline = Time.time + 3.5f;
        }

        // 현재 단계의 목표와 다음 행동을 짧은 한국어 문장으로 반환합니다.
        private string GetObjectiveText()
        {
            if (missionDirector == null) return "미션 시스템 준비 중";
            if (missionDirector.HasFailed) return "임무 실패 · 재시작할 수 있습니다";
            switch (missionDirector.Phase)
            {
                case MissionPhase.Briefing: return "시설 진입 · 두 중계기를 복구한 뒤 코어를 회수하세요";
                case MissionPhase.ActivatingRelays: return "전력 중계기 복구 " + missionDirector.ActivatedRelayCount + "/" + missionDirector.RequiredRelayCount + " · Q 스캔 / 근처에서 E";
                case MissionPhase.VaultUnlocked: return "금고 해제 · 에코 코어 근처에서 E로 회수하세요";
                case MissionPhase.CoreAcquired:
                case MissionPhase.AlarmEscape: return "경보 탈출 · 입구의 녹색 추출 구역으로 복귀하세요";
                case MissionPhase.FinalChoice: return "추출 준비 완료 · 에코 코어의 운명을 선택하세요";
                case MissionPhase.Completed: return "임무 완료 · 드론 귀환";
                default: return string.Empty;
            }
        }

        // 모든 메뉴에 공통 불투명 패널과 얇은 신호색 외곽선을 적용합니다.
        private static void DrawPanelBackground(Rect rect)
        {
            DrawSolidRect(rect, PanelColor);
            DrawOutline(rect, BorderColor, 1f);
            DrawSolidRect(new Rect(rect.x, rect.y, 4f, rect.height), BorderColor);
        }

        // 클릭·호버·비활성 상태를 구분하고 실제 클릭에만 확인 음을 재생합니다.
        private bool DrawButton(Rect rect, string label)
        {
            DrawSolidRect(rect, !GUI.enabled ? new Color(0.06f, 0.09f, 0.11f) : rect.Contains(Event.current.mousePosition) ? HoverColor : ButtonColor);
            DrawOutline(rect, BorderColor, 1f);
            bool clicked = GUI.Button(rect, label, buttonStyle);
            if (clicked) MissionFeedback.Emit(MissionCue.UiConfirm, Vector3.zero);
            return clicked;
        }

        // 모달 뒤 화면을 어둡게 해 게임 장면과 조작 가능한 메뉴의 경계를 드러냅니다.
        private static void DrawScrim()
        {
            DrawSolidRect(new Rect(0f, 0f, MissionUiLayout.Width, MissionUiLayout.Height), new Color(0.003f, 0.008f, 0.018f, 0.72f));
        }

        // 공유 흰 텍스처를 사용해 프레임마다 새 텍스처를 할당하지 않고 사각형을 그립니다.
        private static void DrawSolidRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill);
            GUI.color = previous;
        }

        // 패널과 버튼의 외곽선 네 변을 고정 두께로 그립니다.
        private static void DrawOutline(Rect rect, Color color, float thickness)
        {
            DrawSolidRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawSolidRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            DrawSolidRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawSolidRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        // 메뉴 내부 문구에 일정한 좌우 여백을 부여합니다.
        private static void Label(Rect panel, float y, string text, GUIStyle style, float height)
        {
            GUI.Label(new Rect(panel.x + 30f, panel.y + y, panel.width - 60f, height), text, style);
        }

        // 작은 상태 패널 내부의 여백 영역을 계산합니다.
        private static Rect Inset(Rect rect, float margin)
        {
            return new Rect(rect.x + margin, rect.y + margin, rect.width - margin * 2f, rect.height - margin * 2f);
        }

        // 가상 화면 기준 중앙 패널을 계산해 창 크기가 달라도 잘리지 않게 합니다.
        private static Rect CenteredPanel(float width, float height)
        {
            return new Rect((MissionUiLayout.Width - width) * 0.5f, (MissionUiLayout.Height - height) * 0.5f, width, height);
        }

        // 실제 런 시간을 분·초로 표시하고 부동소수점 누적값을 UI에서만 반올림합니다.
        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        // 명시적 고대비 글자색과 글자 크기를 사용하는 공통 UI 스타일을 한 번 생성합니다.
        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(0.48f, 0.92f, 1f);
            escapeTimerStyle = new GUIStyle(titleStyle) { fontSize = 28, wordWrap = false };
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            bodyStyle.normal.textColor = new Color(0.94f, 0.98f, 1f);
            smallStyle = new GUIStyle(bodyStyle) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            centeredStyle = new GUIStyle(bodyStyle) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            valueStyle = new GUIStyle(bodyStyle) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            foreach (GUIStyleState state in new[] { buttonStyle.normal, buttonStyle.hover, buttonStyle.active, buttonStyle.focused })
            { state.background = null; state.textColor = Color.white; }
        }

        // Scene 로드 순서와 재시작을 고려해 비어 있는 참조만 다시 찾습니다.
        private void ResolveReferences()
        {
            if (missionDirector == null) missionDirector = MissionDirector.Instance != null ? MissionDirector.Instance : FindAnyObjectByType<MissionDirector>();
            if (gameFlowController == null) gameFlowController = FindAnyObjectByType<GameFlowController>();
            if (player == null) player = FindAnyObjectByType<PlayerDroneController>();
            if (playerHealth == null && player != null) playerHealth = player.GetComponent<DamageReceiver>();
            if (ending == null) ending = FindAnyObjectByType<MissionEndingDirector>();
            if (objective == null) objective = FindAnyObjectByType<MissionObjectivePresenter>();
        }
    }
}
