using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class DronePulseWeapon : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float damage = 34f;
        [SerializeField, Min(1f)] private float range = 24f;
        [SerializeField, Min(0.01f)] private float pulseRadius = 0.2f;
        [SerializeField, Range(0.05f, 1f)] private float heatPerShot = 0.22f;
        [SerializeField, Min(0.01f)] private float coolingPerSecond = 0.3f;
        [SerializeField, Range(0f, 1f)] private float overheatUnlockThreshold = 0.35f;
        [SerializeField, Min(0f)] private float stunDuration = 0.45f;
        [SerializeField] private Transform muzzle;

        private PlayerDroneController controller;
        private float heat;
        private bool overheated;

        public float HeatNormalized { get { return Mathf.Clamp01(heat); } }
        public bool IsOverheated { get { return overheated; } }
        public bool CanFire { get { return !overheated && heat < 1f; } }
        public Transform Muzzle { get { return muzzle; } }

        // M4 드론의 부유 시각에 속한 실제 전방 총구를 발사 원점으로 연결합니다.
        public void ConfigureMuzzle(Transform muzzleTransform)
        {
            if (muzzleTransform == null || !muzzleTransform.IsChildOf(transform))
                throw new System.ArgumentException("Drone muzzle must belong to the player.");
            muzzle = muzzleTransform;
        }

        // 조준 제공자와 선택적 발사 원점을 찾습니다.
        private void Awake()
        {
            controller = GetComponent<PlayerDroneController>();
            if (muzzle == null)
            {
                Transform candidate = transform.Find("Visual/Muzzle");
                muzzle = candidate != null ? candidate : transform;
            }
        }

        // 발사하지 않는 동안 열을 식히고 잠금 해제 임계값을 확인합니다.
        private void Update()
        {
            heat = Mathf.Max(0f, heat - coolingPerSecond * Time.deltaTime);
            if (overheated && heat <= overheatUnlockThreshold)
                overheated = false;
        }

        // 플레이어의 현재 조준 방향으로 펄스를 발사합니다.
        public bool TryFire()
        {
            Vector3 direction = controller != null ? controller.AimDirection : transform.forward;
            return Fire(direction);
        }

        // 지정 방향으로 첫 충돌을 검사하고 피해와 경직을 적용합니다.
        public bool Fire(Vector3 direction)
        {
            if (!CanFire || GameSessionController.IsSimulationSuspended)
                return false;

            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = transform.forward;
            direction.Normalize();

            heat = Mathf.Min(1f, heat + heatPerShot);
            if (heat >= 1f)
                overheated = true;

            Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 0.5f;
            RaycastHit[] hits = Physics.SphereCastAll(
                origin,
                pulseRadius,
                direction,
                range,
                ~0,
                QueryTriggerInteraction.Ignore);
            RaycastHit nearestHit = default;
            bool foundHit = false;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                    continue;
                if (foundHit && hit.distance >= nearestHit.distance)
                    continue;

                nearestHit = hit;
                foundHit = true;
            }

            Vector3 endPoint = foundHit ? nearestHit.point : origin + direction * range;
            Debug.DrawLine(origin, endPoint, Color.cyan, 0.2f);
            MissionFeedback.Emit(MissionCue.Pulse, origin, endPoint);
            if (!foundHit)
                return true;

            MissionFeedback.Emit(MissionCue.Impact, endPoint);
            DamageReceiver receiver = nearestHit.collider.GetComponentInParent<DamageReceiver>();
            receiver?.TakeDamage(damage, gameObject);
            IStunnable stunnable = nearestHit.collider.GetComponentInParent<IStunnable>();
            stunnable?.Stun(stunDuration);
            return true;
        }

        // 열과 과열 잠금 상태를 초기화합니다.
        public void ResetWeapon()
        {
            heat = 0f;
            overheated = false;
        }
    }
}
