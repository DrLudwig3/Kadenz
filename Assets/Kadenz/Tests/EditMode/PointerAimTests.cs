using Kadenz.Hub;
using NUnit.Framework;
using UnityEngine;

namespace Kadenz.Tests.EditMode
{
    public class PointerAimTests
    {
        private static readonly Vector3 CameraPosition = new Vector3(0f, 10f, -7f);

        private static Ray RayTo(Vector3 floorPoint) => new Ray(CameraPosition, floorPoint - CameraPosition);

        [TestCase(3f, 0f)]
        [TestCase(-2f, 2f)]
        [TestCase(0f, -4f)]
        public void PointsFromThePlayerToTheFloorUnderTheCursor(float x, float z)
        {
            var player = new Vector3(1f, 0f, 1f);
            var offset = new Vector3(x, 0f, z);

            Assert.That(PointerAim.TryGetDirection(RayTo(player + offset), player, out var direction), Is.True);
            Assert.That(Vector3.Distance(direction, offset.normalized), Is.LessThan(1e-3f));
        }

        [Test]
        public void CursorOnThePlayer_GivesNoDirection()
        {
            var player = new Vector3(1f, 0f, 1f);
            Assert.That(PointerAim.TryGetDirection(RayTo(player), player, out _), Is.False);
        }

        [Test]
        public void CursorAboveTheHorizon_GivesNoDirection()
        {
            Assert.That(PointerAim.TryGetDirection(new Ray(CameraPosition, new Vector3(0f, 0.2f, 1f)), Vector3.zero, out _), Is.False);
        }
    }
}
