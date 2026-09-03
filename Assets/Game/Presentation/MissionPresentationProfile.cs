using System;
using UnityEngine;

namespace CodexRemix1.Game
{
    [CreateAssetMenu(menuName = "Echo Vault/Presentation Profile")]
    public sealed class MissionPresentationProfile : ScriptableObject
    {
        [Serializable]
        public sealed class CueSound
        {
            public MissionCue cue;
            public AudioClip clip;
            [Range(0f, 1f)] public float gain = 0.6f;
        }

        public Material beamMaterial;
        public Material particleMaterial;
        public AudioClip explorationLoop;
        public AudioClip alarmLoop;
        public CueSound[] sounds = Array.Empty<CueSound>();
        [Range(8, 64)] public int effectPoolSize = 32;
        [Range(4, 24)] public int voicePoolSize = 16;
        [Range(20f, 30f)] public float endingDuration = 24f;

        // 설치된 M5 연출 자산이 실제 Player에 포함되지 않았으면 명확히 실패합니다.
        public static MissionPresentationProfile LoadRequired()
        {
            var profile = Resources.Load<MissionPresentationProfile>("Presentation/M5/EchoVault_M5_Presentation");
            if (profile == null || profile.beamMaterial == null || profile.particleMaterial == null ||
                profile.explorationLoop == null || profile.alarmLoop == null)
                throw new InvalidOperationException("M5 presentation resources are missing or incomplete.");
            return profile;
        }

        // 지정 신호에 대응하는 저작된 사운드를 찾아 반환합니다.
        public CueSound FindSound(MissionCue cue)
        {
            foreach (CueSound sound in sounds)
                if (sound != null && sound.cue == cue) return sound;
            return null;
        }
    }
}
