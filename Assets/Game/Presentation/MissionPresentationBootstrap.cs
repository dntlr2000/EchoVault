using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class MissionPresentationBootstrap : MonoBehaviour
    {
        public MissionPresentationProfile Profile { get; private set; }

        // 기존 Scene·Bake를 수정하지 않고 장면 수명의 M5/M6 서비스만 순서대로 설치합니다.
        private void Awake()
        {
            Profile = MissionPresentationProfile.LoadRequired();
            gameObject.AddComponent<MissionFeedback>();
            gameObject.AddComponent<GameSessionController>();
            gameObject.AddComponent<MissionVfxController>().Configure(Profile);
            gameObject.AddComponent<MissionAudioController>().Configure(Profile);
            gameObject.AddComponent<MissionEndingDirector>().Configure(Profile.endingDuration);
            gameObject.AddComponent<MissionObjectivePresenter>();
            gameObject.AddComponent<EscapeRoutePresenter>();
            gameObject.AddComponent<GameVerificationFacade>();
        }
    }
}
