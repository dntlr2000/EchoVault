using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class NoraDataCache : MonoBehaviour, IInteractable
    {
        [SerializeField] private string stableId = string.Empty;

        private MissionDirector missionDirector;
        private bool recovered;

        public string StableId { get { return stableId; } }
        public bool IsRecovered { get { return recovered; } }
        public string InteractionPrompt
        {
            get { return recovered ? "데이터 캐시 복구 완료" : "E: 선택 데이터 캐시 복구"; }
        }

        // M2 Binder가 기존 data cache Stable ID를 선택 콘텐츠 식별자로 보존하게 합니다.
        public void ConfigureStableId(string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                stableId = value.Trim();
        }

        // 진행 중인 임무에서 아직 회수하지 않은 선택 캐시만 상호작용 가능하게 합니다.
        public bool CanInteract(GameObject interactor)
        {
            ResolveMissionDirector();
            return !GameSessionController.IsSimulationSuspended && !recovered && missionDirector != null && !missionDirector.HasFailed &&
                   missionDirector.Phase >= MissionPhase.ActivatingRelays &&
                   missionDirector.Phase <= MissionPhase.AlarmEscape;
        }

        // 선택 캐시를 한 번 회수하고 NORA 패널에 비진행성 정보 보상을 표시합니다.
        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
                return;

            recovered = true;
            MissionFeedback.Emit(MissionCue.CacheRecovered, transform.position);
            GetComponent<ScanTarget>()?.Reveal(4f);
            NoraPresentationDriver presentation = FindAnyObjectByType<NoraPresentationDriver>();
            presentation?.PresentDataCacheRecovered(stableId);
        }

        // 정적 Instance 또는 현재 장면 검색으로 미션 상태 소유자를 찾습니다.
        private void ResolveMissionDirector()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null
                    ? MissionDirector.Instance
                    : FindAnyObjectByType<MissionDirector>();
        }
    }
}
