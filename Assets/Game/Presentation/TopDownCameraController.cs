using System;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class TopDownCameraController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 18f, -14f);
        [SerializeField, Min(0.01f)] private float positionSmoothTime = 0.12f;
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 0.5f, 2f);
        [SerializeField, Min(0.1f)] private float visibilityProbeHeight = 1.1f;
        [SerializeField, Min(0f)] private float wallClearance = 0.4f;
        [SerializeField, Min(0.1f)] private float occlusionTransitionSpeed = 8f;

        private Vector3 velocity;
        private Vector3 basePosition;
        private Vector3 effectiveOffset;
        private readonly RaycastHit[] obstructionHits = new RaycastHit[16];
        private DungeonStageBootstrap stageBootstrap;
        private DungeonBlueprint stageMetricsBlueprint;
        private float stageCellSize = 3f;
        private float stageWallHeight = 3.01f;
        private float occlusionBlend;
        private float trauma;

        public float FeedbackOffsetMagnitude { get; private set; }
        public Vector3 EffectiveOffset { get { return effectiveOffset; } }
        public bool IsBaseViewOccluded { get; private set; }
        public bool IsEffectiveViewOccluded { get; private set; }
        public float OcclusionBlend { get { return occlusionBlend; } }
        public const float MaximumFeedbackOffset = 0.32f;

        // 첫 프레임에 플레이어를 찾고 카메라를 즉시 배치합니다.
        private void Start()
        {
            ResolveTarget();
            ResolveStageGeometryMetrics();
            SnapToTarget();
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented += HandleFeedback;
        }

        // Scene 재시작 시 이전 카메라가 연출 신호를 계속 받지 않게 구독을 해제합니다.
        private void OnDestroy()
        {
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented -= HandleFeedback;
        }

        // 플레이어를 부드럽게 추적하고 일정한 탑다운 각도를 유지합니다.
        private void LateUpdate()
        {
            if (target == null)
                ResolveTarget();
            if (target == null)
                return;

            ResolveStageGeometryMetrics();
            Vector3 safeOffset = ClampViewOffsetForWallClearance(
                offset,
                stageCellSize,
                stageWallHeight,
                visibilityProbeHeight,
                wallClearance);
            IsBaseViewOccluded = HasWallBetween(target.position + safeOffset, GetVisibilityProbePosition());
            occlusionBlend = Mathf.MoveTowards(
                occlusionBlend,
                IsBaseViewOccluded ? 1f : 0f,
                Time.deltaTime * occlusionTransitionSpeed);
            effectiveOffset = Vector3.Lerp(safeOffset, CreateOverheadOffset(safeOffset), occlusionBlend);
            Vector3 desiredPosition = target.position + effectiveOffset;
            basePosition = Vector3.SmoothDamp(
                basePosition,
                desiredPosition,
                ref velocity,
                positionSmoothTime);
            trauma = Mathf.MoveTowards(trauma, 0f, Time.deltaTime * 1.8f);
            float amount = GameSessionController.Instance != null
                ? GameSessionController.Instance.Options.cameraFeedback : PresentationOptions.Default.cameraFeedback;
            Vector3 feedback = new Vector3(Mathf.Sin(Time.time * 32f) * 0.18f,
                0.2f, Mathf.Cos(Time.time * 27f) * 0.12f) * (trauma * trauma * amount);
            feedback = Vector3.ClampMagnitude(feedback, MaximumFeedbackOffset);
            FeedbackOffsetMagnitude = feedback.magnitude;
            transform.position = basePosition + feedback;
            transform.LookAt(target.position + lookOffset, Vector3.up);
            IsEffectiveViewOccluded = HasWallBetween(transform.position, GetVisibilityProbePosition());
        }

        // 셀 중앙에서 가장 가까운 벽의 상단보다 시선이 높아지도록 수평 카메라 거리를 제한합니다.
        public static Vector3 ClampViewOffsetForWallClearance(
            Vector3 desiredOffset,
            float cellSize,
            float wallHeight,
            float probeHeight,
            float clearance)
        {
            float safeCellSize = Mathf.Max(0.1f, cellSize);
            float safeWallHeight = Mathf.Max(0.1f, wallHeight);
            float safeProbeHeight = Mathf.Clamp(probeHeight, 0.05f, safeWallHeight - 0.05f);
            float verticalSpan = Mathf.Max(0.1f, desiredOffset.y - safeProbeHeight);
            float requiredRise = Mathf.Max(0.1f, safeWallHeight + Mathf.Max(0f, clearance) - safeProbeHeight);
            float maximumHorizontalDistance = safeCellSize * 0.5f * verticalSpan / requiredRise;
            Vector2 horizontal = new Vector2(desiredOffset.x, desiredOffset.z);
            if (horizontal.magnitude <= maximumHorizontalDistance)
                return desiredOffset;

            horizontal = horizontal.normalized * maximumHorizontalDistance;
            return new Vector3(horizontal.x, desiredOffset.y, horizontal.y);
        }

        // 주어진 수평 거리에서 카메라와 드론 시인성 기준점을 잇는 직선의 높이를 계산합니다.
        public static float CalculateSightlineHeight(
            Vector3 viewOffset,
            float probeHeight,
            float horizontalDistanceFromTarget)
        {
            float totalHorizontalDistance = new Vector2(viewOffset.x, viewOffset.z).magnitude;
            if (totalHorizontalDistance <= 0.0001f)
                return Mathf.Max(probeHeight, viewOffset.y);
            float progress = Mathf.Clamp01(horizontalDistanceFromTarget / totalHorizontalDistance);
            return Mathf.Lerp(probeHeight, viewOffset.y, progress);
        }

        // 가까운 주요 사건만 최대 32cm 이내의 짧은 피드백으로 변환합니다.
        private void HandleFeedback(MissionFeedbackEvent feedback)
        {
            if (target == null || Vector3.Distance(target.position, feedback.Position) > 18f) return;
            float impact = feedback.Cue == MissionCue.PlayerHit ? 0.8f :
                feedback.Cue == MissionCue.CoreAcquired ? 0.8f :
                feedback.Cue == MissionCue.RelayRestored ? 0.5f :
                feedback.Cue == MissionCue.PowerCellBurst ? 0.65f :
                feedback.Cue == MissionCue.Dash ? 0.4f : 0f;
            trauma = Mathf.Min(1f, Mathf.Max(trauma, impact));
        }

        // 장면의 플레이어 드론을 추적 대상으로 찾습니다.
        private void ResolveTarget()
        {
            PlayerDroneController player = FindAnyObjectByType<PlayerDroneController>();
            target = player != null ? player.transform : null;
        }

        // 고정 Baked와 런타임 생성 Stage 모두에서 실제 셀 크기와 벽 높이를 카메라 시야 계산에 사용합니다.
        private void ResolveStageGeometryMetrics()
        {
            if (stageBootstrap == null)
                stageBootstrap = FindAnyObjectByType<DungeonStageBootstrap>();
            DungeonBlueprint blueprint = stageBootstrap != null && stageBootstrap.CurrentStage != null
                ? stageBootstrap.CurrentStage.Blueprint
                : null;
            if (blueprint == null || blueprint.grid == null || ReferenceEquals(blueprint, stageMetricsBlueprint))
                return;

            stageMetricsBlueprint = blueprint;
            stageCellSize = Mathf.Max(0.1f, blueprint.grid.cellSize);
            stageWallHeight = Mathf.Max(0.1f, blueprint.grid.wallHeight);
        }

        // 드론의 상단 기준점과 기본 카메라 사이에 실제 Walls Collider가 있는지 할당 없이 검사합니다.
        private bool HasWallBetween(Vector3 cameraPosition, Vector3 probePosition)
        {
            Vector3 direction = probePosition - cameraPosition;
            float distance = direction.magnitude;
            if (distance <= 0.001f)
                return false;

            int hitCount = Physics.RaycastNonAlloc(
                cameraPosition,
                direction / distance,
                obstructionHits,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int index = 0; index < hitCount; index++)
            {
                Collider candidate = obstructionHits[index].collider;
                if (candidate != null && IsWallTransform(candidate.transform))
                    return true;
            }
            return false;
        }

        // LevelMaker의 합성 Walls와 회색 상자 Wall 계층을 이름 계약으로 함께 식별합니다.
        private static bool IsWallTransform(Transform candidate)
        {
            Transform current = candidate;
            while (current != null)
            {
                if (current.name.IndexOf("wall", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                current = current.parent;
            }
            return false;
        }

        // 기본 시야가 실제 벽과 겹칠 때 수평 거리를 줄이고 높이를 올린 거의 수직인 보조 시점을 만듭니다.
        private Vector3 CreateOverheadOffset(Vector3 safeOffset)
        {
            float minimumHeight = stageWallHeight + 16f;
            return new Vector3(safeOffset.x * 0.3f, Mathf.Max(safeOffset.y, minimumHeight), safeOffset.z * 0.3f);
        }

        // 플레이어 모델의 몸체 상단을 시야 판정 종점으로 사용해 바닥 Collider를 오검출하지 않습니다.
        private Vector3 GetVisibilityProbePosition()
        {
            return target.position + Vector3.up * visibilityProbeHeight;
        }

        // 현재 대상 기준의 목표 위치와 회전으로 즉시 이동합니다.
        public void SnapToTarget()
        {
            if (target == null)
                ResolveTarget();
            if (target == null)
                return;

            ResolveStageGeometryMetrics();
            Vector3 safeOffset = ClampViewOffsetForWallClearance(
                offset,
                stageCellSize,
                stageWallHeight,
                visibilityProbeHeight,
                wallClearance);
            IsBaseViewOccluded = HasWallBetween(target.position + safeOffset, GetVisibilityProbePosition());
            occlusionBlend = IsBaseViewOccluded ? 1f : 0f;
            effectiveOffset = Vector3.Lerp(safeOffset, CreateOverheadOffset(safeOffset), occlusionBlend);
            transform.position = target.position + effectiveOffset;
            basePosition = transform.position;
            transform.LookAt(target.position + lookOffset, Vector3.up);
            IsEffectiveViewOccluded = HasWallBetween(transform.position, GetVisibilityProbePosition());
            velocity = Vector3.zero;
            trauma = 0f;
            FeedbackOffsetMagnitude = 0f;
        }
    }
}
