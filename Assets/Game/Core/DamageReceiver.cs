using System;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class DamageReceiver : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField] private bool playerControlled;
        [SerializeField] private bool destroyOnDeath = true;
        [SerializeField, Min(0f)] private float hitInvulnerability = 0.08f;

        private float currentHealth;
        private float nextDamageTime;
        private bool dead;

        public float CurrentHealth { get { return currentHealth; } }
        public float MaxHealth { get { return maxHealth; } }
        public float NormalizedHealth { get { return maxHealth > 0f ? currentHealth / maxHealth : 0f; } }
        public bool IsAlive { get { return !dead && currentHealth > 0f; } }
        public bool IsPlayerControlled { get { return playerControlled; } }

        public event Action<float, float> Damaged;
        public event Action<DamageReceiver> Died;

        // 새 인스턴스의 체력을 최대치로 초기화합니다.
        private void Awake()
        {
            ResetHealth();
        }

        // 활성화 시 재사용되는 대상의 체력을 초기 상태로 복구합니다.
        private void OnEnable()
        {
            ResetHealth();
        }

        // 유효한 피해를 적용하고 체력이 소진되면 사망 처리를 수행합니다.
        public bool TakeDamage(float amount, GameObject source)
        {
            if (GameSessionController.IsSimulationSuspended || !IsAlive || amount <= 0f || Time.time < nextDamageTime)
                return false;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            nextDamageTime = Time.time + hitInvulnerability;
            Damaged?.Invoke(currentHealth, maxHealth);
            if (playerControlled) MissionFeedback.Emit(MissionCue.PlayerHit, transform.position);
            if (currentHealth <= 0f)
                Die();

            return true;
        }

        // 살아 있는 대상의 체력을 최대치 이내에서 회복합니다.
        public bool Heal(float amount)
        {
            if (GameSessionController.IsSimulationSuspended || !IsAlive || amount <= 0f || currentHealth >= maxHealth)
                return false;

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            Damaged?.Invoke(currentHealth, maxHealth);
            if (playerControlled) MissionFeedback.Emit(MissionCue.Repair, transform.position);
            return true;
        }

        // 체력, 사망 여부와 피격 지연을 초기값으로 되돌립니다.
        public void ResetHealth()
        {
            currentHealth = Mathf.Max(1f, maxHealth);
            nextDamageTime = 0f;
            dead = false;
        }

        // Prefab 제작 도구가 체력과 사망 방식을 지정하게 합니다.
        public void Configure(float health, bool isPlayer, bool shouldDestroyOnDeath)
        {
            maxHealth = Mathf.Max(1f, health);
            playerControlled = isPlayer;
            destroyOnDeath = shouldDestroyOnDeath;
            ResetHealth();
        }

        // 사망 이벤트를 한 번 발행하고 플레이어 실패 또는 오브젝트 제거를 처리합니다.
        private void Die()
        {
            if (dead)
                return;

            dead = true;
            Died?.Invoke(this);
            if (playerControlled)
            {
                GameFlowController flow = FindAnyObjectByType<GameFlowController>();
                flow?.HandlePlayerFailed();
                return;
            }

            if (destroyOnDeath)
                Destroy(gameObject);
            else
                gameObject.SetActive(false);
        }
    }
}
