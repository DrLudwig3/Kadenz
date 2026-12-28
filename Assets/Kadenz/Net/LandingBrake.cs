using Unity.Netcode;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>Keeps a loose item about where it lands, instead of rolling off a catwalk.</summary>
    public sealed class LandingBrake : NetworkBehaviour
    {
        [Tooltip("Most horizontal speed (m/s) the item keeps when it lands or hits something.")]
        [SerializeField, Min(0f)] private float _landingSpeed = 0.6f;
        [Tooltip("How quickly (m/s²) it comes to rest while it touches something.")]
        [SerializeField, Min(0f)] private float _groundBraking = 6f;

        private void OnCollisionEnter() => Slide(_landingSpeed);

        private void OnCollisionStay() => Slide(Mathf.Infinity);

        /// <summary>Brakes the item while it touches something, from at most <paramref name="maxSpeed"/>.</summary>
        private void Slide(float maxSpeed)
        {
            // Only the host simulates loose items.
            if (!IsSpawned || !IsServer || !TryGetComponent(out Rigidbody body) || body.isKinematic) return;
            var velocity = body.linearVelocity;
            var sliding = new Vector2(velocity.x, velocity.z);
            sliding = Vector2.ClampMagnitude(sliding, Mathf.Max(0f, Mathf.Min(maxSpeed, sliding.magnitude) - _groundBraking * Time.fixedDeltaTime));
            body.linearVelocity = new Vector3(sliding.x, maxSpeed < Mathf.Infinity ? Mathf.Min(velocity.y, 0f) : velocity.y, sliding.y);
            body.angularVelocity = Vector3.MoveTowards(body.angularVelocity, Vector3.zero, _groundBraking * 10f * Time.fixedDeltaTime);
        }
    }
}
