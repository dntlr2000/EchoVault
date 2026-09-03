using System.Collections.Generic;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class DroneScanner : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float scanRadius = 10f;
        [SerializeField, Min(0.1f)] private float cooldown = 2f;
        [SerializeField, Min(0.1f)] private float highlightDuration = 1.4f;
        [SerializeField] private LayerMask scanMask = ~0;

        private float cooldownRemaining;

        public bool IsReady { get { return cooldownRemaining <= 0f; } }
        public float CooldownNormalized { get { return cooldown > 0f ? Mathf.Clamp01(cooldownRemaining / cooldown) : 0f; } }
        public float ScanRadius { get { return scanRadius; } }

        // 스캔 재사용 대기시간을 매 프레임 갱신합니다.
        private void Update()
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
        }

        // 주변의 고유 ScanTarget을 찾아 일정 시간 강조합니다.
        public bool TryScan()
        {
            if (!IsReady || GameSessionController.IsSimulationSuspended)
                return false;

            cooldownRemaining = cooldown;
            MissionFeedback.Emit(MissionCue.Scan, transform.position, strength: scanRadius);
            Collider[] overlaps = Physics.OverlapSphere(
                transform.position,
                scanRadius,
                scanMask,
                QueryTriggerInteraction.Collide);
            HashSet<ScanTarget> revealedTargets = new HashSet<ScanTarget>();

            for (int i = 0; i < overlaps.Length; i++)
            {
                ScanTarget target = overlaps[i] != null
                    ? overlaps[i].GetComponentInParent<ScanTarget>()
                    : null;
                if (target != null && revealedTargets.Add(target))
                    target.Reveal(highlightDuration);
            }

            return true;
        }

        // 스캔을 즉시 다시 사용할 수 있도록 대기시간을 초기화합니다.
        public void ResetScanner()
        {
            cooldownRemaining = 0f;
        }

        // Scene View에서 스캔 반경을 표시합니다.
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 0.9f, 1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, scanRadius);
        }
    }
}
