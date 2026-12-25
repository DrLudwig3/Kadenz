using Kadenz.Core;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// Kinematic movement for one crew member: walking, dashing, knockback. Driven by its owner only;
    /// it knows nothing about networking.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        // Small constant downward motion keeps the controller grounded on the floor.
        private const float GroundStickSpeed = 2f;

        [SerializeField] private HubTuning _tuning;
        [SerializeField] private CharacterController _controller;

        private Vector3 _walkVelocity;
        private Vector3 _dashDirection;
        private float _dashTimeLeft;
        private Knockback _knockback;
        private float _knockbackElapsed;
        private bool _hasKnockback;
        private float _verticalSpeed;

        public HubTuning Tuning => _tuning;
        public bool IsDashing => _dashTimeLeft > 0f;
        public bool IsStaggered => _hasKnockback;

        /// <summary>Normalised stagger progress, 0 when not staggered.</summary>
        public float StaggerProgress => _hasKnockback && _knockback.Duration > 0f ? _knockbackElapsed / _knockback.Duration : 0f;

        private void Awake()
        {
            _controller.radius = _tuning.PlayerRadius;
            _controller.height = _tuning.PlayerHeight;
            _controller.center = new Vector3(0f, _tuning.PlayerHeight * 0.5f, 0f);
        }

        /// <summary>Advances movement by one frame.</summary>
        /// <param name="moveInput">Stick/WASD vector, magnitude up to 1, X = right, Y = forward.</param>
        /// <param name="extraVelocity">Velocity added on top, e.g. soft push from nearby players.</param>
        /// <param name="keepFacing">Do not turn towards the movement (the facing is set by <see cref="Face"/>).</param>
        public void Tick(Vector2 moveInput, Vector3 extraVelocity, float deltaTime, bool keepFacing = false)
        {
            Vector3 horizontal;

            if (_hasKnockback)
            {
                var v = _knockback.VelocityAt(_knockbackElapsed);
                horizontal = new Vector3(v.X, 0f, v.Z);
                _knockbackElapsed += deltaTime;
                if (!_knockback.IsActive(_knockbackElapsed)) _hasKnockback = false;
                _walkVelocity = Vector3.zero;
            }
            else if (IsDashing)
            {
                horizontal = _dashDirection * (_tuning.MoveSpeed * _tuning.DashSpeedMultiplier);
                _dashTimeLeft -= deltaTime;
                _walkVelocity = _dashDirection * _tuning.MoveSpeed;
            }
            else if (!_controller.isGrounded && _controller.enabled)
            {
                // No air control: walking off an edge keeps the momentum you had.
                horizontal = _walkVelocity;
            }
            else
            {
                var desired = Vector3.ClampMagnitude(new Vector3(moveInput.x, 0f, moveInput.y), 1f) * _tuning.MoveSpeed;
                _walkVelocity = Vector3.MoveTowards(_walkVelocity, desired, _tuning.Acceleration * deltaTime);
                horizontal = _walkVelocity;
            }

            horizontal += extraVelocity;
            if (_controller.enabled)
            {
                _verticalSpeed = _controller.isGrounded ? -GroundStickSpeed : _verticalSpeed - _tuning.Gravity * deltaTime;
                _controller.Move((horizontal + Vector3.up * _verticalSpeed) * deltaTime);
            }

            var facing = IsDashing ? _dashDirection : _walkVelocity;
            if (!keepFacing && !_hasKnockback && facing.sqrMagnitude > 0.01f)
            {
                var target = Quaternion.LookRotation(facing, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _tuning.TurnSpeedDegrees * deltaTime);
            }
        }

        /// <summary>Turns to a flat, non-zero <paramref name="direction"/> at once.</summary>
        public void Face(Vector3 direction) => transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

        /// <summary>Starts a dash along <paramref name="direction"/> (flattened), or the facing if it is zero.</summary>
        public bool StartDash(Vector3 direction)
        {
            if (_hasKnockback) return false;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = transform.forward;
            _dashDirection = direction.normalized;
            _dashTimeLeft = _tuning.DashDuration;
            return true;
        }

        public void CancelDash() => _dashTimeLeft = 0f;

        public void ApplyKnockback(Knockback knockback)
        {
            _knockback = knockback;
            _knockbackElapsed = 0f;
            _hasKnockback = knockback.Duration > 0f;
            _walkVelocity = Vector3.zero;
            CancelDash();
        }

        public void Teleport(Vector3 position, float yawDegrees)
        {
            var wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, 0f));
            _controller.enabled = wasEnabled;
            _walkVelocity = Vector3.zero;
            _verticalSpeed = 0f;
            _hasKnockback = false;
            CancelDash();
        }
    }
}
