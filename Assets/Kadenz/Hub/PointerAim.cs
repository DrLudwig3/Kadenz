using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Turns the mouse position into an aim direction on the floor.</summary>
    public static class PointerAim
    {
        // Closer to the player than this, the direction would flip around with tiny mouse movements.
        private const float MinDistance = 0.15f;

        /// <summary>Flat, normalised direction from <paramref name="origin"/> to where <paramref name="ray"/> meets the floor at its height.</summary>
        public static bool TryGetDirection(Ray ray, Vector3 origin, out Vector3 direction)
        {
            direction = Vector3.zero;
            if (!new Plane(Vector3.up, origin).Raycast(ray, out var distance)) return false;
            var offset = ray.GetPoint(distance) - origin;
            offset.y = 0f;
            if (offset.magnitude < MinDistance) return false;
            direction = offset.normalized;
            return true;
        }
    }
}
