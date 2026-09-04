using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AiCharacterKit.Core;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class NoraRevealNearestRelayHandler : NoraActionHandlerBase
    {
        [SerializeField, Min(1)] private int maxUsesPerMission = 3;
        [SerializeField, Min(1f)] private float maxTargetDistance = 120f;
        [SerializeField, Min(0.1f)] private float revealDuration = 8f;

        public override string ActionId { get { return NoraActionIds.RevealNearestRelay; } }
        public string LastRevealedRelayId { get; private set; }
        public int RemainingUses { get { return Mathf.Max(0, maxUsesPerMission - ExecutionCount); } }

        // 미완료 중계기, 임무 단계, 거리와 사용 횟수를 게임 상태에서 최종 검증합니다.
        public override bool CanExecute(
            NpcActionContext context,
            out string rejectionReason)
        {
            if (!base.CanExecute(context, out rejectionReason))
                return false;

            ResolveReferences();
            if (missionDirector == null || bootstrap == null || player == null || !bootstrap.IsReady)
            {
                rejectionReason = "대표 임무 또는 플레이어가 아직 준비되지 않았습니다.";
                return false;
            }
            if (missionDirector.HasFailed || missionDirector.Phase != MissionPhase.ActivatingRelays)
            {
                rejectionReason = "중계기 복구 단계에서만 다음 목표를 표시할 수 있습니다.";
                return false;
            }
            if (ExecutionCount >= maxUsesPerMission)
            {
                rejectionReason = "이번 임무의 중계기 표시 횟수를 모두 사용했습니다.";
                return false;
            }
            if (!TryFindNearestPendingRelay(out _, out _, out float distance))
            {
                rejectionReason = "표시할 미완료 중계기가 없습니다.";
                return false;
            }
            if (distance > maxTargetDistance)
            {
                rejectionReason = "현재 위치에서 유효한 중계기 신호를 찾을 수 없습니다.";
                return false;
            }

            rejectionReason = string.Empty;
            return true;
        }

        // 가장 가까운 유효 중계기를 지정 시간 동안 강조하고 실행 횟수를 기록합니다.
        public override Task ExecuteAsync(
            NpcActionContext context,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!CanExecute(context, out string rejectionReason) ||
                !TryFindNearestPendingRelay(out RelayGimmick relay, out ScanTarget scanTarget, out _))
            {
                throw new InvalidOperationException(rejectionReason);
            }

            scanTarget.Reveal(revealDuration);
            LastRevealedRelayId = relay.RelayId;
            RecordExecution();
            return Task.CompletedTask;
        }

        // 현재 플레이어에서 가장 가까운 미완료 Relay Stable spawn과 강조 대상을 찾습니다.
        private bool TryFindNearestPendingRelay(
            out RelayGimmick nearestRelay,
            out ScanTarget nearestScanTarget,
            out float nearestDistance)
        {
            nearestRelay = null;
            nearestScanTarget = null;
            nearestDistance = float.PositiveInfinity;
            if (bootstrap == null || bootstrap.ContentBinder == null || player == null)
                return false;

            IReadOnlyList<DungeonSpawnIdentity> identities =
                bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey);
            for (int i = 0; i < identities.Count; i++)
            {
                DungeonSpawnIdentity identity = identities[i];
                RelayGimmick relay = identity != null ? identity.GetComponent<RelayGimmick>() : null;
                ScanTarget scanTarget = identity != null ? identity.GetComponent<ScanTarget>() : null;
                if (relay == null || scanTarget == null || relay.IsActivated)
                    continue;

                float distance = Vector3.Distance(player.transform.position, identity.transform.position);
                if (distance >= nearestDistance)
                    continue;

                nearestRelay = relay;
                nearestScanTarget = scanTarget;
                nearestDistance = distance;
            }

            return nearestRelay != null && nearestScanTarget != null;
        }
    }
}
