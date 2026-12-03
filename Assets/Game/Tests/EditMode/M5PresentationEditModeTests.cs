using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CodexRemix1.Game.Tests.EditMode
{
    public sealed class M5PresentationEditModeTests
    {
        // Resources의 연출 자산이 모든 신호·풀 예산·24초 엔딩을 빠짐없이 제공하는지 검사합니다.
        [Test]
        public void PresentationProfile_ContainsEveryCueAndBoundedBudgets()
        {
            MissionPresentationProfile profile = MissionPresentationProfile.LoadRequired();
            Assert.That(profile.effectPoolSize, Is.EqualTo(32));
            Assert.That(profile.voicePoolSize, Is.EqualTo(16));
            Assert.That(profile.endingDuration, Is.EqualTo(24f));
            MissionCue[] authoredCues = ((MissionCue[])Enum.GetValues(typeof(MissionCue)))
                .Where(cue => !MissionAudioController.IsSynthesizedCue(cue)).ToArray();
            Assert.That(profile.sounds.Length, Is.EqualTo(authoredCues.Length));
            Assert.That(profile.sounds.Select(sound => sound.cue).Distinct().Count(), Is.EqualTo(profile.sounds.Length));
            foreach (MissionCue cue in authoredCues)
            {
                MissionPresentationProfile.CueSound sound = profile.FindSound(cue);
                Assert.That(sound, Is.Not.Null, cue.ToString());
                Assert.That(sound.clip, Is.Not.Null, cue.ToString());
                Assert.That(sound.clip.length, Is.InRange(0.1f, 3.1f));
                Assert.That(sound.gain, Is.InRange(0.1f, 1f));
            }
        }

        // 두 음악 레이어가 같은 길이·채널·샘플 수로 동기 재생 가능한 원본인지 검사합니다.
        [Test]
        public void MusicLoops_HaveMatchingTwentySecondStereoTiming()
        {
            MissionPresentationProfile profile = MissionPresentationProfile.LoadRequired();
            AudioClip exploration = profile.explorationLoop;
            AudioClip alarm = profile.alarmLoop;
            Assert.That(exploration.length, Is.EqualTo(20f).Within(0.01f));
            Assert.That(alarm.length, Is.EqualTo(exploration.length).Within(0.01f));
            Assert.That(exploration.samples, Is.EqualTo(alarm.samples));
            Assert.That(exploration.channels, Is.EqualTo(2));
            Assert.That(alarm.channels, Is.EqualTo(2));
            Assert.That(exploration.frequency, Is.EqualTo(44100));
            foreach (AudioClip clip in new[] { exploration, alarm })
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.CompressedInMemory));
                Assert.That(importer.loadInBackground, Is.False);
            }
        }

        // 투명 효과가 URP·정점색·깊이 비쓰기 계약을 사용하고 분홍색 fallback에 의존하지 않는지 검사합니다.
        [Test]
        public void VfxMaterials_UseTransparentUrpWithoutDepthWrites()
        {
            MissionPresentationProfile profile = MissionPresentationProfile.LoadRequired();
            foreach (Material material in new[] { profile.beamMaterial, profile.particleMaterial })
            {
                Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Particles/Unlit"));
                Assert.That(material.GetFloat("_ZWrite"), Is.Zero);
                Assert.That(material.GetFloat("_Surface"), Is.EqualTo(1f));
                Assert.That(material.renderQueue, Is.EqualTo(3000));
                Assert.That(material.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"), Is.True);
            }
            Assert.That(profile.particleMaterial.GetTexture("_BaseMap"), Is.Not.Null);
        }

        // 손상되거나 범위를 벗어난 옵션이 전역 시간·오디오·카메라에 전파되지 않도록 정규화를 검사합니다.
        [Test]
        public void Options_ClampFiniteValuesAndReplaceNonFiniteValues()
        {
            PresentationOptions options = PresentationOptions.Default;
            options.masterVolume = float.NaN;
            options.musicVolume = -10f;
            options.effectsVolume = 5f;
            options.cameraFeedback = float.PositiveInfinity;
            options.effectIntensity = float.NegativeInfinity;
            options.reduceFlashes = true;
            options = options.Sanitized();
            Assert.That(options.masterVolume, Is.EqualTo(PresentationOptions.Default.masterVolume));
            Assert.That(options.musicVolume, Is.Zero);
            Assert.That(options.effectsVolume, Is.EqualTo(1f));
            Assert.That(options.cameraFeedback, Is.EqualTo(PresentationOptions.Default.cameraFeedback));
            Assert.That(options.effectIntensity, Is.EqualTo(PresentationOptions.Default.effectIntensity));
            Assert.That(options.reduceFlashes, Is.True);
        }

        // 결과 화면 시간 표기가 음수·분 경계에서도 일관되게 표시되는지 검사합니다.
        [TestCase(-1f, "00:00")]
        [TestCase(59.9f, "00:59")]
        [TestCase(420f, "07:00")]
        [TestCase(600f, "10:00")]
        public void RunTime_FormatsWholeMinutesAndSeconds(float seconds, string expected)
        {
            Assert.That(MissionHUD.FormatTime(seconds), Is.EqualTo(expected));
        }

        // 서비스가 없는 빈 객체에서 공개 검증 계약이 성공 스냅샷을 만들어내지 않는지 검사합니다.
        [Test]
        public void VerificationFacade_FailsClosedWithoutSceneServices()
        {
            var root = new GameObject("M6_MissingServices_Test");
            try
            {
                GameVerificationFacade facade = root.AddComponent<GameVerificationFacade>();
                Assert.Throws<InvalidOperationException>(() => facade.Capture());
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
