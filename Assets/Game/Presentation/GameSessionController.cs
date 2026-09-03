using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class GameSessionController : MonoBehaviour
    {
        private static PresentationOptions savedOptions = PresentationOptions.Default;
        private PlayerDroneController player;
        private NoraPresentationDriver nora;
        private MissionDirector mission;
        private InputAction pauseAction;
        private bool restoreNora;
        private float previousTimeScale = 1f;
        private bool previousAudioPause;
        private int pauseChangedFrame = -1;
        private int previousWidth;
        private int previousHeight;
        private FullScreenMode previousScreenMode;
        private float resolutionDeadline;
        private int resumeGuardFrame = -1;
        private bool started;

        public static GameSessionController Instance { get; private set; }
        public PresentationOptions Options => savedOptions;
        public bool IsPaused { get; private set; }
        public bool OptionsOpen { get; private set; }
        public bool ResolutionPending { get; private set; }
        public bool IsFocusPause { get; private set; }
        public float ResolutionSecondsLeft => ResolutionPending ? Mathf.Max(0f, resolutionDeadline - Time.unscaledTime) : 0f;
        public float RunSeconds { get; private set; }
        public int ShotsFired { get; private set; }
        public int ScansUsed { get; private set; }
        public int DashesUsed { get; private set; }
        public event Action<PresentationOptions> OptionsChanged;

        public static bool IsSimulationSuspended =>
            (Instance != null && (Instance.IsPaused || Time.frameCount == Instance.resumeGuardFrame)) ||
            (MissionDirector.Instance != null && (MissionDirector.Instance.HasFailed ||
                MissionDirector.Instance.Phase == MissionPhase.FinalChoice ||
                MissionDirector.Instance.Phase == MissionPhase.Completed));

        // 도메인 재사용 여부와 무관하게 새 Player 실행의 옵션을 기본값으로 시작합니다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSessionStatics()
        {
            Instance = null;
            savedOptions = PresentationOptions.Default;
        }

        // 전역 시간 소유권은 하나의 Scene 세션만 가지도록 중복을 거부합니다.
        private void Awake()
        {
            if (Instance != null && Instance != this)
                throw new InvalidOperationException("More than one game session owns pause state.");
            Instance = this;
        }

        // 기존 플레이어 입력·임무·연출 신호에 연결하고 파일 없이 세션 옵션을 복원합니다.
        private void Start()
        {
            started = true;
            player = FindAnyObjectByType<PlayerDroneController>();
            nora = FindAnyObjectByType<NoraPresentationDriver>();
            mission = MissionDirector.Instance;
            pauseAction = InputSystem.actions?.FindAction("Gameplay/Pause", false);
            if (player != null) player.PauseRequested += TogglePause;
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented += RecordCue;
            ApplyOptions(savedOptions);
        }

        // 정지 상태에서도 Esc와 해상도 복원 타이머는 실제 경과 시간으로 처리합니다.
        private void Update()
        {
            bool terminal = mission != null && (mission.HasFailed || mission.Phase == MissionPhase.FinalChoice || mission.Phase == MissionPhase.Completed);
            if ((IsPaused || terminal) && Time.frameCount != pauseChangedFrame && pauseAction != null && pauseAction.WasPressedThisFrame())
                TogglePause();
            if (ResolutionPending && Time.unscaledTime >= resolutionDeadline)
                RevertResolution();
            if (!IsPaused && mission != null && !mission.HasFailed &&
                mission.Phase != MissionPhase.Briefing && mission.Phase != MissionPhase.Completed &&
                mission.Phase != MissionPhase.FinalChoice)
                RunSeconds += Time.deltaTime;
        }

        // Scene 교체 시 구독과 이 세션이 정지한 시간·오디오를 원래 상태로 되돌립니다.
        private void OnDestroy()
        {
            if (player != null) player.PauseRequested -= TogglePause;
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented -= RecordCue;
            if (Instance != this) return;
            if (ResolutionPending) RevertResolution();
            RestoreSimulation();
            Instance = null;
            OptionsChanged = null;
        }

        // 운영체제 포커스 상실은 자동 재개하지 않는 안전한 일시정지로 변환합니다.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!started || (Application.isEditor && Application.isBatchMode)) return;
            HandleFocusState(hasFocus);
        }

        // 포커스 상실 시 미확정 화면 설정을 되돌리고 채팅 편집 소유권도 해제합니다.
        public void HandleFocusState(bool hasFocus)
        {
            if (hasFocus || !Application.isPlaying) return;
            if (ResolutionPending) RevertResolution();
            SetPaused(true);
            IsFocusPause = true;
        }

        // Esc는 옵션·확인 화면을 먼저 닫고 그다음에 일시정지를 해제합니다.
        public void TogglePause()
        {
            if (Time.frameCount == pauseChangedFrame) return;
            if (ResolutionPending) { RevertResolution(); return; }
            if (OptionsOpen) { SetOptionsOpen(false); pauseChangedFrame = Time.frameCount; return; }
            SetPaused(!IsPaused);
        }

        // 정지 시 시뮬레이션과 채팅 입력을 함께 잠그고 재개 시 같은 프레임 입력을 버립니다.
        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            pauseChangedFrame = Time.frameCount;
            if (paused)
            {
                previousTimeScale = Time.timeScale;
                previousAudioPause = AudioListener.pause;
                IsPaused = true;
                Time.timeScale = 0f;
                AudioListener.pause = true;
                if (nora == null) nora = FindAnyObjectByType<NoraPresentationDriver>();
                restoreNora = nora != null && nora.IsPanelOpen;
                nora?.SetPanelOpen(false);
            }
            else
            {
                if (ResolutionPending) RevertResolution();
                RestoreSimulation();
                OptionsOpen = false;
                IsFocusPause = false;
                resumeGuardFrame = Time.frameCount;
                if (nora != null && restoreNora) nora.SetPanelOpen(true);
            }
            MissionFeedback.Emit(MissionCue.UiConfirm, Vector3.zero);
        }

        // 옵션은 항상 일시정지 안에서 열고 게임 입력과 음향 믹스를 분리합니다.
        public void SetOptionsOpen(bool open)
        {
            if (open) SetPaused(true);
            OptionsOpen = open;
            MissionFeedback.Emit(MissionCue.UiConfirm, Vector3.zero);
        }

        // 정규화한 옵션을 현재 실행 메모리에 보존하고 구독자에게 즉시 알립니다.
        public void ApplyOptions(PresentationOptions value)
        {
            savedOptions = value.Sanitized();
            OptionsChanged?.Invoke(savedOptions);
        }

        // 사용자 조정값을 프로젝트 자산이나 레지스트리를 쓰지 않고 기본값으로 돌립니다.
        public void ResetOptions()
        {
            ApplyOptions(PresentationOptions.Default);
        }

        // 지원 화면 설정을 미리 적용하고 15초 안에 확인하지 않으면 원래 설정으로 복원합니다.
        public bool TryResolution(int width, int height, bool fullscreen)
        {
            if (!IsPaused || ResolutionPending || Application.isEditor ||
                !((width == 1280 && height == 720) || (width == 1600 && height == 900) ||
                  (width == 1920 && height == 1080))) return false;
            previousWidth = Screen.width;
            previousHeight = Screen.height;
            previousScreenMode = Screen.fullScreenMode;
            Screen.SetResolution(width, height, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            resolutionDeadline = Time.unscaledTime + 15f;
            ResolutionPending = true;
            return true;
        }

        // 실제 사용자가 볼 수 있는 화면 설정을 확인한 경우에만 복원 타이머를 해제합니다.
        public void ConfirmResolution()
        {
            ResolutionPending = false;
        }

        // 미확정 화면 설정을 적용 이전의 크기와 전체 화면 모드로 되돌립니다.
        public void RevertResolution()
        {
            if (!ResolutionPending) return;
            ResolutionPending = false;
            Screen.SetResolution(previousWidth, previousHeight, previousScreenMode);
        }

        // 재시작·종료 직전에 이 세션이 소유한 정지 상태를 먼저 정리합니다.
        public void PrepareToLeave()
        {
            if (ResolutionPending) RevertResolution();
            RestoreSimulation();
            OptionsOpen = false;
        }

        // 실제 성공한 행동의 연출 신호만 결과 화면의 실행 통계로 집계합니다.
        private void RecordCue(MissionFeedbackEvent feedback)
        {
            if (feedback.Cue == MissionCue.Pulse) ShotsFired++;
            if (feedback.Cue == MissionCue.Scan) ScansUsed++;
            if (feedback.Cue == MissionCue.Dash) DashesUsed++;
        }

        // 자신이 일시정지했을 때만 전역 시간을 복구해 다른 시스템의 설정을 덮어쓰지 않습니다.
        private void RestoreSimulation()
        {
            if (!IsPaused) return;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            IsPaused = false;
        }
    }
}
