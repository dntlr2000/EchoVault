using System;
using UnityEngine;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class MissionAudioController : MonoBehaviour
    {
        private MissionPresentationProfile profile;
        private AudioSource exploration;
        private AudioSource alarm;
        private AudioClip escapePulseClip;
        private AudioSource[] voices;
        private float[] voiceGains;
        private float[] voiceEndsAt;
        private int nextVoice;
        private MissionDirector mission;
        private float alarmBlend;
        private float endingBlend;
        private PresentationOptions options = PresentationOptions.Default;

        public bool IsReady => profile != null && exploration != null && alarm != null && voices != null;
        public float AlarmBlend => alarmBlend;
        public int Capacity => voices != null ? voices.Length : 0;
        public int CueCount { get; private set; }
        public int ActiveVoices
        {
            get
            {
                int count = 0;
                if (voices != null) foreach (AudioSource voice in voices) if (voice.isPlaying) count++;
                return count;
            }
        }
        public float ExplorationVolume => exploration != null ? exploration.volume : 0f;
        public float AlarmVolume => alarm != null ? alarm.volume : 0f;
        public bool MusicLoopsPlaying => exploration != null && alarm != null && exploration.isPlaying && alarm.isPlaying;

        // 음악 두 레이어와 제한된 동시 효과음 풀을 만들고 클립은 공유 자산으로 유지합니다.
        public void Configure(MissionPresentationProfile value)
        {
            if (profile != null) throw new InvalidOperationException("Audio pool is already configured.");
            profile = value != null ? value : throw new ArgumentNullException(nameof(value));
            escapePulseClip = CreateEscapePulse();
            exploration = CreateSource("M5_Music_Exploration", false);
            alarm = CreateSource("M5_Music_Alarm", false);
            exploration.loop = alarm.loop = true;
            exploration.priority = alarm.priority = 64;
            exploration.clip = profile.explorationLoop;
            alarm.clip = profile.alarmLoop;
            voices = new AudioSource[Mathf.Clamp(value.voicePoolSize, 4, 24)];
            voiceGains = new float[voices.Length];
            voiceEndsAt = new float[voices.Length];
            for (int index = 0; index < voices.Length; index++)
                voices[index] = CreateSource("M5_Voice_" + index.ToString("00"), true);
        }

        // 탐사·경보 루프를 동일 DSP 시간에 시작해 상태 전환 시 박자가 끊기지 않게 합니다.
        private void Start()
        {
            mission = MissionDirector.Instance;
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented += PlayCue;
            if (GameSessionController.Instance != null)
            {
                GameSessionController.Instance.OptionsChanged += ApplyOptions;
                ApplyOptions(GameSessionController.Instance.Options);
            }
            if (!IsReady) throw new InvalidOperationException("M5 audio was not configured.");
            double start = AudioSettings.dspTime + 0.1d;
            exploration.volume = options.masterVolume * options.musicVolume * 0.55f;
            alarm.volume = 0f;
            exploration.PlayScheduled(start);
            alarm.PlayScheduled(start);
        }

        // 사건 구독과 소유 AudioSource만 정리하며 AudioListener 전역 볼륨은 변경하지 않습니다.
        private void OnDestroy()
        {
            if (MissionFeedback.Instance != null) MissionFeedback.Instance.Presented -= PlayCue;
            if (GameSessionController.Instance != null) GameSessionController.Instance.OptionsChanged -= ApplyOptions;
            if (escapePulseClip != null) Destroy(escapePulseClip);
        }

        // 경보는 1.5초 교차 전환하고 엔딩에서는 음악 밀도를 낮춰 자막의 여운을 남깁니다.
        private void Update()
        {
            if (!IsReady) return;
            bool alert = mission != null && (mission.Phase == MissionPhase.AlarmEscape || mission.Phase == MissionPhase.FinalChoice);
            alarmBlend = Mathf.MoveTowards(alarmBlend, alert ? 1f : 0f, Time.deltaTime / 1.5f);
            endingBlend = Mathf.MoveTowards(endingBlend, mission != null && mission.Phase == MissionPhase.Completed ? 1f : 0f, Time.deltaTime / 3f);
            float music = options.masterVolume * options.musicVolume * 0.55f * Mathf.Lerp(1f, 0.45f, endingBlend);
            EscapeUrgency urgency = mission != null && mission.Escape != null ? mission.Escape.Snapshot.Urgency : EscapeUrgency.None;
            float tension = urgency == EscapeUrgency.Critical ? 0.25f : urgency == EscapeUrgency.Warning ? 0.15f : 0f;
            exploration.volume = music * Mathf.Lerp(1f, 0.6f - tension, alarmBlend);
            alarm.volume = music * alarmBlend * (0.8f + tension);
            UpdateVoiceHeadroom();
        }

        // 성공한 사건의 효과음을 재사용 음원으로 재생하고 통신·UI만 공간 감쇠와 정지에서 제외합니다.
        private void PlayCue(MissionFeedbackEvent feedback)
        {
            if (!IsReady) return;
            MissionPresentationProfile.CueSound sound = profile.FindSound(feedback.Cue);
            bool escapeSignal = IsSynthesizedCue(feedback.Cue);
            if (!escapeSignal && (sound == null || sound.clip == null)) return;
            int index = FindAvailableVoice();
            AudioSource voice = voices[index];
            voice.Stop();
            voice.clip = escapeSignal ? escapePulseClip : sound.clip;
            voice.pitch = feedback.Cue == MissionCue.EscapeWarning ? 0.85f : 1f;
            bool isUi = feedback.Cue == MissionCue.UiConfirm || feedback.Cue == MissionCue.NoraMessage ||
                feedback.Cue == MissionCue.ReleaseEnding || feedback.Cue == MissionCue.DestroyEnding || feedback.Cue == MissionCue.Failure;
            voice.spatialBlend = isUi || escapeSignal ? 0f : 1f;
            voice.ignoreListenerPause = isUi;
            voice.transform.position = feedback.Position;
            voiceGains[index] = escapeSignal ? 0.55f * Mathf.Clamp(feedback.Strength, 0.25f, 1f) : Mathf.Clamp01(sound.gain);
            voiceEndsAt[index] = Time.time + voice.clip.length / voice.pitch;
            voice.volume = 0f;
            voice.Play();
            UpdateVoiceHeadroom();
            CueCount++;
        }

        // 저작 음원과 런타임 합성 신호를 제작 도구·회귀 테스트에서도 같은 기준으로 구분합니다.
        public static bool IsSynthesizedCue(MissionCue cue)
        {
            return cue == MissionCue.EscapeWarning || cue == MissionCue.EscapeTick;
        }

        // 짧고 클릭 없는 시설 경고음을 합성합니다. 반환 클립의 수명은 호출자가 소유합니다.
        public static AudioClip CreateEscapePulse()
        {
            const int sampleRate = 24000;
            var samples = new float[5280];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = Mathf.Min(1f, t / 0.015f) * Mathf.Min(1f, (0.22f - t) / 0.045f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * 880f * t) * envelope * 0.55f;
            }
            AudioClip clip = AudioClip.Create("M9_FacilityPulse", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // 빈 효과음 음원을 우선 사용하고 풀이 가득 찬 경우 순환 교체해 할당량을 지킵니다.
        private int FindAvailableVoice()
        {
            for (int offset = 0; offset < voices.Length; offset++)
            {
                int index = (nextVoice + offset) % voices.Length;
                if (IsVoiceOccupied(index)) continue;
                nextVoice = (index + 1) % voices.Length;
                return index;
            }
            int replaced = nextVoice;
            nextVoice = (nextVoice + 1) % voices.Length;
            return replaced;
        }

        // 모든 효과음에 같은 거리 모델을 적용하고 도플러 변조·자동 재생은 비활성화합니다.
        private AudioSource CreateSource(string sourceName, bool spatial)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 18f;
            source.maxDistance = 48f;
            source.priority = 100;
            return source;
        }

        // 현재 재생 중인 효과음에도 음량 옵션을 즉시 적용하며 음악은 다음 프레임에 부드럽게 갱신합니다.
        private void ApplyOptions(PresentationOptions value)
        {
            options = value;
            UpdateVoiceHeadroom();
        }

        // 동시 효과음 총 게인을 제한해 최대 음량·연쇄 폭발에서도 음악과 합산한 클리핑을 피합니다.
        private void UpdateVoiceHeadroom()
        {
            if (voices == null) return;
            float totalGain = 0f;
            for (int index = 0; index < voices.Length; index++)
                if (IsVoiceOccupied(index)) totalGain += voiceGains[index];
            float budget = 0.45f * options.masterVolume * options.effectsVolume / Mathf.Max(1f, totalGain);
            for (int index = 0; index < voices.Length; index++)
                voices[index].volume = budget * voiceGains[index];
        }

        // 정지된 진행 중 효과음은 보존하되 이미 끝난 클립이 UI 음량 예산을 차지하지 않게 합니다.
        private bool IsVoiceOccupied(int index)
        {
            return voices[index].isPlaying || (AudioListener.pause && !voices[index].ignoreListenerPause && Time.time < voiceEndsAt[index]);
        }
    }
}
