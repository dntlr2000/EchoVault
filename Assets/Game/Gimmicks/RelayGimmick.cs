using System.Collections;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class RelayGimmick : MonoBehaviour, IInteractable
    {
        [SerializeField] private string relayId = string.Empty;
        [SerializeField, Min(0.1f)] private float activationDuration = 1.25f;
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField] private Color idleColor = new Color(1f, 0.55f, 0.05f);
        [SerializeField] private Color activeColor = new Color(0.1f, 1f, 0.55f);

        private MissionDirector missionDirector;
        private bool activated;
        private bool activating;
        private Coroutine activationRoutine;

        public string RelayId { get { return relayId; } }
        public bool IsActivated { get { return activated; } }
        public string InteractionPrompt
        {
            get
            {
                if (activated) return "중계기 활성화 완료";
                if (activating) return "중계기 복구 중...";
                return "E: 전력 중계기 복구";
            }
        }

        // 미션 참조, 고유 ID와 표시 Renderer를 준비합니다.
        private void Awake()
        {
            missionDirector = MissionDirector.Instance != null
                ? MissionDirector.Instance
                : FindAnyObjectByType<MissionDirector>();
            if (string.IsNullOrWhiteSpace(relayId))
                relayId = gameObject.name;
            if (indicatorRenderer == null)
                indicatorRenderer = GetComponentInChildren<Renderer>();
            SetVisual(idleColor);
        }

        // 현재 미션 단계와 중계기 상태에 따라 상호작용 가능 여부를 반환합니다.
        public bool CanInteract(GameObject interactor)
        {
            return !GameSessionController.IsSimulationSuspended && !activated && !activating && missionDirector != null &&
                   missionDirector.Phase == MissionPhase.ActivatingRelays &&
                   !missionDirector.HasFailed;
        }

        // 유효한 상호작용 요청으로 중계기 복구 과정을 시작합니다.
        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
                return;

            activationRoutine = StartCoroutine(ActivateRoutine());
        }

        // 자동 검증과 연출 콜백이 복구를 즉시 완료하게 합니다.
        public bool CompleteActivation()
        {
            if (GameSessionController.IsSimulationSuspended || activated || missionDirector == null ||
                missionDirector.Phase != MissionPhase.ActivatingRelays)
                return false;

            if (activationRoutine != null)
                StopCoroutine(activationRoutine);
            activationRoutine = null;
            activating = false;
            if (!missionDirector.RegisterRelayActivation(relayId))
                return false;

            activated = true;
            SetVisual(activeColor);
            MissionFeedback.Emit(MissionCue.RelayRestored, transform.position);
            return true;
        }

        // LevelMaker Binder가 Blueprint Stable ID를 중계기 진행 식별자로 지정하게 합니다.
        public void ConfigureRelayId(string stableId)
        {
            if (!string.IsNullOrWhiteSpace(stableId))
                relayId = stableId.Trim();
        }

        // 지정된 복구 시간이 지난 뒤 실제 활성화를 확정합니다.
        private IEnumerator ActivateRoutine()
        {
            activating = true;
            float elapsed = 0f;
            while (elapsed < activationDuration)
            {
                elapsed += Time.deltaTime;
                float pulse = 0.5f + Mathf.Sin(elapsed * 12f) * 0.5f;
                SetVisual(Color.Lerp(idleColor, activeColor, pulse));
                yield return null;
            }

            activationRoutine = null;
            activating = false;
            CompleteActivation();
        }

        // 재사용 시 중계기 상태와 시각 표시를 초기값으로 되돌립니다.
        public void ResetRelay()
        {
            if (activationRoutine != null)
                StopCoroutine(activationRoutine);
            activationRoutine = null;
            activating = false;
            activated = false;
            SetVisual(idleColor);
        }

        // 표시 재질의 기본 색상과 발광 색상을 함께 갱신합니다.
        private void SetVisual(Color color)
        {
            if (indicatorRenderer == null || GetComponent<HeroVisualController>() != null)
                return;

            Material material = indicatorRenderer.material;
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * 1.5f);
        }
    }
}
