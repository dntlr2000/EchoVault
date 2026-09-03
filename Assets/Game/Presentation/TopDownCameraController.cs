using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class TopDownCameraController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 18f, -14f);
        [SerializeField, Min(0.01f)] private float positionSmoothTime = 0.12f;
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 0.5f, 2f);

        private Vector3 velocity;
        private Vector3 basePosition;
        private float trauma;

        public float FeedbackOffsetMagnitude { get; private set; }
        public const float MaximumFeedbackOffset = 0.32f;

        // 첫 프레임에 플레이어를 찾고 카메라를 즉시 배치합니다.
        private void Start()
        {
            ResolveTarget();
            SnapToTarget();
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented += HandleFeedback;
        }

        // Scene 재시작 시 이전 카메라가 연출 신호를 계속 받지 않게 구독을 해제합니다.
        private void OnDestroy()
        {
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented -= HandleFeedback;
        }

        // 플레이어를 부드럽게 추적하고 일정한 탑다운 각도를 유지합니다.
        private void LateUpdate()
        {
            if (target == null)
                ResolveTarget();
            if (target == null)
                return;

            Vector3 desiredPosition = target.position + offset;
            basePosition = Vector3.SmoothDamp(
                basePosition,
                desiredPosition,
                ref velocity,
                positionSmoothTime);
            trauma = Mathf.MoveTowards(trauma, 0f, Time.deltaTime * 1.8f);
            float amount = GameSessionController.Instance != null
                ? GameSessionController.Instance.Options.cameraFeedback : PresentationOptions.Default.cameraFeedback;
            Vector3 feedback = new Vector3(Mathf.Sin(Time.time * 32f) * 0.18f,
                0.2f, Mathf.Cos(Time.time * 27f) * 0.12f) * (trauma * trauma * amount);
            feedback = Vector3.ClampMagnitude(feedback, MaximumFeedbackOffset);
            FeedbackOffsetMagnitude = feedback.magnitude;
            transform.position = basePosition + feedback;
            transform.LookAt(target.position + lookOffset, Vector3.up);
        }

        // 가까운 주요 사건만 최대 32cm 이내의 짧은 피드백으로 변환합니다.
        private void HandleFeedback(MissionFeedbackEvent feedback)
        {
            if (target == null || Vector3.Distance(target.position, feedback.Position) > 18f) return;
            float impact = feedback.Cue == MissionCue.PlayerHit ? 0.8f :
                feedback.Cue == MissionCue.CoreAcquired ? 0.8f :
                feedback.Cue == MissionCue.RelayRestored ? 0.5f :
                feedback.Cue == MissionCue.PowerCellBurst ? 0.65f :
                feedback.Cue == MissionCue.Dash ? 0.4f : 0f;
            trauma = Mathf.Min(1f, Mathf.Max(trauma, impact));
        }

        // 장면의 플레이어 드론을 추적 대상으로 찾습니다.
        private void ResolveTarget()
        {
            PlayerDroneController player = FindAnyObjectByType<PlayerDroneController>();
            target = player != null ? player.transform : null;
        }

        // 현재 대상 기준의 목표 위치와 회전으로 즉시 이동합니다.
        public void SnapToTarget()
        {
            if (target == null)
                ResolveTarget();
            if (target == null)
                return;

            transform.position = target.position + offset;
            basePosition = transform.position;
            transform.LookAt(target.position + lookOffset, Vector3.up);
            velocity = Vector3.zero;
            trauma = 0f;
            FeedbackOffsetMagnitude = 0f;
        }
    }
}
