using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class VaultDoor : MonoBehaviour
    {
        [SerializeField] private MissionDirector missionDirector;
        [SerializeField] private Transform movingPanel;
        [SerializeField] private Vector3 openLocalOffset = new Vector3(0f, 4.5f, 0f);
        [SerializeField, Min(0.1f)] private float moveSpeed = 3f;
        [SerializeField] private bool opensWithVaultUnlock = true;

        private Vector3 closedLocalPosition;
        private Transform retractingVisual;
        private Vector3 closedVisualScale = Vector3.one;
        private bool open;

        public bool IsOpen { get { return open; } }
        public bool IsEmergencyGate { get { return !opensWithVaultUnlock; } }
        public Transform MovingPanel { get { return movingPanel; } }
        public Transform RetractingVisual { get { return retractingVisual; } }
        public bool IsFullyOpen
        {
            get { return open && movingPanel != null &&
                         Vector3.Distance(movingPanel.localPosition, closedLocalPosition + openLocalOffset) < 0.02f; }
        }

        // 움직이는 문 패널과 초기 닫힘 위치를 저장합니다.
        private void Awake()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null ? MissionDirector.Instance : FindAnyObjectByType<MissionDirector>();
            if (movingPanel == null)
                movingPanel = transform.Find("Panel");
            if (movingPanel != null)
                closedLocalPosition = movingPanel.localPosition;
        }

        // 미션 상태 변경 이벤트를 구독합니다.
        private void OnEnable()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null ? MissionDirector.Instance : FindAnyObjectByType<MissionDirector>();
            if (missionDirector != null)
                missionDirector.PhaseChanged += HandlePhaseChanged;
        }

        // 현재 단계에 맞는 초기 문 상태를 적용합니다.
        private void Start()
        {
            if (missionDirector != null)
                HandlePhaseChanged(missionDirector.Phase);
        }

        // 구독한 미션 이벤트를 해제합니다.
        private void OnDisable()
        {
            if (missionDirector != null)
                missionDirector.PhaseChanged -= HandlePhaseChanged;
        }

        // 충돌 패널을 이동하고 M4 셔터 외형만 접어 열린 문이 플레이어를 가리지 않게 합니다.
        private void FixedUpdate()
        {
            if (movingPanel == null)
                return;
            Vector3 target = closedLocalPosition + (open ? openLocalOffset : Vector3.zero);
            movingPanel.localPosition = Vector3.MoveTowards(movingPanel.localPosition, target, moveSpeed * Time.fixedDeltaTime);
            UpdateRetractingVisual();
        }

        // 고정 Stable 루트와 문틀은 움직이지 않고 차단 Collider가 달린 자식 Panel만 연결합니다.
        public void ConfigureMovingPanel(Transform panel, Vector3 openOffset)
        {
            if (panel == null || panel == transform || !panel.IsChildOf(transform))
                throw new System.ArgumentException("The moving door panel must be a child of the stable door root.");
            BoxCollider blocker = panel.GetComponent<BoxCollider>();
            if (blocker == null || !blocker.enabled || blocker.isTrigger)
                throw new System.ArgumentException("The moving door panel requires an enabled solid BoxCollider.");
            movingPanel = panel;
            closedLocalPosition = movingPanel.localPosition;
            openLocalOffset = openOffset;
        }

        // 충돌체가 없는 셔터 외형만 연결하며 M1 문과 Panel Collider의 크기는 변경하지 않습니다.
        public void ConfigureRetractingVisual(Transform visual)
        {
            if (movingPanel == null || visual == null || visual == movingPanel || !visual.IsChildOf(movingPanel))
                throw new System.ArgumentException("The retracting visual must be a child of the moving panel.");
            if (visual.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new System.ArgumentException("Only collider-free door visuals may retract.");
            retractingVisual = visual;
            closedVisualScale = visual.localScale;
            UpdateRetractingVisual();
        }

        // 이동량에 비례해 셔터 높이를 상부 하우징 안으로 수납하되 차단체와 문틀은 축소하지 않습니다.
        private void UpdateRetractingVisual()
        {
            if (retractingVisual == null)
                return;
            float progress = openLocalOffset.sqrMagnitude > 0.0001f
                ? Mathf.Clamp01(Vector3.Dot(movingPanel.localPosition - closedLocalPosition, openLocalOffset) / openLocalOffset.sqrMagnitude)
                : 0f;
            Vector3 scale = closedVisualScale;
            scale.y *= Mathf.Lerp(1f, 0.025f, progress);
            retractingVisual.localScale = scale;
        }

        // 금고 해제 이후 단계에서 문을 열도록 상태를 갱신합니다.
        private void HandlePhaseChanged(MissionPhase phase)
        {
            if (opensWithVaultUnlock)
                open = phase >= MissionPhase.VaultUnlocked;
            else if (phase == MissionPhase.Briefing)
                open = false;
        }

        // 자동 검증과 제작 도구가 문 상태를 직접 지정하게 합니다.
        public void SetOpen(bool shouldOpen)
        {
            open = shouldOpen;
        }

        // LevelMaker의 비상문을 금고 진행 자동 개방에서 분리하고 닫힌 상태로 준비합니다.
        public void ConfigureAsEmergencyGate()
        {
            opensWithVaultUnlock = false;
            open = false;
        }

        // 비상문으로 구성된 닫힌 문에 한해 소비자 권한 검증 이후 우회 개방을 적용합니다.
        public bool TryOpenEmergencyBypass()
        {
            if (GameSessionController.IsSimulationSuspended || opensWithVaultUnlock || open || movingPanel == null)
                return false;

            open = true;
            MissionFeedback.Emit(MissionCue.GateOpen, transform.position);
            return true;
        }
    }
}
