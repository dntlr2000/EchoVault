using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class VaultCoreObjective : MonoBehaviour, IInteractable
    {
        [SerializeField] private MissionDirector missionDirector;
        [SerializeField] private Transform visualRoot;
        [SerializeField, Min(0f)] private float rotationSpeed = 70f;

        private bool acquired;

        public bool IsAcquired { get { return acquired; } }
        public Transform VisualRoot { get { return visualRoot; } }
        public string InteractionPrompt
        {
            get
            {
                if (acquired) return "에코 코어 회수 완료";
                MissionEscapeController escape = missionDirector != null ? missionDirector.Escape : null;
                return escape != null && escape.IsPrepared
                    ? "E: 코어 회수 · " + Mathf.CeilToInt(escape.Snapshot.TotalSeconds) + "초 뒤 봉쇄"
                    : "E: 에코 코어 회수";
            }
        }

        // 미션 참조와 회전시킬 시각 루트를 찾습니다.
        private void Awake()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null ? MissionDirector.Instance : FindAnyObjectByType<MissionDirector>();
            if (visualRoot == null)
                visualRoot = transform.Find("Visual");
            if (visualRoot == null)
                visualRoot = transform;
        }

        // M4의 고정 받침 대신 부유 코어 회전체만 회전·회수 대상으로 연결합니다.
        public void ConfigureVisual(Transform rotor)
        {
            if (rotor == null || rotor == transform || !rotor.IsChildOf(transform))
                throw new System.ArgumentException("Core visuals must use a child rotor.");
            visualRoot = rotor;
        }

        // 회수 전 에코 코어를 천천히 회전시킵니다.
        private void Update()
        {
            if (!acquired && visualRoot != null)
                visualRoot.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }

        // 금고가 열린 뒤에만 코어 상호작용을 허용합니다.
        public bool CanInteract(GameObject interactor)
        {
            return !acquired && missionDirector != null &&
                   missionDirector.Phase == MissionPhase.VaultUnlocked &&
                   !missionDirector.HasFailed && (missionDirector.Escape == null || missionDirector.Escape.CanAcquireCore());
        }

        // 유효한 상호작용 요청으로 코어 회수를 시도합니다.
        public void Interact(GameObject interactor)
        {
            Acquire();
        }

        // 미션 상태를 경보 탈출로 전환하고 코어 시각을 숨깁니다.
        public bool Acquire()
        {
            if (GameSessionController.IsSimulationSuspended || acquired || missionDirector == null || !missionDirector.AcquireCore())
                return false;

            acquired = true;
            MissionFeedback.Emit(MissionCue.CoreAcquired, transform.position);
            if (visualRoot != null && visualRoot != transform)
                visualRoot.gameObject.SetActive(false);
            return true;
        }

        // 코어를 회수 전 상태로 되돌립니다.
        public void ResetCore()
        {
            acquired = false;
            if (visualRoot != null && visualRoot != transform)
                visualRoot.gameObject.SetActive(true);
        }
    }
}
