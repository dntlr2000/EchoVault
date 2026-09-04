using System;
using System.Threading;
using System.Threading.Tasks;
using AiCharacterKit.Core;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class NoraEmergencyRepairHandler : NoraActionHandlerBase
    {
        [SerializeField, Min(1f)] private float repairAmount = 35f;

        private DamageReceiver playerHealth;

        public override string ActionId { get { return NoraActionIds.EmergencyRepair; } }
        public float LastRecoveredHealth { get; private set; }
        public int RemainingUses { get { return Mathf.Max(0, 1 - ExecutionCount); } }

        // 진행 중인 임무, 생존·손상 상태와 임무당 1회 제한을 최종 검증합니다.
        public override bool CanExecute(
            NpcActionContext context,
            out string rejectionReason)
        {
            if (!base.CanExecute(context, out rejectionReason))
                return false;

            ResolveReferences();
            ResolvePlayerHealth();
            if (missionDirector == null || player == null || playerHealth == null)
            {
                rejectionReason = "플레이어 수리 대상을 찾지 못했습니다.";
                return false;
            }
            if (missionDirector.HasFailed ||
                missionDirector.Phase < MissionPhase.ActivatingRelays ||
                missionDirector.Phase > MissionPhase.AlarmEscape)
            {
                rejectionReason = "진행 중인 침투 또는 탈출 단계에서만 긴급 수리를 사용할 수 있습니다.";
                return false;
            }
            if (ExecutionCount >= 1)
            {
                rejectionReason = "이번 임무의 긴급 수리를 이미 사용했습니다.";
                return false;
            }
            if (!playerHealth.IsAlive)
            {
                rejectionReason = "파괴된 드론에는 긴급 수리를 적용할 수 없습니다.";
                return false;
            }
            if (playerHealth.CurrentHealth >= playerHealth.MaxHealth - 0.01f)
            {
                rejectionReason = "현재 기체는 수리가 필요하지 않습니다.";
                return false;
            }

            rejectionReason = string.Empty;
            return true;
        }

        // 재검증된 플레이어 기체를 일부 회복하고 실제 회복량과 사용 횟수를 기록합니다.
        public override Task ExecuteAsync(
            NpcActionContext context,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!CanExecute(context, out string rejectionReason))
                throw new InvalidOperationException(rejectionReason);

            float before = playerHealth.CurrentHealth;
            if (!playerHealth.Heal(repairAmount))
                throw new InvalidOperationException("플레이어 긴급 수리 요청이 거부되었습니다.");

            LastRecoveredHealth = playerHealth.CurrentHealth - before;
            RecordExecution();
            return Task.CompletedTask;
        }

        // 현재 플레이어의 DamageReceiver를 지연 로드와 장면 재배치에 맞춰 찾습니다.
        private void ResolvePlayerHealth()
        {
            if (playerHealth == null && player != null)
                playerHealth = player.GetComponent<DamageReceiver>();
        }
    }
}
