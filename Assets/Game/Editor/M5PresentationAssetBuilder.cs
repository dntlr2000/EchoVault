using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CodexRemix1.Game.Editor
{
    public static class M5PresentationAssetBuilder
    {
        private const string ArtRoot = "Assets/Game/Art/M5";
        private const string ResourceRoot = "Assets/Game/Resources/Presentation/M5";
        private const int SampleRate = 44100;
        private const double LoopSeconds = 20d;
        private static readonly int[] Roots = { 45, 41, 48, 43 };
        private static readonly int[] PadIntervals = { 0, 7, 12, 15 };
        private static readonly int[] Melody = { 0, 7, 12, 15, 7, 12, 19, 12 };

        // 외부 검증 사본에서 원본 합성 음원·공유 VFX 재질·연출 프로파일을 재현 가능하게 생성합니다.
        public static void Build()
        {
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            if (!project.StartsWith("E:\\CodexValidation\\", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("M5 asset generation must run in an external E:\\CodexValidation copy.");
            Directory.CreateDirectory(ArtRoot + "/Audio");
            Directory.CreateDirectory(ArtRoot + "/Materials");
            Directory.CreateDirectory(ResourceRoot);
            WriteWave(ArtRoot + "/Audio/M5_Exploration.wav", LoopSeconds, 2, ExplorationSample);
            WriteWave(ArtRoot + "/Audio/M5_Alarm.wav", LoopSeconds, 2, AlarmSample);
            foreach (MissionCue cue in Enum.GetValues(typeof(MissionCue)))
            {
                if (MissionAudioController.IsSynthesizedCue(cue)) continue;
                WriteWave(ArtRoot + "/Audio/M5_" + cue + ".wav", CueDuration(cue), 1,
                    (time, channel) => CueSample(cue, time));
            }
            CreateParticleTexture();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string path in Directory.GetFiles(ArtRoot + "/Audio", "*.wav")) ConfigureAudio(path.Replace('\\', '/'));
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtRoot + "/Materials/M5_SoftParticle.png");
            Material beam = CreateMaterial("M5_Beam", null);
            Material particle = CreateMaterial("M5_SoftParticle", texture);
            string profilePath = ResourceRoot + "/EchoVault_M5_Presentation.asset";
            var profile = AssetDatabase.LoadAssetAtPath<MissionPresentationProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<MissionPresentationProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            profile.beamMaterial = beam;
            profile.particleMaterial = particle;
            profile.explorationLoop = AssetDatabase.LoadAssetAtPath<AudioClip>(ArtRoot + "/Audio/M5_Exploration.wav");
            profile.alarmLoop = AssetDatabase.LoadAssetAtPath<AudioClip>(ArtRoot + "/Audio/M5_Alarm.wav");
            MissionCue[] cues = ((MissionCue[])Enum.GetValues(typeof(MissionCue)))
                .Where(cue => !MissionAudioController.IsSynthesizedCue(cue)).ToArray();
            profile.sounds = new MissionPresentationProfile.CueSound[cues.Length];
            for (int index = 0; index < cues.Length; index++)
            {
                MissionCue cue = cues[index];
                profile.sounds[index] = new MissionPresentationProfile.CueSound
                {
                    cue = cue,
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ArtRoot + "/Audio/M5_" + cue + ".wav"),
                    gain = cue == MissionCue.TurretWarning ? 0.5f : cue == MissionCue.Pulse ? 0.65f : 0.6f
                };
            }
            profile.effectPoolSize = 32;
            profile.voicePoolSize = 16;
            profile.endingDuration = 24f;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[M5-ASSETS] 2 synchronized 20s music loops, " + cues.Length +
                " original SFX, 2 URP materials, bounded presentation profile generated.");
        }

        // 승인된 URP 파티클 셰이더로 알파·정점색을 사용하는 투명 공유 재질을 생성합니다.
        private static Material CreateMaterial(string name, Texture2D texture)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) throw new InvalidOperationException("URP particle shader is missing.");
            string path = ArtRoot + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
            material.shader = shader;
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_ColorMode", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            if (texture != null) material.SetTexture("_BaseMap", texture);
            EditorUtility.SetDirty(material);
            return material;
        }

        // 코드 기반 방사형 알파를 만들어 외부 이미지 없이 부드러운 스파크·증기 입자를 제공합니다.
        private static void CreateParticleTexture()
        {
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float radius = new Vector2((x - 31.5f) / 31.5f, (y - 31.5f) / 31.5f).magnitude;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - radius), 2f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            texture.Apply();
            File.WriteAllBytes(ArtRoot + "/Materials/M5_SoftParticle.png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        // 16비트 PCM 원본을 정규화하고 양 끝의 짧은 페이드로 클릭·클리핑을 방지합니다.
        private static void WriteWave(string path, double seconds, int channels, Func<double, int, double> sample)
        {
            int frames = (int)Math.Round(seconds * SampleRate);
            var values = new float[frames * channels];
            double peak = 0d;
            for (int frame = 0; frame < frames; frame++) for (int channel = 0; channel < channels; channel++)
            {
                double time = frame / (double)SampleRate;
                double fade = Math.Min(1d, Math.Min(time / 0.006d, (seconds - time) / 0.016d));
                double value = sample(time, channel) * fade;
                values[frame * channels + channel] = (float)value;
                peak = Math.Max(peak, Math.Abs(value));
            }
            if (peak <= 0d || double.IsNaN(peak)) throw new InvalidOperationException("Synthesized audio is silent or invalid: " + path);
            double gain = 0.65d / Math.Max(0.1d, peak);
            using (var stream = File.Create(path))
            using (var writer = new BinaryWriter(stream, Encoding.ASCII))
            {
                int bytes = values.Length * 2;
                writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + bytes);
                writer.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
                writer.Write((short)1); writer.Write((short)channels); writer.Write(SampleRate);
                writer.Write(SampleRate * channels * 2); writer.Write((short)(channels * 2)); writer.Write((short)16);
                writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write(bytes);
                foreach (float value in values) writer.Write((short)Math.Round(Math.Max(-0.99d, Math.Min(0.99d, value * gain)) * 32767d));
            }
        }

        // 96 BPM·8마디의 A단조 패드와 희미한 아르페지오를 스테레오 탐사 루프로 합성합니다.
        private static double ExplorationSample(double time, int channel)
        {
            int chord = (int)(time / 5d) % 4;
            double local = time % 5d;
            double envelope = Math.Sin(Math.PI * local / 5d);
            double root = Note(Roots[chord]);
            double pad = 0d;
            foreach (int interval in PadIntervals)
            {
                double frequency = root * Math.Pow(2d, interval / 12d);
                pad += Math.Sin(time * frequency * Math.PI * 2d + channel * 0.16d) * 0.075d;
                pad += Math.Sin(time * frequency * 2.003d * Math.PI * 2d) * 0.013d;
            }
            double stepTime = time % 0.625d;
            double note = Note(Roots[chord] + 24 + Melody[(int)(time / 0.625d) % Melody.Length]);
            double pluck = Math.Sin(time * note * Math.PI * 2d) * Math.Exp(-stepTime * 6d) * 0.036d;
            double sub = Math.Sin(time * root * Math.PI) * 0.045d;
            return (pad + sub) * envelope + pluck * (channel == 0 ? 0.85d : 1d);
        }

        // 같은 템포의 저음 펄스·킥·하이햇으로 탐사 레이어 위에 얹을 경보 리듬을 합성합니다.
        private static double AlarmSample(double time, int channel)
        {
            const double beat = 0.625d;
            double withinBeat = time % beat;
            double kick = Math.Sin(2d * Math.PI * (45d * withinBeat + 2d * (1d - Math.Exp(-withinBeat * 30d)))) *
                Math.Exp(-withinBeat * 18d) * 0.35d;
            double hatTime = time % (beat / 2d);
            double noise = Noise((int)(time * SampleRate) + channel * 831);
            double hat = noise * Math.Exp(-hatTime * 90d) * 0.055d;
            double snare = ((int)(time / beat) % 2 == 1 ? noise * Math.Exp(-withinBeat * 28d) * 0.13d : 0d);
            double root = Note(Roots[(int)(time / 5d) % 4] - 12);
            double pulseTime = time % (beat / 2d);
            double bass = (Math.Sin(time * root * Math.PI * 2d) + Math.Sin(time * root * Math.PI * 4d) * 0.2d) *
                Math.Exp(-pulseTime * 8d) * 0.16d;
            return kick + hat + snare + bass;
        }

        // 행동별 짧은 원본 신호 길이를 지정하고 엔딩 서명만 길게 남깁니다.
        private static double CueDuration(MissionCue cue)
        {
            switch (cue)
            {
                case MissionCue.ReleaseEnding:
                case MissionCue.DestroyEnding: return 3d;
                case MissionCue.RelayRestored:
                case MissionCue.CoreAcquired:
                case MissionCue.Extraction: return 1.8d;
                case MissionCue.Failure: return 1.4d;
                case MissionCue.PowerCellBurst: return 0.9d;
                case MissionCue.UiConfirm: return 0.16d;
                case MissionCue.NoraMessage: return 0.24d;
                default: return 0.5d;
            }
        }

        // 서로 구별되는 음높이·노이즈·화음을 사용해 주요 행동의 원본 효과음을 합성합니다.
        private static double CueSample(MissionCue cue, double time)
        {
            double duration = CueDuration(cue);
            double p = time / duration;
            double decay = Math.Exp(-p * 5d);
            double tone = 0d;
            switch (cue)
            {
                case MissionCue.Pulse:
                    tone = Math.Sin(2d * Math.PI * (920d * time - 550d * time * time)) * decay;
                    break;
                case MissionCue.TurretShot:
                    tone = (Math.Sin(2d * Math.PI * (190d * time - 80d * time * time)) * 0.7d + Noise((int)(time * SampleRate)) * 0.3d) * decay;
                    break;
                case MissionCue.PowerCellBurst:
                case MissionCue.Impact:
                case MissionCue.PlayerHit:
                    tone = (Noise((int)(time * SampleRate)) * 0.55d + Math.Sin(time * Math.PI * 2d * (cue == MissionCue.PowerCellBurst ? 55d : 110d)) * 0.45d) * decay;
                    break;
                case MissionCue.Scan:
                case MissionCue.Dash:
                    tone = Math.Sin(2d * Math.PI * (280d * time + 750d * time * time)) * Math.Sin(Math.PI * p) * decay;
                    break;
                case MissionCue.Failure:
                case MissionCue.DestroyEnding:
                    tone = (Math.Sin(time * Note(45) * Math.PI * 2d) + Math.Sin(time * Note(48) * Math.PI * 2d) * 0.5d +
                        Math.Sin(time * Note(52) * Math.PI * 2d) * 0.3d) * Math.Sin(Math.PI * p) * (1d - p);
                    break;
                case MissionCue.UiConfirm:
                case MissionCue.NoraMessage:
                case MissionCue.TurretWarning:
                    double frequency = cue == MissionCue.TurretWarning ? 380d : cue == MissionCue.UiConfirm ? 880d : 660d;
                    tone = Math.Sin(time * frequency * Math.PI * 2d) * Math.Exp(-p * 8d) * 0.7d;
                    break;
                default:
                    int offset = cue == MissionCue.CoreAcquired ? 3 : cue == MissionCue.RelayRestored ? 0 : 7;
                    int[] chord = { 57 + offset, 64 + offset, 69 + offset };
                    for (int index = 0; index < chord.Length; index++)
                    {
                        double local = Math.Max(0d, time - index * 0.13d);
                        if (local > 0d) tone += Math.Sin(local * Note(chord[index]) * Math.PI * 2d) * Math.Exp(-local * 2.8d) * 0.32d;
                    }
                    break;
            }
            return tone;
        }

        // MIDI 음높이를 순수 함수로 변환해 생성 환경과 관계없이 같은 조율을 사용합니다.
        private static double Note(int midi)
        {
            return 440d * Math.Pow(2d, (midi - 69d) / 12d);
        }

        // 파일 생성용 결정적 잡음을 사용하며 Unity 전역 난수나 외부 음원에 의존하지 않습니다.
        private static double Noise(int index)
        {
            uint value = unchecked((uint)index * 747796405u + 2891336453u);
            value = ((value >> (int)((value >> 28) + 4)) ^ value) * 277803737u;
            value = (value >> 22) ^ value;
            return (value & 0xffffffu) / 8388607.5d - 1d;
        }

        // 짧은 효과음은 PCM 메모리 로드, 음악은 압축 메모리 로드로 설정해 임무 중 디스크 의존을 줄입니다.
        private static void ConfigureAudio(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new InvalidOperationException("Audio importer missing: " + path);
            bool music = path.EndsWith("_Exploration.wav", StringComparison.Ordinal) || path.EndsWith("_Alarm.wav", StringComparison.Ordinal);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = 0.8f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = !music;
            importer.loadInBackground = false;
            importer.SaveAndReimport();
        }
    }
}
