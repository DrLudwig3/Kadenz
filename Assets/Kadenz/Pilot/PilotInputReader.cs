using Kadenz.Core;
using Kadenz.Core.Pilot;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kadenz.Pilot
{
    /// <summary>Reads the "Pilot" action map (mouse + keyboard and gamepad at the same time).</summary>
    public sealed class PilotInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _actions;

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _primary;
        private InputAction _secondary;
        private InputAction _special;
        private InputAction _changeSeat;

        public bool ChangeSeatPressed => _changeSeat.WasPressedThisFrame();

        public PilotInput Read()
        {
            var move = _move.ReadValue<Vector2>();
            return new PilotInput
            {
                Move = new Vec2(move.x, move.y),
                Primary = _primary.IsPressed(),
                Secondary = _secondary.IsPressed(),
                Special = _special.IsPressed(),
            };
        }

        private void Awake()
        {
            _map = _actions.FindActionMap("Pilot", throwIfNotFound: true);
            _move = _map.FindAction("Move", throwIfNotFound: true);
            _primary = _map.FindAction("Primary", throwIfNotFound: true);
            _secondary = _map.FindAction("Secondary", throwIfNotFound: true);
            _special = _map.FindAction("Special", throwIfNotFound: true);
            _changeSeat = _map.FindAction("ChangeSeat", throwIfNotFound: true);
        }

        private void OnEnable() => _map.Enable();

        private void OnDisable() => _map.Disable();
    }
}
