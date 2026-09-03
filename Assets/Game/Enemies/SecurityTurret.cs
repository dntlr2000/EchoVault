using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class SecurityTurret : MonoBehaviour, IStunnable
    {
        [SerializeField, Min(1f)] private float detectionRange = 16f;
        [SerializeField, Min(0.1f)] private float telegraphDuration = 0.9f;
        [SerializeField, Min(0.1f)] private float attackCooldown = 1.8f;
        [SerializeField, Min(1f)] private float attackDamage = 24f;
        [SerializeField, Min(1f)] private float turnSpeed = 8f;
        [SerializeField] private Transform aimPivot;
        [SerializeField] private LineRenderer aimLine;

        private Transform target;
        private float telegraphRemaining;
        private float cooldownRemaining;
        private float stunnedRemaining;

        public bool IsStunned { get { return stunnedRemaining > 0f; } }
        public Transform AimPivot { get { return aimPivot; } }

        // 포탑 머리와 조준선 참조를 Prefab 계층에서 찾습니다.
        private void Awake()
        {
            if (aimPivot == null)
                aimPivot = transform.Find("Head");
            if (aimPivot == null)
                aimPivot = transform;
            if (aimLine == null)
                aimLine = GetComponentInChildren<LineRenderer>(true);
            SetAimLine(false, Vector3.zero);
        }

        // M4 포탑의 고정 베이스와 별도로 회전할 Head 피벗을 연결합니다.
        public void ConfigureVisual(Transform head)
        {
            if (head == null || head == transform || !head.IsChildOf(transform))
                throw new System.ArgumentException("Turret aiming requires a child Head pivot.");
            aimPivot = head;
        }

        // 첫 프레임에 플레이어 Transform을 찾습니다.
        private void Start()
        {
            ResolveTarget();
            MissionPresentationProfile presentation = Resources.Load<MissionPresentationProfile>("Presentation/M5/EchoVault_M5_Presentation");
            if (aimLine != null && presentation != null)
            {
                aimLine.sharedMaterial = presentation.beamMaterial;
                aimLine.useWorldSpace = true;
                // Binder의 start/endWidth 절대값과 M5 배율이 중복 곱해지지 않도록 곡선을 정규화합니다.
                aimLine.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.6f);
                aimLine.numCapVertices = 2;
                aimLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                aimLine.receiveShadows = false;
            }
        }

        // 탐지, 회전, 예고와 발사를 상태에 따라 갱신합니다.
        private void Update()
        {
            if (GameSessionController.IsSimulationSuspended) return;
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            stunnedRemaining = Mathf.Max(0f, stunnedRemaining - Time.deltaTime);
            if (IsStunned)
            {
                telegraphRemaining = 0f;
                SetAimLine(false, Vector3.zero);
                return;
            }

            if (target == null)
                ResolveTarget();
            if (target == null)
                return;

            Vector3 toTarget = target.position - aimPivot.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                Quaternion desired = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                aimPivot.rotation = Quaternion.Slerp(
                    aimPivot.rotation,
                    desired,
                    1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
            }

            float distance = Vector3.Distance(transform.position, target.position);
            if (distance > detectionRange || !HasLineOfSight())
            {
                telegraphRemaining = 0f;
                SetAimLine(false, Vector3.zero);
                return;
            }

            if (telegraphRemaining > 0f)
            {
                telegraphRemaining = Mathf.Max(0f, telegraphRemaining - Time.deltaTime);
                SetAimLine(true, target.position + Vector3.up * 0.45f);
                if (telegraphRemaining <= 0f)
                    Fire();
            }
            else if (cooldownRemaining <= 0f)
            {
                BeginTelegraph();
            }
        }

        // 펄스 피격 시 포탑의 공격을 지정 시간 동안 중단합니다.
        public void Stun(float duration)
        {
            stunnedRemaining = Mathf.Max(stunnedRemaining, Mathf.Max(0f, duration));
            telegraphRemaining = 0f;
            SetAimLine(false, Vector3.zero);
        }

        // 포탑의 예고 시간을 시작하고 조준선을 켭니다.
        private void BeginTelegraph()
        {
            telegraphRemaining = telegraphDuration;
            MissionFeedback.Emit(MissionCue.TurretWarning, aimPivot.position);
            SetAimLine(true, target != null ? target.position : aimPivot.position + aimPivot.forward * detectionRange);
        }

        // 현재 조준 대상이 여전히 유효하면 빔 피해를 적용합니다.
        private void Fire()
        {
            cooldownRemaining = attackCooldown;
            SetAimLine(false, Vector3.zero);
            if (target == null || !HasLineOfSight())
                return;

            DamageReceiver receiver = target.GetComponentInParent<DamageReceiver>();
            MissionFeedback.Emit(MissionCue.TurretShot, aimPivot.position, target.position + Vector3.up * 0.45f);
            receiver?.TakeDamage(attackDamage, gameObject);
        }

        // 포탑과 플레이어 사이에 불투명 장애물이 없는지 검사합니다.
        private bool HasLineOfSight()
        {
            if (target == null)
                return false;

            Vector3 origin = aimPivot.position;
            Vector3 destination = target.position + Vector3.up * 0.45f;
            Vector3 direction = destination - origin;
            if (!Physics.Raycast(origin, direction.normalized, out RaycastHit hit, direction.magnitude, ~0, QueryTriggerInteraction.Ignore))
                return true;
            return hit.collider != null && hit.collider.transform.IsChildOf(target);
        }

        // 장면의 플레이어 드론을 현재 공격 대상으로 설정합니다.
        private void ResolveTarget()
        {
            PlayerDroneController player = FindAnyObjectByType<PlayerDroneController>();
            target = player != null ? player.transform : null;
        }

        // LineRenderer의 표시 여부와 월드 좌표 끝점을 갱신합니다.
        private void SetAimLine(bool visible, Vector3 endPoint)
        {
            if (aimLine == null)
                return;

            aimLine.enabled = visible;
            if (!visible)
                return;

            aimLine.positionCount = 2;
            float progress = 1f - Mathf.Clamp01(telegraphRemaining / telegraphDuration);
            aimLine.widthMultiplier = Mathf.Lerp(0.12f, 0.22f, progress);
            Color telegraphColor = Color.Lerp(new Color(1f, 0.72f, 0.16f, 0.7f), new Color(1f, 0.15f, 0.07f, 0.95f), progress);
            aimLine.startColor = aimLine.endColor = telegraphColor;
            aimLine.SetPosition(0, aimPivot.position + Vector3.up * 0.1f);
            aimLine.SetPosition(1, endPoint);
        }

        // 비활성화되는 포탑의 조준선을 숨깁니다.
        private void OnDisable()
        {
            SetAimLine(false, Vector3.zero);
        }
    }
}
