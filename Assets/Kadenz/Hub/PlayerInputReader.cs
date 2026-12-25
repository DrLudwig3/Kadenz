using UnityEngine;
using UnityEngine.InputSystem;

namespace Kadenz.Hub
{
    /// <summary>
    /// Reads the "Crew" action map. Keyboard and gamepad bindings are active at the same time,
    /// and devices can be plugged in or out while playing. Remembers the device used last, so
    /// on-screen prompts can show the matching button.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        public const string DashAction = "Dash";
        public const string InteractAction = "Interact";
        public const string UseAction = "Use";
        public const string DropAction = "Drop";
        public const string ThrowAction = "Throw";

        [SerializeField] private InputActionAsset _actions;

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _dash;
        private InputAction _interact;
        private InputAction _use;
        private InputAction _drop;
        private InputAction _throw;
        private bool _active;
        private InputDevice _lastDevice;

        public Vector2 Move => _active ? _move.ReadValue<Vector2>() : Vector2.zero;
        public bool DashPressed => _active && _dash.WasPressedThisFrame();
        public bool InteractPressed => _active && _interact.WasPressedThisFrame();
        public bool UsePressed => _active && _use.WasPressedThisFrame();
        public bool DropPressed => _active && _drop.WasPressedThisFrame();
        public bool ThrowPressed => _active && _throw.WasPressedThisFrame();
        // The held state, not the one-frame release event: a missed event must not leave the player aiming.
        public bool ThrowHeld => _active && _throw.IsPressed();

        /// <summary>True when Throw is operated from the keyboard, so the mouse (if there is one) sets the direction.</summary>
        public bool ThrowUsesPointer => _active && Mouse.current != null && _throw.activeControl?.device is Keyboard;

        /// <summary>Mouse position in screen pixels; only valid while a mouse is connected.</summary>
        public bool TryGetPointerPosition(out Vector2 position)
        {
            var mouse = Mouse.current;
            position = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            return _active && mouse != null;
        }

        private void Awake()
        {
            _map = _actions.FindActionMap("Crew", throwIfNotFound: true);
            _move = _map.FindAction("Move", throwIfNotFound: true);
            _dash = _map.FindAction(DashAction, throwIfNotFound: true);
            _interact = _map.FindAction(InteractAction, throwIfNotFound: true);
            _use = _map.FindAction(UseAction, throwIfNotFound: true);
            _drop = _map.FindAction(DropAction, throwIfNotFound: true);
            _throw = _map.FindAction(ThrowAction, throwIfNotFound: true);
        }

        /// <summary>Only the locally owned player reads input.</summary>
        public void SetActive(bool active)
        {
            // The action asset is shared by all player instances, so only touch the map when this
            // reader's own state changes; a remote player's reader must never disable it.
            if (_active == active) return;
            _active = active;
            if (active)
            {
                _map.actionTriggered += OnActionTriggered;
                _map.Enable();
            }
            else
            {
                _map.actionTriggered -= OnActionTriggered;
                _map.Disable();
            }
        }

        private void OnActionTriggered(InputAction.CallbackContext context)
        {
            if (context.control != null) _lastDevice = context.control.device;
        }

        /// <summary>
        /// Short name of the button bound to <paramref name="actionName"/> on the device used last
        /// ("E" on a keyboard, "X" on an Xbox pad, "Square" on a PlayStation pad).
        /// </summary>
        public string ButtonLabel(string actionName)
        {
            var action = _map.FindAction(actionName);
            if (action == null) return "?";
            var device = _lastDevice != null && _lastDevice.added ? _lastDevice : Keyboard.current;
            foreach (var binding in action.bindings)
            {
                if (binding.isComposite || binding.isPartOfComposite) continue;
                var control = device != null ? InputControlPath.TryFindControl(device, binding.effectivePath) : null;
                if (control != null) return control.shortDisplayName ?? control.displayName;
            }
            // No device of that kind yet: fall back to the keyboard binding's text.
            return action.GetBindingDisplayString(InputBinding.MaskByGroup("Keyboard"));
        }

        /// <summary>True while the device used last is a gamepad.</summary>
        public bool UsesGamepad => _lastDevice is Gamepad && _lastDevice.added;

        /// <summary>Name of the key for one direction ("up", "down", "left", "right") on the current keyboard layout.</summary>
        public string MoveKeyLabel(string direction)
        {
            foreach (var binding in _move.bindings)
            {
                if (!binding.isPartOfComposite || binding.name != direction) continue;
                var control = Keyboard.current != null ? InputControlPath.TryFindControl(Keyboard.current, binding.effectivePath) : null;
                return control != null
                    ? control.displayName
                    : InputControlPath.ToHumanReadableString(binding.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
            }
            return "?";
        }

        private void OnDisable()
        {
            if (_active) SetActive(false);
        }
    }
}
