using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// A loose object in the crew room (stool) that flies off when dashed into and slides when walked into.
    /// Physics runs on the host only; the network layer syncs its transform and calls these methods there.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DashableProp : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;
        [Tooltip("Horizontal radius of the prop (m).")]
        [SerializeField] private float _radius = 0.25f;
        [Tooltip("Put back at its start position when lost (stools). Off for spawned props (cans), which are removed instead.")]
        [SerializeField] private bool _returnsHome = true;

        private Vector3 _homePosition;
        private Quaternion _homeRotation;

        public float Radius => _radius;
        public bool ReturnsHome => _returnsHome;
        public Vector3 Position => _body.position;
        public Vector3 Velocity => _body.linearVelocity;

        private void Awake()
        {
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
        }

        /// <summary>Host: knocks the prop away along <paramref name="direction"/> (horizontal unit vector).</summary>
        public void Hit(Vector3 direction, HubTuning tuning)
        {
            if (_body.isKinematic) return;
            var velocity = direction * tuning.PropDashSpeed + Vector3.up * tuning.PropDashLift;
            _body.AddForce(velocity - _body.linearVelocity, ForceMode.VelocityChange);
            // Tumble forward over the axis perpendicular to the hit, so it reads as "kicked over".
            var spinAxis = Vector3.Cross(Vector3.up, direction);
            _body.AddTorque(spinAxis * tuning.PropDashSpin, ForceMode.VelocityChange);
        }

        /// <summary>Host: gentle push while someone walks into the prop; <paramref name="strength"/> 0..1.</summary>
        public void Nudge(Vector3 direction, float strength, HubTuning tuning)
        {
            if (_body.isKinematic) return;
            _body.AddForce(direction * (tuning.PropWalkPush * strength), ForceMode.Acceleration);
        }

        /// <summary>Host: puts the prop back where the scene placed it (e.g. after it left the room).</summary>
        public void ResetToHome()
        {
            if (_body.isKinematic) return;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.position = _homePosition;
            _body.rotation = _homeRotation;
            transform.SetPositionAndRotation(_homePosition, _homeRotation);
        }
    }
}
