using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class MissionObjectivePresenter : MonoBehaviour
    {
        private MissionDirector mission;
        private PlayerDroneController player;
        private float nextRefresh;
        private Transform target;
        private ScanTarget targetScan;

        public string Label { get; private set; } = "시설 진입";
        public float Distance { get; private set; }
        public Vector3 TargetPosition => target != null ? target.position : Vector3.zero;
        public bool IsEscapeRoute => mission != null && mission.Phase == MissionPhase.AlarmEscape && mission.Escape != null && mission.Escape.IsPrepared;
        public bool HasVisibleMarker => target != null && (IsEscapeRoute || Distance <= 10f || (targetScan != null && targetScan.IsRevealed));

        // 목표 표시가 임무 권한을 가지지 않도록 기존 상태와 플레이어 위치만 읽습니다.
        private void Start()
        {
            mission = MissionDirector.Instance;
            player = FindAnyObjectByType<PlayerDroneController>();
            if (mission != null) mission.PhaseChanged += HandlePhaseChanged;
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented += HandleFeedback;
            RefreshTarget();
        }

        // Scene 교체 시 단계·목표 이벤트 구독을 모두 정리합니다.
        private void OnDestroy()
        {
            if (mission != null) mission.PhaseChanged -= HandlePhaseChanged;
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented -= HandleFeedback;
        }

        // 단계가 바뀌는 즉시 이전 목표 표식을 지워 회수한 코어가 잠시 남지 않게 합니다.
        private void HandlePhaseChanged(MissionPhase phase)
        {
            RefreshTarget();
        }

        // 개별 중계기의 활성 플래그가 확정된 신호 뒤에 남은 목표를 다시 선택합니다.
        private void HandleFeedback(MissionFeedbackEvent feedback)
        {
            if (feedback.Cue == MissionCue.RelayRestored || feedback.Cue == MissionCue.CoreAcquired ||
                feedback.Cue == MissionCue.Extraction) RefreshTarget();
        }

        // 중계기는 탐지된 목표만 표시하고 탈출은 자동 공개된 실제 통로 경로 거리를 사용합니다.
        private void Update()
        {
            if (Time.time >= nextRefresh)
            {
                nextRefresh = Time.time + 0.25f;
                RefreshTarget();
            }
            if (target != null && player != null)
                Distance = IsEscapeRoute && mission.Escape.HasValidRoute ? mission.Escape.Snapshot.RouteDistanceMeters :
                    Vector3.Distance(player.transform.position, target.position);
        }

        // 현재 단계의 미완료 목표 중 가장 가까운 대상을 찾고 완료·실패 시 표시를 제거합니다.
        private void RefreshTarget()
        {
            target = null;
            targetScan = null;
            Distance = 0f;
            if (mission == null || player == null || mission.HasFailed) return;
            switch (mission.Phase)
            {
                case MissionPhase.ActivatingRelays:
                    Label = "전력 중계기";
                    foreach (RelayGimmick relay in FindObjectsByType<RelayGimmick>())
                        if (!relay.IsActivated) SelectNearest(relay.transform);
                    break;
                case MissionPhase.VaultUnlocked:
                    Label = "에코 코어";
                    VaultCoreObjective core = FindAnyObjectByType<VaultCoreObjective>();
                    if (core != null && !core.IsAcquired) target = core.transform;
                    break;
                case MissionPhase.AlarmEscape:
                    Label = "입구 추출 지점";
                    ExtractionZone extraction = FindAnyObjectByType<ExtractionZone>();
                    if (extraction != null) target = extraction.transform;
                    break;
            }
            if (target != null)
            {
                targetScan = target.GetComponent<ScanTarget>();
                Distance = Vector3.Distance(player.transform.position, target.position);
            }
        }

        // 동일한 미션 목표만 거리 비교하며 NORA의 공개 행동·사용 횟수에는 관여하지 않습니다.
        private void SelectNearest(Transform candidate)
        {
            if (target == null || (candidate.position - player.transform.position).sqrMagnitude <
                (target.position - player.transform.position).sqrMagnitude)
                target = candidate;
        }
    }
}
