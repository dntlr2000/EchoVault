using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PatrolOrb : MonoBehaviour, IStunnable
    {
        [SerializeField, Min(0.1f)] private float patrolSpeed = 2f;
        [SerializeField, Min(0.1f)] private float chaseSpeed = 3.2f;
        [SerializeField, Min(1f)] private float detectionRange = 9f;
        [SerializeField, Min(0.5f)] private float attackRange = 1.5f;
        [SerializeField, Min(0.1f)] private float attackCooldown = 1.25f;
        [SerializeField, Min(1f)] private float attackDamage = 16f;
        [SerializeField, Min(0.5f)] private float patrolDistance = 4f;
        [SerializeField] private Vector3 patrolDirection = Vector3.right;
        [SerializeField, Min(0.1f)] private float collisionRadius = 0.42f;
        [SerializeField, Min(0.2f)] private float collisionHeight = 1.4f;
        [SerializeField, Min(0f)] private float collisionCenterHeight = 0.8f;

        private readonly RaycastHit[] lineOfSightHits = new RaycastHit[16];
        private CharacterController movementController;
        private Vector3 homePosition;
        private Vector3 patrolTarget;
        private Transform player;
        private float attackCooldownRemaining;
        private float stunnedRemaining;
        private bool towardPositive = true;

        public bool IsStunned { get { return stunnedRemaining > 0f; } }

        // 벽과 닫힌 문에 막히는 CharacterController를 감시구 본체 크기에 맞게 초기화합니다.
        private void Awake()
        {
            movementController = GetComponent<CharacterController>();
            if (movementController == null)
                movementController = gameObject.AddComponent<CharacterController>();
            movementController.center = Vector3.up * collisionCenterHeight;
            movementController.radius = collisionRadius;
            movementController.height = Mathf.Max(collisionHeight, collisionRadius * 2f);
            movementController.slopeLimit = 45f;
            movementController.stepOffset = Mathf.Min(0.2f, movementController.height * 0.25f);
            movementController.skinWidth = Mathf.Clamp(collisionRadius * 0.12f, 0.02f, 0.08f);
            movementController.minMoveDistance = 0f;
            movementController.detectCollisions = true;
            movementController.enableOverlapRecovery = true;
        }

        // 시작 위치를 순찰 중심으로 저장하고 첫 목표점을 계산합니다.
        private void Start()
        {
            homePosition = transform.position;
            patrolDirection.y = 0f;
            if (patrolDirection.sqrMagnitude < 0.001f)
                patrolDirection = Vector3.right;
            patrolDirection.Normalize();
            UpdatePatrolTarget();
            ResolvePlayer();
        }

        // 경직, 추적, 순찰과 근접 공격을 매 프레임 갱신합니다.
        private void Update()
        {
            if (GameSessionController.IsSimulationSuspended) return;
            attackCooldownRemaining = Mathf.Max(0f, attackCooldownRemaining - Time.deltaTime);
            stunnedRemaining = Mathf.Max(0f, stunnedRemaining - Time.deltaTime);
            if (IsStunned)
                return;

            if (player == null)
                ResolvePlayer();
            if (player != null && PlanarDistance(transform.position, player.position) <= detectionRange &&
                HasLineOfSightToPlayer())
            {
                ChasePlayer();
                return;
            }

            Patrol();
        }

        // 펄스 피격으로 감시구 이동과 공격을 잠시 중지합니다.
        public void Stun(float duration)
        {
            stunnedRemaining = Mathf.Max(stunnedRemaining, Mathf.Max(0f, duration));
        }

        // 제작 도구가 인스턴스별 순찰 축과 거리를 지정하게 합니다.
        public void ConfigurePatrol(Vector3 direction, float distance)
        {
            patrolDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.right;
            patrolDistance = Mathf.Max(0.5f, distance);
        }

        // 플레이어에게 접근하고 공격 범위에서 전기 피해를 줍니다.
        private void ChasePlayer()
        {
            Vector3 destination = player.position;
            destination.y = transform.position.y;
            float distance = PlanarDistance(transform.position, destination);
            if (distance > attackRange)
                MoveTowards(destination, chaseSpeed);
            else if (attackCooldownRemaining <= 0f)
                AttackPlayer();
        }

        // 두 목표점 사이를 왕복하며 다음 순찰점을 선택합니다.
        private void Patrol()
        {
            if (PlanarDistance(transform.position, patrolTarget) <= 0.2f)
            {
                towardPositive = !towardPositive;
                UpdatePatrolTarget();
            }

            MoveTowards(patrolTarget, patrolSpeed);
        }

        // CharacterController로 지정 위치를 향해 이동해 벽에서 미끄러지되 관통하지 않게 합니다.
        private void MoveTowards(Vector3 destination, float speed)
        {
            Vector3 before = transform.position;
            Vector3 desired = Vector3.MoveTowards(before, destination, speed * Time.deltaTime);
            Vector3 displacement = desired - before;
            displacement.y = 0f;
            if (movementController == null)
                return;
            movementController.Move(displacement);
            Vector3 direction = transform.position - before;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion desiredRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    desiredRotation,
                    1f - Mathf.Exp(-8f * Time.deltaTime));
            }
        }

        // 플레이어까지 가장 가까운 비 Trigger 충돌체가 벽이나 문인지 검사해 벽 너머 탐지·공격을 막습니다.
        private bool HasLineOfSightToPlayer()
        {
            Vector3 origin = movementController != null
                ? transform.TransformPoint(movementController.center)
                : transform.position + Vector3.up * collisionCenterHeight;
            CharacterController playerController = player.GetComponent<CharacterController>();
            Vector3 target = playerController != null
                ? player.TransformPoint(playerController.center)
                : player.position + Vector3.up * 0.6f;
            Vector3 direction = target - origin;
            float distance = direction.magnitude;
            if (distance <= 0.001f)
                return true;

            int hitCount = Physics.RaycastNonAlloc(
                origin,
                direction / distance,
                lineOfSightHits,
                distance,
                ~0,
                QueryTriggerInteraction.Ignore);
            float nearestDistance = float.PositiveInfinity;
            Transform nearest = null;
            for (int index = 0; index < hitCount; index++)
            {
                Collider candidate = lineOfSightHits[index].collider;
                if (candidate == null || candidate.transform == transform || candidate.transform.IsChildOf(transform))
                    continue;
                if (lineOfSightHits[index].distance >= nearestDistance)
                    continue;
                nearestDistance = lineOfSightHits[index].distance;
                nearest = candidate.transform;
            }

            return nearest == null || nearest == player || nearest.IsChildOf(player);
        }

        // 높이를 제외한 월드 평면 거리를 계산해 부유 시각 높이가 탐지 반경에 영향을 주지 않게 합니다.
        private static float PlanarDistance(Vector3 from, Vector3 to)
        {
            from.y = 0f;
            to.y = 0f;
            return Vector3.Distance(from, to);
        }

        // 플레이어 DamageReceiver에 근접 피해를 적용합니다.
        private void AttackPlayer()
        {
            attackCooldownRemaining = attackCooldown;
            DamageReceiver receiver = player != null ? player.GetComponentInParent<DamageReceiver>() : null;
            if (receiver != null && receiver.TakeDamage(attackDamage, gameObject))
                MissionFeedback.Emit(MissionCue.TurretShot, transform.position + Vector3.up * 0.4f, player.position + Vector3.up * 0.4f);
        }

        // 현재 순찰 방향과 왕복 상태에서 다음 목표점을 계산합니다.
        private void UpdatePatrolTarget()
        {
            patrolTarget = homePosition + patrolDirection * patrolDistance * (towardPositive ? 1f : -1f);
        }

        // 장면의 플레이어 드론을 추적 대상으로 찾습니다.
        private void ResolvePlayer()
        {
            PlayerDroneController controller = FindAnyObjectByType<PlayerDroneController>();
            player = controller != null ? controller.transform : null;
        }
    }
}
