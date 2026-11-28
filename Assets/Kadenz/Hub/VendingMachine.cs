using System;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// Hands out a can on every use (endless supply). The host raises <see cref="Used"/>; the network
    /// layer decides whether a can comes out and spawns it at <see cref="DispensePoint"/>.
    /// </summary>
    public sealed class VendingMachine : Interactable
    {
        [SerializeField] private Transform _dispensePoint;
        [SerializeField] private Transform _visual;

        [Header("Look (cosmetic only)")]
        [SerializeField] private float _joltDistance = 0.04f;
        [SerializeField] private float _joltTime = 0.18f;

        private Vector3 _visualRest;
        private float _joltLeft;

        /// <summary>Host only: someone in range pressed Interact. Argument: player id.</summary>
        public event Action<ulong> Used;

        public Transform DispensePoint => _dispensePoint;

        private void Awake() => _visualRest = _visual.localPosition;

        public override void HandleInteractOnHost(ulong playerId) => Used?.Invoke(playerId);

        /// <summary>A short shake of the cabinet when a can drops out (every instance).</summary>
        public void PlayDispenseJolt() => _joltLeft = _joltTime;

        private void Update()
        {
            if (_joltLeft <= 0f) return;
            _joltLeft -= Time.deltaTime;
            var strength = Mathf.Clamp01(_joltLeft / _joltTime);
            var shake = Mathf.Sin(_joltLeft * 90f) * _joltDistance * strength;
            _visual.localPosition = _joltLeft > 0f ? _visualRest + new Vector3(shake, 0f, 0f) : _visualRest;
        }
    }
}
