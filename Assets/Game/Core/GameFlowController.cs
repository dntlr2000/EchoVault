using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class GameFlowController : MonoBehaviour
    {
        [SerializeField] private MissionDirector missionDirector;
        [SerializeField, Min(0f)] private float briefingDuration = 1.25f;

        private bool immediateStartRequested;

        public MissionDirector MissionDirector { get { return missionDirector; } }

        // 장면 내 MissionDirector 참조를 확정합니다.
        private void Awake()
        {
            ResolveMissionDirector();
            if (Application.isPlaying && GetComponent<MissionEscapeController>() == null)
                gameObject.AddComponent<MissionEscapeController>();
            if (Application.isPlaying && GetComponent<MissionPresentationBootstrap>() == null)
                gameObject.AddComponent<MissionPresentationBootstrap>();
        }

        // 한 프레임 뒤 브리핑을 시작하고 지정 시간이 지나면 릴레이 단계로 진행합니다.
        private IEnumerator Start()
        {
            yield return null;
            if (missionDirector == null || immediateStartRequested)
                yield break;

            missionDirector.BeginMission();
            if (briefingDuration > 0f)
                yield return new WaitForSeconds(briefingDuration);

            if (immediateStartRequested)
                yield break;

            missionDirector.BeginRelayPhase();
        }

        // 플레이어 사망을 현재 임무 실패로 전달합니다.
        public void HandlePlayerFailed()
        {
            ResolveMissionDirector();
            bool wasFailed = missionDirector != null && missionDirector.HasFailed;
            missionDirector?.FailMission();
            if (!wasFailed && missionDirector != null && missionDirector.HasFailed)
                MissionFeedback.Emit(MissionCue.Failure, Vector3.zero);
        }

        // 활성 장면을 다시 로드해 모든 런타임 상태를 깨끗하게 초기화합니다.
        public void RestartMission()
        {
            GameSessionController.Instance?.PrepareToLeave();
            EchoVaultRunCoordinator.RequestCurrentRunRestart();
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
                SceneManager.LoadScene(activeScene.buildIndex >= 0 ? activeScene.buildIndex : 0);
        }

        // 완료된 대표 또는 Remix 임무에서 다음 난이도의 새 RunSeed Stage를 예약하고 Scene을 초기화합니다.
        public bool StartNextRemixRun()
        {
            ResolveMissionDirector();
            if (missionDirector == null || missionDirector.HasFailed ||
                missionDirector.Phase != MissionPhase.Completed ||
                !EchoVaultRunProgression.IsRemixUnlocked)
                return false;

            GameSessionController.Instance?.PrepareToLeave();
            EchoVaultRunCoordinator.RequestNextRemixRun();
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid())
                return false;
            SceneManager.LoadScene(activeScene.buildIndex >= 0 ? activeScene.buildIndex : 0);
            return true;
        }

        // 자동 검증이 브리핑 대기 없이 플레이 단계를 시작하게 합니다.
        public void StartMissionImmediately()
        {
            immediateStartRequested = true;
            ResolveMissionDirector();
            if (missionDirector == null)
                return;

            missionDirector.BeginMission();
            missionDirector.BeginRelayPhase();
        }

        // 비어 있는 참조를 장면의 MissionDirector로 보강합니다.
        private void ResolveMissionDirector()
        {
            if (missionDirector == null)
                missionDirector = FindAnyObjectByType<MissionDirector>();
        }
    }
}
