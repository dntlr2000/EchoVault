using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class DungeonSpawnLifecycle : MonoBehaviour
    {
        private RogueDungeonGenerator generator;
        private DungeonSpawnIdentity identity;
        private DamageReceiver damageReceiver;
        private bool subscribed;
        private bool recorded;

        public bool HasRecordedRemoval { get { return recorded; } }

        // Stable spawn, Generator와 사망 대상을 연결해 제거 기록을 준비합니다.
        public void Configure(
            RogueDungeonGenerator stageGenerator,
            DungeonSpawnIdentity spawnIdentity,
            DamageReceiver receiver)
        {
            Unsubscribe();
            generator = stageGenerator;
            identity = spawnIdentity;
            damageReceiver = receiver;
            recorded = false;
            Subscribe();
        }

        // 재활성화된 대상의 사망 이벤트를 다시 구독합니다.
        private void OnEnable()
        {
            Subscribe();
        }

        // 대상 비활성화 전에 사망 이벤트 구독을 해제합니다.
        private void OnDisable()
        {
            Unsubscribe();
        }

        // 유효한 DamageReceiver를 정확히 한 번 구독합니다.
        private void Subscribe()
        {
            if (subscribed || damageReceiver == null)
                return;
            damageReceiver.Died += HandleDied;
            subscribed = true;
        }

        // 현재 DamageReceiver에서 중복 없이 구독을 제거합니다.
        private void Unsubscribe()
        {
            if (!subscribed || damageReceiver == null)
                return;
            damageReceiver.Died -= HandleDied;
            subscribed = false;
        }

        // Enemy 또는 Destructible 제거를 Stable ID로 Core RunState에 한 번 기록합니다.
        private void HandleDied(DamageReceiver receiver)
        {
            if (recorded)
                return;
            recorded = true;
            if (generator == null || identity == null || !generator.RecordSpawnRemoved(identity))
            {
                Debug.LogError(
                    "[M2-BIND] Stable spawn removal could not be recorded: " +
                    (identity != null ? identity.SpawnId : "<missing>"),
                    this);
            }
        }
    }
}
