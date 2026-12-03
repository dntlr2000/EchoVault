using System;
using System.Collections.Generic;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    public readonly struct MissionEscapeSnapshot
    {
        public readonly bool Prepared, Active, RouteValid;
        public readonly float TotalSeconds, RemainingSeconds, RouteDistanceMeters;
        public readonly EscapeUrgency Urgency;

        // 동일 프레임의 탈출 정보를 UI·Backend·검증기에 읽기 전용 값으로 전달합니다.
        public MissionEscapeSnapshot(bool prepared, bool active, bool routeValid, float total, float remaining, float distance)
        {
            Prepared = prepared; Active = active; RouteValid = routeValid;
            TotalSeconds = total; RemainingSeconds = remaining; RouteDistanceMeters = distance;
            Urgency = EscapeCountdown.GetUrgency(remaining, total, active);
        }
    }

    [DisallowMultipleComponent]
    public sealed class MissionEscapeController : MonoBehaviour
    {
        private readonly EscapeCountdown clock = new EscapeCountdown();
        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly HashSet<Vector2Int> blocked = new HashSet<Vector2Int>();
        private readonly Dictionary<Vector2Int, VaultDoor> gates = new Dictionary<Vector2Int, VaultDoor>();
        private MissionDirector mission;
        private PlayerDroneController player;
        private Transform stageRoot;
        private EscapeRouteService routes;
        private float nextRouteCheck;
        private Vector2Int previousCell;
        private bool routeDirty = true;
        private EscapeUrgency previousUrgency;
        private int lastBeepSecond = -1;
        private float nextPressurePulse;

        public bool IsPrepared => routes != null && stageRoot != null;
        public bool IsActive => IsPrepared && clock.IsRunning && mission != null && !mission.HasFailed && mission.Phase == MissionPhase.AlarmEscape;
        public bool HasValidRoute => points.Count > 0;
        public float BaselineDistanceMeters => routes != null ? routes.BaselineDistanceMeters : 0f;
        public int RouteRevision { get; private set; }
        public IReadOnlyList<Vector3> RouteWorldPoints => points;
        public MissionEscapeSnapshot Snapshot => new MissionEscapeSnapshot(IsPrepared, IsActive, HasValidRoute,
            clock.TotalSeconds, IsPrepared ? clock.Remaining(Time.timeAsDouble) : 0f, MeasureRemainingRoute());

        // 미션과 동일한 수명에 연결하고 단계·실패 사건을 구독합니다.
        private void Awake()
        {
            mission = GetComponent<MissionDirector>();
            if (mission == null) mission = FindAnyObjectByType<MissionDirector>();
            if (mission == null) throw new InvalidOperationException("M9 requires a MissionDirector.");
            mission.RegisterEscapeController(this);
            mission.PhaseChanged += OnPhaseChanged;
            mission.MissionFailed += OnMissionFailed;
        }

        // Scene 종료 시 구독과 미션의 오래된 탈출 참조를 해제합니다.
        private void OnDestroy()
        {
            if (mission == null) return;
            mission.PhaseChanged -= OnPhaseChanged;
            mission.MissionFailed -= OnMissionFailed;
            mission.RegisterEscapeController(null);
        }

        // Stage 준비 게이트 안에서 필수 경로·문 바인딩·이동 속도를 검증하고 시간 예산을 고정합니다.
        public void Prepare(DungeonStageInstance stage, PlayerDroneController drone)
        {
            ClearStage();
            if (stage == null || stage.Root == null || drone == null)
                throw new ArgumentException("M9 requires a loaded Stage and player.");
            var preparedRoutes = new EscapeRouteService(stage.Blueprint);
            foreach (DungeonSpawnIdentity identity in stage.Root.GetComponentsInChildren<DungeonSpawnIdentity>(true))
            {
                if (!preparedRoutes.GateCells.TryGetValue(identity.SpawnId, out Vector2Int cell)) continue;
                VaultDoor door = identity.GetComponent<VaultDoor>();
                if (door == null || !door.IsEmergencyGate) throw new InvalidOperationException("M9 emergency gate binding is incomplete.");
                gates.Add(cell, door);
            }
            if (gates.Count != preparedRoutes.GateCells.Count) throw new InvalidOperationException("M9 emergency gate identities are missing.");
            clock.Reset(EscapeCountdown.CalculateDuration(preparedRoutes.BaselineDistanceMeters, drone.BaseMoveSpeed));
            routes = preparedRoutes;
            stageRoot = stage.Root.transform;
            player = drone;
        }

        // Stage 교체 전에 오래된 경로와 타이머의 권한을 즉시 폐기합니다.
        public void ClearStage()
        {
            clock.Stop(Time.timeAsDouble);
            routes = null; stageRoot = null; player = null;
            cells.Clear(); points.Clear(); gates.Clear(); blocked.Clear();
            routeDirty = true; nextRouteCheck = 0f; previousUrgency = EscapeUrgency.None; lastBeepSecond = -1; nextPressurePulse = 0f;
            RouteRevision++;
        }

        // 준비 전 제품 코어 획득은 거부하되 Blueprint 없는 M1 장면은 기존 흐름을 유지합니다.
        public bool CanAcquireCore()
        {
            return IsPrepared || FindAnyObjectByType<DungeonStageBootstrap>() == null;
        }

        // 추출 순간에도 같은 마감 시계를 확인해 Update 순서와 무관하게 0초 실패를 우선합니다.
        public bool CanExtractNow()
        {
            if (!IsPrepared) return FindAnyObjectByType<DungeonStageBootstrap>() == null;
            if (!IsActive) return false;
            if (clock.Remaining(Time.timeAsDouble) > 0f) return true;
            Expire();
            return false;
        }

        // 코어 회수·최종 선택·초기화에 맞춰 타이머와 경로 표시를 전환합니다.
        private void OnPhaseChanged(MissionPhase phase)
        {
            if (!IsPrepared) return;
            if (phase == MissionPhase.Briefing)
            {
                clock.Reset(clock.TotalSeconds);
                points.Clear(); cells.Clear(); routeDirty = true; nextRouteCheck = 0f;
                previousUrgency = EscapeUrgency.None; lastBeepSecond = -1; nextPressurePulse = 0f; RouteRevision++;
            }
            else if (phase == MissionPhase.AlarmEscape && clock.Start(Time.timeAsDouble))
            {
                routeDirty = true; nextRouteCheck = 0f;
                RefreshRoute();
            }
            else if (phase == MissionPhase.FinalChoice || phase == MissionPhase.Completed) clock.Stop(Time.timeAsDouble);
        }

        // 사망과 시간 초과 모두 그 순간의 시계를 멈춰 결과 화면에 보존합니다.
        private void OnMissionFailed()
        {
            clock.Stop(Time.timeAsDouble);
        }

        // 통신 중에도 진행하고 시뮬레이션 정지 시 타이머·경보·경로 갱신을 함께 멈춥니다.
        private void Update()
        {
            if (!IsActive || GameSessionController.IsSimulationSuspended) return;
            float remaining = clock.Remaining(Time.timeAsDouble);
            if (remaining <= 0f) { Expire(); return; }
            RefreshRoute();
            EscapeUrgency urgency = EscapeCountdown.GetUrgency(remaining, clock.TotalSeconds, true);
            if (urgency != previousUrgency)
            {
                previousUrgency = urgency;
                nextPressurePulse = Time.time + (urgency == EscapeUrgency.Critical ? 2f : 4f);
                if (urgency != EscapeUrgency.Alarm)
                    MissionFeedback.Emit(MissionCue.EscapeWarning, player.transform.position, strength: (float)urgency);
            }
            int second = Mathf.CeilToInt(remaining);
            if (second <= 10 && second != lastBeepSecond)
            {
                lastBeepSecond = second;
                MissionFeedback.Emit(MissionCue.EscapeTick, player.transform.position);
            }
            else if (second > 10 && urgency >= EscapeUrgency.Warning && Time.time >= nextPressurePulse)
            {
                nextPressurePulse = Time.time + (urgency == EscapeUrgency.Critical ? 2f : 4f);
                MissionFeedback.Emit(MissionCue.EscapeTick, player.transform.position, strength: 0.4f);
            }
        }

        // 최대 4Hz로 셀·완전 개방 상태가 바뀐 경우에만 경로를 다시 계산합니다.
        private void RefreshRoute()
        {
            if (!IsPrepared || player == null || Time.time < nextRouteCheck) return;
            nextRouteCheck = Time.time + 0.25f;
            foreach (KeyValuePair<Vector2Int, VaultDoor> gate in gates)
            {
                bool closed = gate.Value == null || !gate.Value.IsFullyOpen;
                if (closed ? blocked.Add(gate.Key) : blocked.Remove(gate.Key)) routeDirty = true;
            }
            bool onFloor = routes.TryLocalToCell(stageRoot.InverseTransformPoint(player.transform.position), out Vector2Int cell);
            if (!routeDirty && onFloor && previousCell == cell) return;
            routeDirty = !onFloor; previousCell = cell; points.Clear();
            if (onFloor && routes.TryFindPath(cell, blocked, cells))
                foreach (Vector2Int point in cells) points.Add(stageRoot.TransformPoint(routes.CellToLocal(point) + Vector3.up * 0.12f));
            RouteRevision++;
        }

        // 셀 경로와 현재 셀 중심까지의 거리를 합쳐 직선 거리와 구별되는 복귀 거리를 제공합니다.
        private float MeasureRemainingRoute()
        {
            if (!HasValidRoute || player == null) return 0f;
            Vector3 offset = player.transform.position - points[0]; offset.y = 0f;
            return offset.magnitude + Mathf.Max(0, points.Count - 1) * routes.CellSize;
        }

        // 기체 체력은 보존하고 시간 초과 실패와 실패 연출을 정확히 한 번 발행합니다.
        private void Expire()
        {
            if (mission.FailMission(MissionFailureReason.EscapeTimeout))
                MissionFeedback.Emit(MissionCue.Failure, player != null ? player.transform.position : Vector3.zero);
        }
    }
}
