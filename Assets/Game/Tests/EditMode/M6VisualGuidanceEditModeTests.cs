using NUnit.Framework;
using UnityEngine;

namespace CodexRemix1.Game.Tests.EditMode
{
    public sealed class M6VisualGuidanceEditModeTests
    {
        // 기존 카메라 수평 거리가 3m 셀의 3.01m 벽 상단을 가리는 경우 안전 거리로 줄어드는지 검증합니다.
        [Test]
        public void CameraOffset_IsClampedAboveNominalWall()
        {
            Vector3 desired = new Vector3(0f, 18f, -14f);
            Vector3 safe = TopDownCameraController.ClampViewOffsetForWallClearance(
                desired,
                3f,
                3.01f,
                1.1f,
                0.4f);

            Assert.That(new Vector2(safe.x, safe.z).magnitude, Is.LessThan(new Vector2(desired.x, desired.z).magnitude));
            float height = TopDownCameraController.CalculateSightlineHeight(safe, 1.1f, 1.5f);
            Assert.That(height, Is.GreaterThanOrEqualTo(3.409f));
        }

        // 목표 벡터가 화면 좌표계의 여덟 방향과 중앙 표식으로 안정적으로 변환되는지 검증합니다.
        [TestCase(0f, -1f, "↑")]
        [TestCase(1f, -1f, "↗")]
        [TestCase(1f, 0f, "→")]
        [TestCase(1f, 1f, "↘")]
        [TestCase(0f, 1f, "↓")]
        [TestCase(-1f, 1f, "↙")]
        [TestCase(-1f, 0f, "←")]
        [TestCase(-1f, -1f, "↖")]
        [TestCase(0f, 0f, "◎")]
        public void ObjectiveDirectionGlyph_MapsScreenDirection(float x, float y, string expected)
        {
            Assert.That(MissionHUD.GetDirectionGlyph(new Vector2(x, y)), Is.EqualTo(expected));
        }
    }
}
