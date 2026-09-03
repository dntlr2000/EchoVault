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

        private Vector3 velocity;

        // 첫 프레임에 플레이어를 찾고 카메라를 즉시 배치합니다.
        private void Start()
        {
            ResolveTarget();
            SnapToTarget();
        }

        // 플레이어를 부드럽게 추적하고 일정한 탑다운 각도를 유지합니다.
        private void LateUpdate()
        {
            if (target == null)
                ResolveTarget();
            if (target == null)
                return;

            Vector3 desiredPosition = target.position + offset;
            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref velocity,
                positionSmoothTime);
            transform.LookAt(target.position + lookOffset, Vector3.up);
        }

        // 장면의 플레이어 드론을 추적 대상으로 찾습니다.
        private void ResolveTarget()
        {
            PlayerDroneController player = FindAnyObjectByType<PlayerDroneController>();
            target = player != null ? player.transform : null;
        }

        // 현재 대상 기준의 목표 위치와 회전으로 즉시 이동합니다.
        public void SnapToTarget()
        {
            if (target == null)
                ResolveTarget();
            if (target == null)
                return;

            transform.position = target.position + offset;
            transform.LookAt(target.position + lookOffset, Vector3.up);
            velocity = Vector3.zero;
        }
    }
}
