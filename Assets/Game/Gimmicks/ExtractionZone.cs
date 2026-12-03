using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class ExtractionZone : MonoBehaviour
    {
        [SerializeField] private MissionDirector missionDirector;
        [SerializeField] private Renderer zoneRenderer;
        [SerializeField] private Color dormantColor = new Color(0.2f, 0.25f, 0.3f);
        [SerializeField] private Color activeColor = new Color(0.1f, 1f, 0.45f);

        public bool CanExtract
        {
            get
            {
                return missionDirector != null && !missionDirector.HasFailed && missionDirector.Phase == MissionPhase.AlarmEscape &&
                    (missionDirector.Escape == null || !missionDirector.Escape.IsPrepared || missionDirector.Escape.Snapshot.RemainingSeconds > 0f);
            }
        }

        // 미션과 영역 Renderer 참조를 찾습니다.
        private void Awake()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null ? MissionDirector.Instance : FindAnyObjectByType<MissionDirector>();
            if (zoneRenderer == null)
                zoneRenderer = GetComponentInChildren<Renderer>();
        }

        // 현재 탈출 가능 여부를 색상으로 표시합니다.
        private void Update()
        {
            if (zoneRenderer == null)
                return;
            Color color = CanExtract ? activeColor : dormantColor;
            zoneRenderer.material.color = color;
            if (zoneRenderer.material.HasProperty("_BaseColor")) zoneRenderer.material.SetColor("_BaseColor", color);
        }

        // 플레이어가 영역에 진입하면 탈출을 시도합니다.
        private void OnTriggerEnter(Collider other)
        {
            PlayerDroneController player = other != null ? other.GetComponentInParent<PlayerDroneController>() : null;
            if (player != null)
                TryExtract(player.gameObject);
        }

        // 경보 탈출 단계의 플레이어만 최종 선택으로 보냅니다.
        public bool TryExtract(GameObject player)
        {
            if (GameSessionController.IsSimulationSuspended || player == null ||
                player.GetComponentInParent<PlayerDroneController>() == null || missionDirector == null ||
                !missionDirector.BeginFinalChoice()) return false;
            MissionFeedback.Emit(MissionCue.Extraction, transform.position);
            return true;
        }
    }
}
