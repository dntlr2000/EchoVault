using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class MissionEnvironmentController : MonoBehaviour
    {
        [SerializeField] private MissionDirector missionDirector;
        [SerializeField] private Light[] alarmLights;
        [SerializeField] private Light keyLight;
        [SerializeField] private Camera sceneCamera;
        [SerializeField] private Color normalAmbient = new Color(0.2f, 0.25f, 0.34f);
        [SerializeField] private Color alarmAmbient = new Color(0.48f, 0.035f, 0.025f);
        [SerializeField] private Color normalKeyColor = new Color(0.62f, 0.72f, 0.9f);
        [SerializeField] private Color alarmKeyColor = new Color(1f, 0.18f, 0.12f);
        [SerializeField] private Color normalBackground = new Color(0.025f, 0.035f, 0.055f);
        [SerializeField] private Color alarmBackground = new Color(0.11f, 0.012f, 0.008f);
        [SerializeField, Min(0f)] private float alarmPulseSpeed = 4f;
        [SerializeField, Min(0f)] private float alarmLightIntensity = 5f;

        private bool alarmActive;

        // 장면의 MissionDirector 참조를 찾습니다.
        private void Awake()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null ? MissionDirector.Instance : FindAnyObjectByType<MissionDirector>();
            ResolveSceneLighting();
        }

        // 미션 상태 이벤트를 구독합니다.
        private void OnEnable()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null ? MissionDirector.Instance : FindAnyObjectByType<MissionDirector>();
            if (missionDirector != null)
                missionDirector.PhaseChanged += HandlePhaseChanged;
        }

        // 현재 미션 상태에 맞는 환경 조명을 적용합니다.
        private void Start()
        {
            HandlePhaseChanged(missionDirector != null ? missionDirector.Phase : MissionPhase.Briefing);
        }

        // 미션 이벤트 구독을 해제합니다.
        private void OnDisable()
        {
            if (missionDirector != null)
                missionDirector.PhaseChanged -= HandlePhaseChanged;
        }

        // 경보 중 붉은 비상등의 밝기를 주기적으로 변화시킵니다.
        private void Update()
        {
            if (!alarmActive || alarmLights == null)
                return;
            float pulse = 0.35f + (Mathf.Sin(Time.time * alarmPulseSpeed) * 0.5f + 0.5f) * 0.65f;
            for (int i = 0; i < alarmLights.Length; i++)
            {
                if (alarmLights[i] != null)
                    alarmLights[i].intensity = alarmLightIntensity * pulse;
            }
        }

        // 코어 회수 이후 단계인지 확인해 경보 환경을 전환합니다.
        private void HandlePhaseChanged(MissionPhase phase)
        {
            bool shouldAlarm = phase == MissionPhase.AlarmEscape ||
                               phase == MissionPhase.FinalChoice ||
                               phase == MissionPhase.Completed;
            SetAlarmActive(shouldAlarm);
        }

        // 환경광과 비상등 활성 상태를 함께 갱신합니다.
        public void SetAlarmActive(bool active)
        {
            alarmActive = active;
            RenderSettings.ambientLight = active ? alarmAmbient : normalAmbient;
            if (keyLight != null)
            {
                keyLight.color = active ? alarmKeyColor : normalKeyColor;
                keyLight.intensity = active ? 1.05f : 1.2f;
            }
            if (sceneCamera != null)
                sceneCamera.backgroundColor = active ? alarmBackground : normalBackground;
            if (alarmLights == null)
                return;
            for (int i = 0; i < alarmLights.Length; i++)
            {
                if (alarmLights[i] != null)
                    alarmLights[i].gameObject.SetActive(active);
            }
        }

        // 에디터 제작 도구가 미션과 비상등 참조를 연결하게 합니다.
        public void Configure(MissionDirector director, Light[] lights)
        {
            missionDirector = director;
            alarmLights = lights;
        }

        // 장면의 방향광과 메인 카메라를 찾아 정상·경보 색 전환 대상으로 연결합니다.
        private void ResolveSceneLighting()
        {
            if (sceneCamera == null)
                sceneCamera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            if (keyLight != null)
                return;

            Light[] lights = FindObjectsByType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    keyLight = lights[i];
                    break;
                }
            }
        }
    }
}
