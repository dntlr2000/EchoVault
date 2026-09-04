using System;
using System.Threading;
using System.Threading.Tasks;
using AiCharacterKit.Core;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class NoraOpenEmergencyGateHandler : NoraActionHandlerBase
    {
        [SerializeField, Min(0.5f)] private float maxGateDistance = 8f;

        public override string ActionId { get { return NoraActionIds.OpenEmergencyGate; } }
        public string LastOpenedGateStableId { get; private set; }
        public int RemainingUses { get { return Mathf.Max(0, 1 - ExecutionCount); } }

        // 경보 탈출, 정확한 Stable ID, 잠금 상태, 거리와 임무당 1회 제한을 검증합니다.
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
            if (missionDirector.HasFailed || missionDirector.Phase != MissionPhase.AlarmEscape)
            {
                rejectionReason = "비상문 우회는 코어 회수 후 경보 탈출 중에만 허용됩니다.";
                return false;
            }
            if (ExecutionCount >= 1)
            {
                rejectionReason = "이번 임무의 비상문 우회 권한을 이미 사용했습니다.";
                return false;
            }
            if (!TryGetEmergencyGate(out DungeonSpawnIdentity identity, out VaultDoor gate))
            {
                rejectionReason = "계약된 비상문 Stable ID를 찾지 못했습니다.";
                return false;
            }
            if (!gate.IsEmergencyGate || gate.IsOpen)
            {
                rejectionReason = "대상 비상문은 이미 열렸거나 우회 대상이 아닙니다.";
                return false;
            }
            if (Vector3.Distance(player.transform.position, identity.transform.position) > maxGateDistance)
            {
                rejectionReason = "비상문 가까이 이동해야 우회 회로에 연결할 수 있습니다.";
                return false;
            }

            rejectionReason = string.Empty;
            return true;
        }

        // 재검증된 비상문에 우회 개방을 한 번 적용하고 Stable ID를 기록합니다.
        public override Task ExecuteAsync(
            NpcActionContext context,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!CanExecute(context, out string rejectionReason) ||
                !TryGetEmergencyGate(out DungeonSpawnIdentity identity, out VaultDoor gate))
            {
                throw new InvalidOperationException(rejectionReason);
            }
            if (!gate.TryOpenEmergencyBypass())
                throw new InvalidOperationException("비상문 우회 개방 요청이 거부되었습니다.");

            LastOpenedGateStableId = identity.SpawnId;
            RecordExecution();
            return Task.CompletedTask;
        }

        // 대표 고정 ID 또는 Remix 동적 Content Key에서 플레이어와 가장 가까운 실제 비상문을 찾습니다.
        private bool TryGetEmergencyGate(
            out DungeonSpawnIdentity identity,
            out VaultDoor gate)
        {
            identity = null;
            if (bootstrap != null && bootstrap.ContentBinder != null)
            {
                if (!bootstrap.IsRemixRun)
                    identity = bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.EmergencyGateStableId);
                else
                {
                    System.Collections.Generic.IReadOnlyList<DungeonSpawnIdentity> candidates =
                        bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.EmergencyGateKey);
                    float nearestDistance = float.PositiveInfinity;
                    for (int index = 0; index < candidates.Count; index++)
                    {
                        DungeonSpawnIdentity candidate = candidates[index];
                        if (candidate == null)
                            continue;
                        float distance = player != null
                            ? (candidate.transform.position - player.transform.position).sqrMagnitude
                            : 0f;
                        if (distance >= nearestDistance)
                            continue;
                        nearestDistance = distance;
                        identity = candidate;
                    }
                }
            }
            gate = identity != null ? identity.GetComponent<VaultDoor>() : null;
            return identity != null && gate != null;
        }
    }
}
