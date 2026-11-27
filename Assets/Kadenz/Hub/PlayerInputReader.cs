using UnityEngine;
using UnityEngine.InputSystem;

namespace Kadenz.Hub
{
    /// <summary>
    /// Reads the "Crew" action map. Keyboard and gamepad bindings are active at the same time,
    /// and devices can be plugged in or out while playing.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _actions;

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _dash;
        private InputAction _interact;
        private bool _active;

        public Vector2 Move => _active ? _move.ReadValue<Vector2>() : Vector2.zero;
        public bool DashPressed => _active && _dash.WasPressedThisFrame();
        public bool InteractPressed => _active && _interact.WasPressedThisFrame();

        private void Awake()
        {
            _map = _actions.FindActionMap("Crew", throwIfNotFound: true);
            _move = _map.FindAction("Move", throwIfNotFound: true);
            _dash = _map.FindAction("Dash", throwIfNotFound: true);
            _interact = _map.FindAction("Interact", throwIfNotFound: true);
        }

        /// <summary>Only the locally owned player reads input.</summary>
        public void SetActive(bool active)
        {
            // The action asset is shared by all player instances, so only touch the map when this
            // reader's own state changes; a remote player's reader must never disable it.
            if (_active == active) return;
            _active = active;
            if (active) _map.Enable();
            else _map.Disable();
        }

        private void OnDisable()
        {
            if (_active) SetActive(false);
        }
    }
}
