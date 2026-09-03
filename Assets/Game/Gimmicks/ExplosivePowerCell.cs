using System.Collections.Generic;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DamageReceiver))]
    public sealed class ExplosivePowerCell : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float explosionRadius = 4f;
        [SerializeField, Min(1f)] private float explosionDamage = 58f;

        private DamageReceiver damageReceiver;
        private bool exploded;

        // 같은 오브젝트의 DamageReceiver를 찾습니다.
        private void Awake()
        {
            damageReceiver = GetComponent<DamageReceiver>();
        }

        // 파괴 이벤트를 구독해 폭발을 한 번만 실행합니다.
        private void OnEnable()
        {
            if (damageReceiver == null)
                damageReceiver = GetComponent<DamageReceiver>();
            if (damageReceiver != null)
                damageReceiver.Died += HandleDied;
            exploded = false;
        }

        // 비활성화 시 DamageReceiver 이벤트 구독을 해제합니다.
        private void OnDisable()
        {
            if (damageReceiver != null)
                damageReceiver.Died -= HandleDied;
        }

        // 전력 셀 파괴를 주변 피해로 변환합니다.
        private void HandleDied(DamageReceiver receiver)
        {
            Explode();
        }

        // 반경 내 고유 DamageReceiver에 폭발 피해를 한 번씩 적용합니다.
        public void Explode()
        {
            if (exploded || GameSessionController.IsSimulationSuspended)
                return;
            exploded = true;
            MissionFeedback.Emit(MissionCue.PowerCellBurst, transform.position);

            Collider[] overlaps = Physics.OverlapSphere(transform.position, explosionRadius, ~0, QueryTriggerInteraction.Ignore);
            HashSet<DamageReceiver> damaged = new HashSet<DamageReceiver>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                DamageReceiver receiver = overlaps[i] != null
                    ? overlaps[i].GetComponentInParent<DamageReceiver>()
                    : null;
                if (receiver == null || receiver == damageReceiver || !damaged.Add(receiver))
                    continue;
                receiver.TakeDamage(explosionDamage, gameObject);
            }

            Debug.DrawRay(transform.position, Vector3.up * explosionRadius, Color.yellow, 1f);
        }

        // Scene View에서 폭발 반경을 표시합니다.
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}
