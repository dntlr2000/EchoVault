using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace CodexRemix1.Game.Tests.EditMode
{
    public sealed class InputActionsEditModeTests
    {
        private const string AssetPath = "Assets/InputSystem_Actions.inputactions";

        // 프로젝트 전역 Action Asset이 프로토타입 조작표와 UI 기본 계약을 모두 제공하는지 검증합니다.
        [Test]
        public void ProjectWideActions_MatchPrototypeBindings()
        {
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            Assert.That(actions, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(InputSystem.actions), Is.EqualTo(AssetPath));

            InputActionMap gameplay = actions.FindActionMap("Gameplay", true);
            AssertBinding(gameplay, "Move", "<Keyboard>/w");
            AssertBinding(gameplay, "Move", "<Keyboard>/a");
            AssertBinding(gameplay, "Move", "<Keyboard>/s");
            AssertBinding(gameplay, "Move", "<Keyboard>/d");
            AssertBinding(gameplay, "Aim", "<Mouse>/position");
            AssertBinding(gameplay, "Fire", "<Mouse>/leftButton");
            AssertBinding(gameplay, "Dash", "<Keyboard>/space");
            AssertBinding(gameplay, "Scan", "<Keyboard>/q");
            AssertBinding(gameplay, "Interact", "<Keyboard>/e");
            AssertBinding(gameplay, "Communicate", "<Keyboard>/t");
            AssertBinding(gameplay, "Pause", "<Keyboard>/escape");

            InputActionMap ui = actions.FindActionMap("UI", true);
            AssertBinding(ui, "Submit", "*/{Submit}");
            AssertBinding(ui, "Cancel", "*/{Cancel}");
            AssertBinding(ui, "Point", "<Mouse>/position");
            AssertBinding(ui, "Click", "<Mouse>/leftButton");
            AssertBinding(ui, "MiddleClick", "<Mouse>/middleButton");
            AssertBinding(ui, "RightClick", "<Mouse>/rightButton");
            AssertBinding(ui, "ScrollWheel", "<Mouse>/scroll");
            foreach (string name in new[] { "Navigate", "Point", "Click", "MiddleClick", "RightClick", "ScrollWheel" })
                Assert.That(ui.FindAction(name, true).type, Is.EqualTo(InputActionType.PassThrough), name);
        }

        // 지정 Action이 예상한 실제 장치 경로를 포함하는지 확인합니다.
        private static void AssertBinding(InputActionMap map, string actionName, string expectedPath)
        {
            InputAction action = map.FindAction(actionName, true);
            Assert.That(
                action.bindings.Any(binding => binding.path == expectedPath),
                Is.True,
                actionName + " must bind " + expectedPath);
        }
    }
}
