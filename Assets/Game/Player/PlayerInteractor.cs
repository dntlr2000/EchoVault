using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float interactionRadius = 2.5f;
        [SerializeField] private LayerMask interactionMask = ~0;

        private IInteractable nearestInteractable;

        public string CurrentPrompt
        {
            get
            {
                RefreshNearestInteractable();
                return nearestInteractable != null ? nearestInteractable.InteractionPrompt : string.Empty;
            }
        }

        // 가장 가까운 유효 상호작용 대상을 찾아 요청을 전달합니다.
        public bool TryInteract()
        {
            if (GameSessionController.IsSimulationSuspended) return false;
            RefreshNearestInteractable();
            if (nearestInteractable == null || !nearestInteractable.CanInteract(gameObject))
                return false;

            nearestInteractable.Interact(gameObject);
            return true;
        }

        // 반경 내 Collider를 검사해 가장 가까운 상호작용 가능 대상을 갱신합니다.
        public void RefreshNearestInteractable()
        {
            nearestInteractable = null;
            float nearestDistance = float.PositiveInfinity;
            Collider[] overlaps = Physics.OverlapSphere(
                transform.position,
                interactionRadius,
                interactionMask,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider candidateCollider = overlaps[i];
                if (candidateCollider == null || candidateCollider.transform.IsChildOf(transform))
                    continue;

                IInteractable candidate = candidateCollider.GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract(gameObject))
                    continue;

                Vector3 closestPoint = candidateCollider.ClosestPoint(transform.position);
                float distance = (closestPoint - transform.position).sqrMagnitude;
                if (distance >= nearestDistance)
                    continue;

                nearestDistance = distance;
                nearestInteractable = candidate;
            }
        }

        // Scene View에서 상호작용 탐색 범위를 표시합니다.
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
