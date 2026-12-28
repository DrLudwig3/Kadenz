using Kadenz.Content;
using Kadenz.Core.Sequences;
using Kadenz.Hub;
using Unity.Netcode;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>Makes a carriable item (<see cref="CrewCan"/>) a token: which one it is, set by the host.</summary>
    public sealed class CrewToken : NetworkBehaviour
    {
        [Tooltip("Most horizontal speed (m/s) a token keeps when it lands or hits something.")]
        [SerializeField, Min(0f)] private float _landingSpeed = 0.6f;
        [Tooltip("How quickly (m/s²) a token comes to rest while it touches something.")]
        [SerializeField, Min(0f)] private float _groundBraking = 6f;
        [SerializeField] private TokenFace _face;
        [SerializeField] private AbilityLibrary _library;

        private readonly NetworkVariable<byte> _symbol = new NetworkVariable<byte>((byte)TokenDefinition.Empty);

        public char Symbol => (char)_symbol.Value;

        internal void HostSetSymbol(char symbol) => _symbol.Value = (byte)symbol;

        public override void OnNetworkSpawn()
        {
            _symbol.OnValueChanged += OnSymbolChanged;
            Refresh();
        }

        public override void OnNetworkDespawn() => _symbol.OnValueChanged -= OnSymbolChanged;

        private void OnSymbolChanged(byte previous, byte current) => Refresh();

        private void Refresh() => _face.Show(Symbol, _library.ColorOf(Symbol));

        // Tokens are blocks: a thrown one stays about where it lands instead of rolling off a catwalk.
        private void OnCollisionEnter() => Slide(_landingSpeed);

        private void OnCollisionStay() => Slide(Mathf.Infinity);

        /// <summary>Brakes the token while it touches something, from at most <paramref name="maxSpeed"/>.</summary>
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
