using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class DroneDash : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float dashSpeed = 22f;
        [SerializeField, Min(0.02f)] private float dashDuration = 0.16f;
        [SerializeField, Min(0.1f)] private float cooldown = 1.1f;

        private Vector3 dashDirection;
        private float dashTimeRemaining;
        private float cooldownRemaining;

        public bool IsDashing { get { return dashTimeRemaining > 0f; } }
        public bool IsReady { get { return cooldownRemaining <= 0f && !IsDashing; } }
        public float CooldownNormalized { get { return cooldown > 0f ? Mathf.Clamp01(cooldownRemaining / cooldown) : 0f; } }
        public Vector3 CurrentVelocity { get { return IsDashing ? dashDirection * dashSpeed : Vector3.zero; } }

        // 대시 지속 시간과 재사용 대기시간을 매 프레임 줄입니다.
        private void Update()
        {
            dashTimeRemaining = Mathf.Max(0f, dashTimeRemaining - Time.deltaTime);
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
        }

        // 준비된 상태에서 수평 방향 대시를 시작합니다.
        public bool TryStartDash(Vector3 direction)
        {
            if (!IsReady || GameSessionController.IsSimulationSuspended)
                return false;

            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = transform.forward;

            dashDirection = direction.normalized;
            dashTimeRemaining = dashDuration;
            cooldownRemaining = cooldown;
            MissionFeedback.Emit(MissionCue.Dash, transform.position, transform.position + dashDirection * dashSpeed * dashDuration);
            return true;
        }

        // 대시 상태와 재사용 대기시간을 즉시 초기화합니다.
        public void ResetDash()
        {
            dashDirection = Vector3.zero;
            dashTimeRemaining = 0f;
            cooldownRemaining = 0f;
        }
    }
}
