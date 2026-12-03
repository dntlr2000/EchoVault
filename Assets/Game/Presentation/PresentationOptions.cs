using System;
using UnityEngine;

namespace CodexRemix1.Game
{
    [Serializable]
    public struct PresentationOptions
    {
        public float masterVolume;
        public float musicVolume;
        public float effectsVolume;
        public float cameraFeedback;
        public float effectIntensity;
        public bool reduceFlashes;
        public bool showControls;

        public static PresentationOptions Default => new PresentationOptions
        {
            masterVolume = 0.8f, musicVolume = 0.45f, effectsVolume = 0.8f,
            cameraFeedback = 0.5f, effectIntensity = 0.8f, reduceFlashes = false, showControls = true
        };

        // 옵션 값을 허용 범위로 제한하고 NaN 입력도 기본값으로 복구합니다.
        public PresentationOptions Sanitized()
        {
            PresentationOptions copy = this;
            copy.masterVolume = SafeUnit(masterVolume, Default.masterVolume);
            copy.musicVolume = SafeUnit(musicVolume, Default.musicVolume);
            copy.effectsVolume = SafeUnit(effectsVolume, Default.effectsVolume);
            copy.cameraFeedback = SafeUnit(cameraFeedback, Default.cameraFeedback);
            copy.effectIntensity = SafeUnit(effectIntensity, Default.effectIntensity);
            return copy;
        }

        // 유한한 정규화 옵션만 받아 GPU·AudioSource에 잘못된 값이 전달되지 않게 합니다.
        private static float SafeUnit(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value);
        }
    }

    public static class MissionUiLayout
    {
        public static float Scale => Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), 0.4f, 1.5f);
        public static float Width => Screen.width / Scale;
        public static float Height => Screen.height / Scale;
        public static Rect EscapeStatus => new Rect(434f, 18f, Mathf.Max(250f, Width - 948f), 106f);
        // 일시 알림과 상호작용 안내가 동시에 떠도 서로 가리지 않는 공통 영역입니다.
        public static Rect FeedbackBanner => new Rect((Width - 500f) * 0.5f, Height - 184f, 500f, 48f);
        public static Rect InteractionPrompt => new Rect((Width - 360f) * 0.5f, Height - 122f, 360f, 40f);
        public static float ObjectiveMarkerMaximumY => FeedbackBanner.yMin - 46f;

        // IMGUI와 UI Toolkit이 공유하는 가상 화면 크기의 배율 행렬을 만듭니다.
        public static Matrix4x4 Matrix()
        {
            return Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
        }
    }
}
