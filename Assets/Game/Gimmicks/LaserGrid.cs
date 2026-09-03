using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class LaserGrid : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float activeDuration = 1.4f;
        [SerializeField, Min(0.1f)] private float inactiveDuration = 1.1f;
        [SerializeField, Min(1f)] private float damage = 28f;
        [SerializeField, Min(0.1f)] private float repeatDamageDelay = 0.65f;
        [SerializeField] private Collider damageTrigger;
        [SerializeField] private Renderer gridRenderer;

        private float timer;
        private float nextDamageTime;
        private bool active;

        public bool IsActive { get { return active; } }

        // 피해 Trigger와 시각 Renderer 참조를 준비합니다.
        private void Awake()
        {
            if (damageTrigger == null)
                damageTrigger = GetComponent<Collider>();
            if (gridRenderer == null)
                gridRenderer = GetComponentInChildren<Renderer>();
        }

        // 레이저 주기를 활성 상태에서 시작합니다.
        private void OnEnable()
        {
            SetActiveState(true);
        }

        // 활성·비활성 시간을 반복하며 레이저 상태를 전환합니다.
        private void Update()
        {
            if (GameSessionController.IsSimulationSuspended) return;
            timer -= Time.deltaTime;
            if (timer <= 0f)
                SetActiveState(!active);
        }

        // 레이저 안에 머무는 플레이어에게 대시 중이 아닐 때 반복 피해를 줍니다.
        private void OnTriggerStay(Collider other)
        {
            if (GameSessionController.IsSimulationSuspended || !active || Time.time < nextDamageTime || other == null)
                return;

            PlayerDroneController player = other.GetComponentInParent<PlayerDroneController>();
            if (player == null || (player.Dash != null && player.Dash.IsDashing))
                return;

            DamageReceiver receiver = player.GetComponent<DamageReceiver>();
            if (receiver != null && receiver.TakeDamage(damage, gameObject))
                nextDamageTime = Time.time + repeatDamageDelay;
        }

        // Collider와 Renderer를 함께 전환하고 다음 주기 시간을 설정합니다.
        public void SetActiveState(bool shouldBeActive)
        {
            active = shouldBeActive;
            timer = active ? activeDuration : inactiveDuration;
            if (damageTrigger != null)
                damageTrigger.enabled = active;
            if (gridRenderer != null)
                gridRenderer.enabled = active;
        }
    }
}
