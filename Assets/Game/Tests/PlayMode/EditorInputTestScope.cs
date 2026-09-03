using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CodexRemix1.Game.Tests.PlayMode
{
    internal sealed class EditorInputTestScope : IDisposable
    {
        private readonly InputSettings.BackgroundBehavior previousBackground;
        private readonly bool previousRunInBackground;
#if UNITY_EDITOR
        private readonly InputSettings.EditorInputBehaviorInPlayMode previousEditorBehavior;
#endif

        // 배치 Editor에서도 검증용 가상 장치 입력을 Game View로 전달하고 기존 사용자 설정은 저장합니다.
        public EditorInputTestScope()
        {
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousRunInBackground = Application.runInBackground;
#if UNITY_EDITOR
            previousEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;
        }

        // 테스트 성공·실패와 관계없이 변경한 런타임 입력 설정만 원래 값으로 복원합니다.
        public void Dispose()
        {
            InputSystem.settings.backgroundBehavior = previousBackground;
            Application.runInBackground = previousRunInBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorBehavior;
#endif
        }
    }
}
