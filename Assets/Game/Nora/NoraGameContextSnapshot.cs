using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    [Serializable]
    public sealed class NoraGameContextSnapshot
    {
        public int schema = 1;
        public string snapshotId = string.Empty;
        public float health;
        public float maxHealth;
        public bool alive;
        public int weaponHeatPercent;
        public bool weaponOverheated;
        public bool weaponReady;
        public bool dashReady;
        public bool scanReady;
        public string missionPhase = string.Empty;
        public bool missionFailed;
        public int relaysRestored;
        public int relaysRequired;
        public string nextObjective = string.Empty;
        public string nextObjectiveStableId = string.Empty;
        public bool hasNextObjective;
        public float nextObjectiveDistanceMeters;
        public bool emergencyGateExists;
        public bool emergencyGateOpen;
        public float emergencyGateDistanceMeters;
        public bool coreExists;
        public bool coreAcquired;
        public string runKind = string.Empty;
        public int difficultyTier;
        public int runSeed;
        public string finalBlueprintHash = string.Empty;
        public bool voiceInputEnabled;
        public bool voiceOutputEnabled;

        // 현재 장면의 권한 소유 컴포넌트에서 한 사용자 턴에 사용할 상태 스냅샷을 수집합니다.
        public static NoraGameContextSnapshot Capture(
            MissionDirector mission,
            PlayerDroneController player,
            DungeonStageBootstrap bootstrap)
        {
            var snapshot = new NoraGameContextSnapshot();
            CapturePlayerState(snapshot, player);
            CaptureMissionState(snapshot, mission, player);
            CaptureWorldState(snapshot, player);
            CaptureRunState(snapshot, bootstrap);
            snapshot.snapshotId = ComputeSnapshotId(snapshot);
            return snapshot;
        }

        // 신뢰 컨텍스트 JSON의 snapshotId가 현재 주요 게임 상태와 같은지 확인합니다.
        public static bool MatchesCurrentState(
            string trustedContextJson,
            MissionDirector mission,
            PlayerDroneController player,
            DungeonStageBootstrap bootstrap)
        {
            if (!TryReadSnapshotId(trustedContextJson, out string expectedId))
                return true;

            NoraGameContextSnapshot current = Capture(mission, player, bootstrap);
            return string.Equals(expectedId, current.snapshotId, StringComparison.Ordinal);
        }

        // 프로파일이 만든 신뢰 컨텍스트 외피에서 상태 식별자만 안전하게 읽습니다.
        public static bool TryReadSnapshotId(string trustedContextJson, out string snapshotId)
        {
            snapshotId = string.Empty;
            if (string.IsNullOrWhiteSpace(trustedContextJson))
                return false;

            try
            {
                NoraTrustedGameContextEnvelope envelope =
                    JsonUtility.FromJson<NoraTrustedGameContextEnvelope>(trustedContextJson);
                snapshotId = envelope != null && envelope.state != null
                    ? envelope.state.snapshotId
                    : string.Empty;
                return !string.IsNullOrWhiteSpace(snapshotId);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        // 드론 체력, 무기 열과 대시·스캔 준비 상태를 읽습니다.
        private static void CapturePlayerState(
            NoraGameContextSnapshot snapshot,
            PlayerDroneController player)
        {
            DamageReceiver health = player != null ? player.GetComponent<DamageReceiver>() : null;
            snapshot.health = health != null ? RoundOneDecimal(health.CurrentHealth) : 0f;
            snapshot.maxHealth = health != null ? RoundOneDecimal(health.MaxHealth) : 0f;
            snapshot.alive = health != null && health.IsAlive;

            DronePulseWeapon weapon = player != null ? player.Weapon : null;
            snapshot.weaponHeatPercent = weapon != null
                ? Mathf.RoundToInt(weapon.HeatNormalized * 100f)
                : 0;
            snapshot.weaponOverheated = weapon != null && weapon.IsOverheated;
            snapshot.weaponReady = weapon != null && weapon.CanFire;
            snapshot.dashReady = player != null && player.Dash != null && player.Dash.IsReady;
            snapshot.scanReady = player != null && player.Scanner != null && player.Scanner.IsReady;
        }

        // 미션 단계와 중계기 진행도에서 다음 필수 목표와 실제 거리를 계산합니다.
        private static void CaptureMissionState(
            NoraGameContextSnapshot snapshot,
            MissionDirector mission,
            PlayerDroneController player)
        {
            snapshot.missionPhase = mission != null ? mission.Phase.ToString() : "Unavailable";
            snapshot.missionFailed = mission != null && mission.HasFailed;
            snapshot.relaysRestored = mission != null ? mission.ActivatedRelayCount : 0;
            snapshot.relaysRequired = mission != null ? mission.RequiredRelayCount : 0;
            if (mission == null)
            {
                snapshot.nextObjective = "게임 상태 연결 대기";
                return;
            }

            if (mission.HasFailed)
            {
                snapshot.nextObjective = "재시작";
                return;
            }

            switch (mission.Phase)
            {
                case MissionPhase.Briefing:
                case MissionPhase.ActivatingRelays:
                    snapshot.nextObjective = string.Format(
                        CultureInfo.InvariantCulture,
                        "전력 중계기 복구 ({0}/{1})",
                        snapshot.relaysRestored,
                        snapshot.relaysRequired);
                    AssignNearestPendingRelay(snapshot, player);
                    break;
                case MissionPhase.VaultUnlocked:
                    snapshot.nextObjective = "금고의 에코 코어 회수";
                    AssignObjective(snapshot, UnityEngine.Object.FindAnyObjectByType<VaultCoreObjective>(), player);
                    break;
                case MissionPhase.CoreAcquired:
                    snapshot.nextObjective = "경보 탈출 준비";
                    break;
                case MissionPhase.AlarmEscape:
                    snapshot.nextObjective = "입구 추출 지점으로 복귀";
                    AssignObjective(snapshot, UnityEngine.Object.FindAnyObjectByType<ExtractionZone>(), player);
                    break;
                case MissionPhase.FinalChoice:
                    snapshot.nextObjective = "코어 전송 또는 폐기 선택";
                    break;
                case MissionPhase.Completed:
                    snapshot.nextObjective = "임무 완료";
                    break;
            }
        }

        // 남아 있는 중계기 중 플레이어와 가장 가까운 목표를 선택합니다.
        private static void AssignNearestPendingRelay(
            NoraGameContextSnapshot snapshot,
            PlayerDroneController player)
        {
            RelayGimmick[] relays = UnityEngine.Object.FindObjectsByType<RelayGimmick>();
            RelayGimmick nearest = null;
            float nearestDistance = float.PositiveInfinity;
            for (int index = 0; index < relays.Length; index++)
            {
                RelayGimmick candidate = relays[index];
                if (candidate == null || candidate.IsActivated)
                    continue;
                float distance = player != null
                    ? Vector3.Distance(player.transform.position, candidate.transform.position)
                    : 0f;
                if (nearest != null && distance >= nearestDistance)
                    continue;
                nearest = candidate;
                nearestDistance = distance;
            }

            AssignObjective(snapshot, nearest, player);
        }

        // 선택된 목표의 Stable ID, 존재 여부와 플레이어 기준 거리를 기록합니다.
        private static void AssignObjective(
            NoraGameContextSnapshot snapshot,
            Component objective,
            PlayerDroneController player)
        {
            if (objective == null)
                return;
            snapshot.hasNextObjective = true;
            DungeonSpawnIdentity identity = objective.GetComponent<DungeonSpawnIdentity>();
            snapshot.nextObjectiveStableId = identity != null ? identity.SpawnId : objective.name;
            snapshot.nextObjectiveDistanceMeters = player != null
                ? RoundOneDecimal(Vector3.Distance(player.transform.position, objective.transform.position))
                : 0f;
        }

        // 코어 회수와 가장 가까운 비상문의 존재·개방·거리 상태를 읽습니다.
        private static void CaptureWorldState(
            NoraGameContextSnapshot snapshot,
            PlayerDroneController player)
        {
            VaultCoreObjective core = UnityEngine.Object.FindAnyObjectByType<VaultCoreObjective>();
            snapshot.coreExists = core != null;
            snapshot.coreAcquired = core != null && core.IsAcquired;

            VaultDoor[] doors = UnityEngine.Object.FindObjectsByType<VaultDoor>();
            VaultDoor nearestGate = null;
            float nearestDistance = float.PositiveInfinity;
            for (int index = 0; index < doors.Length; index++)
            {
                VaultDoor candidate = doors[index];
                if (candidate == null || !candidate.IsEmergencyGate)
                    continue;
                float distance = player != null
                    ? Vector3.Distance(player.transform.position, candidate.transform.position)
                    : 0f;
                if (nearestGate != null && distance >= nearestDistance)
                    continue;
                nearestGate = candidate;
                nearestDistance = distance;
            }

            snapshot.emergencyGateExists = nearestGate != null;
            snapshot.emergencyGateOpen = nearestGate != null && nearestGate.IsOpen;
            snapshot.emergencyGateDistanceMeters = nearestGate != null && player != null
                ? RoundOneDecimal(nearestDistance)
                : 0f;
        }

        // 대표/Remix 종류와 재현에 필요한 Tier, Seed와 최종 Blueprint hash를 기록합니다.
        private static void CaptureRunState(
            NoraGameContextSnapshot snapshot,
            DungeonStageBootstrap bootstrap)
        {
            bool remix = bootstrap != null && bootstrap.IsRemixRun;
            EchoVaultRunDescriptor descriptor = bootstrap != null
                ? bootstrap.ActiveRunDescriptor
                : null;
            snapshot.runKind = remix ? "Remix" : "Representative";
            snapshot.difficultyTier = remix && descriptor != null ? descriptor.tier : 0;
            snapshot.runSeed = remix && descriptor != null ? descriptor.seed : EchoVaultStageContract.Seed;
            snapshot.finalBlueprintHash = remix && descriptor != null
                ? descriptor.finalBlueprintHash
                : EchoVaultStageContract.FinalBlueprintHash;
        }

        // 연속 이동 거리처럼 빠르게 변하는 값은 제외하고 권한에 영향을 주는 상태를 SHA-256 식별자로 만듭니다.
        private static string ComputeSnapshotId(NoraGameContextSnapshot snapshot)
        {
            var source = new StringBuilder(256);
            source.Append(snapshot.alive).Append('|')
                .Append(Mathf.RoundToInt(snapshot.health)).Append('|')
                .Append(Mathf.RoundToInt(snapshot.maxHealth)).Append('|')
                .Append(snapshot.weaponOverheated).Append('|')
                .Append(snapshot.weaponReady).Append('|')
                .Append(snapshot.dashReady).Append('|')
                .Append(snapshot.scanReady).Append('|')
                .Append(snapshot.missionPhase).Append('|')
                .Append(snapshot.missionFailed).Append('|')
                .Append(snapshot.relaysRestored).Append('|')
                .Append(snapshot.relaysRequired).Append('|')
                .Append(snapshot.nextObjectiveStableId).Append('|')
                .Append(snapshot.emergencyGateExists).Append('|')
                .Append(snapshot.emergencyGateOpen).Append('|')
                .Append(snapshot.coreExists).Append('|')
                .Append(snapshot.coreAcquired).Append('|')
                .Append(snapshot.runKind).Append('|')
                .Append(snapshot.difficultyTier).Append('|')
                .Append(snapshot.runSeed).Append('|')
                .Append(snapshot.finalBlueprintHash);
            using (SHA256 algorithm = SHA256.Create())
            {
                byte[] hash = algorithm.ComputeHash(Encoding.UTF8.GetBytes(source.ToString()));
                return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        // 표시와 JSON의 부동소수점 흔들림을 막기 위해 거리를 소수 첫째 자리로 고정합니다.
        private static float RoundOneDecimal(float value)
        {
            return Mathf.Round(value * 10f) / 10f;
        }
    }

    [Serializable]
    public sealed class NoraTrustedGameContextEnvelope
    {
        public int schema = 2;
        public string authority = "trusted_game_runtime";
        public NoraGameRulesSnapshot rules;
        public NoraGameContextSnapshot state;
        public NoraResponseGrounding responseGrounding;
    }

    [Serializable]
    public sealed class NoraGameRulesSnapshot
    {
        public string controls = string.Empty;
        public string combat = string.Empty;
        public string enemies = string.Empty;
        public string mission = string.Empty;
        public string exclusions = string.Empty;
        public string responsePolicy = string.Empty;
    }

    [Serializable]
    public sealed class NoraResponseGrounding
    {
        public string generationMode = "backend_ai";
        public string topic = "general";
        public string directive = string.Empty;
        public string[] requiredFacts = Array.Empty<string>();
        public string[] forbiddenClaims = Array.Empty<string>();
    }
}
