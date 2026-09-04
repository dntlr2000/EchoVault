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
        private RelayGimmick[] relays;
        private Light[] restoredLights;
        private float restoredBlend;
        private float alarmBlend;

        public bool IsAlarmActive => alarmActive;
        public string EnvironmentState => alarmActive ? "Alarm" : RestoredRegionCount > 0 ? "Restored" : "Normal";
        public int RestoredRegionCount => missionDirector != null ? missionDirector.ActivatedRelayCount : 0;
        public float RestoredBlend => restoredBlend;
        public int RestoredLightCount => restoredLights != null ? restoredLights.Length : 0;

        // 장면의 MissionDirector 참조를 찾습니다.
        private void Awake()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null ? MissionDirector.Instance : FindAnyObjectByType<MissionDirector>();
            ResolveSceneLighting();
            DisableAlarmShadows();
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

        // 구역 복구 조명을 순차 점등하고 경보를 완만한 저주파 펄스로 교차 전환합니다.
        private void Update()
        {
            EnsureRestoredLights();
            float restoredTarget = missionDirector != null
                ? missionDirector.ActivatedRelayCount / (float)Mathf.Max(1, missionDirector.RequiredRelayCount) : 0f;
            restoredBlend = Mathf.MoveTowards(restoredBlend, restoredTarget, Time.deltaTime * 0.5f);
            alarmBlend = Mathf.MoveTowards(alarmBlend, alarmActive ? 1f : 0f, Time.deltaTime);
            bool reduceFlashes = GameSessionController.Instance != null && GameSessionController.Instance.Options.reduceFlashes;
            float pulse = reduceFlashes ? 0.7f : 0.6f + (Mathf.Sin(Time.time * Mathf.Min(4f, alarmPulseSpeed)) * 0.5f + 0.5f) * 0.4f;
            if (alarmLights != null) for (int i = 0; i < alarmLights.Length; i++)
            {
                if (alarmLights[i] != null)
                    alarmLights[i].intensity = alarmLightIntensity * pulse * alarmBlend;
            }
            if (restoredLights != null) for (int index = 0; index < restoredLights.Length; index++)
                if (restoredLights[index] != null && relays[index] != null)
                    restoredLights[index].intensity = Mathf.MoveTowards(restoredLights[index].intensity,
                        relays[index].IsActivated ? (alarmActive ? 0.7f : 2.6f) : 0f, Time.deltaTime * (1.8f + index * 0.4f));
            ApplyLighting();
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
            ApplyLighting();
            if (alarmLights == null)
                return;
            for (int i = 0; i < alarmLights.Length; i++)
            {
                if (alarmLights[i] != null)
                    alarmLights[i].gameObject.SetActive(active);
            }
        }

        // 경보색에서도 적·체력·통로의 밝기 대비가 유지되도록 차가운 보조광을 남깁니다.
        private void ApplyLighting()
        {
            Color restoredAmbient = Color.Lerp(normalAmbient, new Color(0.24f, 0.34f, 0.4f), restoredBlend);
            RenderSettings.ambientLight = Color.Lerp(restoredAmbient, Color.Lerp(alarmAmbient, normalAmbient, 0.55f), alarmBlend);
            if (keyLight != null)
            {
                keyLight.color = Color.Lerp(Color.Lerp(normalKeyColor, new Color(0.75f, 0.9f, 1f), restoredBlend),
                    Color.Lerp(alarmKeyColor, new Color(0.85f, 0.78f, 0.75f), 0.55f), alarmBlend);
                keyLight.intensity = Mathf.Lerp(1.2f + restoredBlend * 0.2f, 1.25f, alarmBlend);
            }
            if (sceneCamera != null) sceneCamera.backgroundColor = Color.Lerp(normalBackground, alarmBackground, alarmBlend);
        }

        // Baked 바인딩이 완료된 실제 중계기 위치에 그림자 없는 작은 복구 조명을 연결합니다.
        private void EnsureRestoredLights()
        {
            if (relays != null && relays.Length > 0 && relays[0] != null) return;
            relays = FindObjectsByType<RelayGimmick>();
            System.Array.Sort(relays, (left, right) => string.CompareOrdinal(left.RelayId, right.RelayId));
            restoredLights = new Light[relays.Length];
            for (int index = 0; index < relays.Length; index++)
            {
                var root = new GameObject("M5_Restored_Region_Light");
                root.transform.SetParent(relays[index].transform, false);
                root.transform.localPosition = Vector3.up * 2.5f;
                Light light = root.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.35f, 1f, 0.8f);
                light.range = 10f;
                light.intensity = 0f;
                light.shadows = LightShadows.None;
                restoredLights[index] = light;
            }
        }

        // 기존 검수된 경보등 앵커 중 관찰자와 가장 가까운 지점에 환경 스파크를 배치합니다.
        public Vector3 NearestAlarmPosition(Vector3 observer)
        {
            Vector3 nearest = observer + Vector3.forward * 4f;
            float distance = float.PositiveInfinity;
            if (alarmLights != null) foreach (Light light in alarmLights)
            {
                if (light == null) continue;
                float candidate = (light.transform.position - observer).sqrMagnitude;
                if (candidate >= distance) continue;
                distance = candidate;
                nearest = light.transform.position;
            }
            return nearest;
        }

        // 에디터 제작 도구가 미션과 비상등 참조를 연결하게 합니다.
        public void Configure(MissionDirector director, Light[] lights)
        {
            missionDirector = director;
            alarmLights = lights;
            DisableAlarmShadows();
        }

        // 장식용 Point Light의 6면 shadow map 생성을 끄고 방향광 그림자는 그대로 유지합니다.
        private void DisableAlarmShadows()
        {
            if (alarmLights == null)
                return;
            for (int index = 0; index < alarmLights.Length; index++)
            {
                if (alarmLights[index] != null)
                    alarmLights[index].shadows = LightShadows.None;
            }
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
