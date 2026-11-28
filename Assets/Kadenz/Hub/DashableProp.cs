using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// A loose object in the crew room (stool) that flies off when dashed into and slides when walked into.
    /// Physics runs on the host only; the network layer syncs its transform and calls these methods there.
    /// </summary>
    /// <summary>What happens to a prop that is lost (fell overboard).</summary>
    public enum LostBehaviour
    {
        /// <summary>Gone for good (cans, trash).</summary>
        Disappear,
        /// <summary>Dropped back in at the elevator right away (items that must never be lost, e.g. tokens).</summary>
        RespawnAtElevator,
        /// <summary>Put back at its start position after <see cref="HubTuning.PropRespawnDelay"/> (stools).</summary>
        RespawnAtOrigin,
    }

    [RequireComponent(typeof(Rigidbody))]
    public sealed class DashableProp : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;
        [Tooltip("Horizontal radius of the prop (m).")]
        [SerializeField] private float _radius = 0.25f;
        [Tooltip("What happens when it falls overboard: disappear (cans), respawn at the elevator (must never be lost, e.g. tokens) or back at its start after a delay (stools).")]
        [SerializeField] private LostBehaviour _whenLost = LostBehaviour.RespawnAtOrigin;
        [Tooltip("Spawned at runtime (cans, trash): joins the room's prop list while it exists.")]
        [SerializeField] private bool _registerAtRuntime;

        private Vector3 _homePosition;
        private Quaternion _homeRotation;

        public float Radius => _radius;
        public LostBehaviour WhenLost => _whenLost;

        /// <summary>Host: lost and waiting to respawn (physics frozen out of sight).</summary>
        public bool IsParked { get; private set; }
        public Vector3 Position => _body.position;
        public Vector3 Velocity => _body.linearVelocity;
        public Rigidbody Body => _body;

        private CrewRoom _room;

        private void Awake()
        {
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
        }

        private void OnEnable()
        {
            if (!_registerAtRuntime) return;
            _room = CrewRoom.Active;
            if (_room != null) _room.RegisterProp(this);
        }

        private void OnDisable()
        {
            if (_room != null) _room.UnregisterProp(this);
            _room = null;
        }

        /// <summary>Host: physics off while carried, back on (with a push) when let go.</summary>
        public void SetCarried(bool carried, Vector3 position, Vector3 releaseVelocity)
        {
            _body.isKinematic = carried;
            if (carried) return;
            _body.position = position;
            transform.position = position;
            _body.linearVelocity = releaseVelocity;
            _body.angularVelocity = Vector3.zero;
        }

        /// <summary>Host: follow the carrier's hand while carried (kinematic).</summary>
        public void MoveCarried(Vector3 position, Quaternion rotation)
        {
            if (_body.isKinematic) _body.MovePosition(position);
            if (_body.isKinematic) _body.MoveRotation(rotation);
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

        /// <summary>Host: puts the prop back where the scene placed it.</summary>
        public void ResetToHome() => PlaceAt(_homePosition, _homeRotation);

        public Vector3 HomePosition => _homePosition;
        public Quaternion HomeRotation => _homeRotation;

        /// <summary>Host: freezes a lost prop at <paramref name="parkPosition"/> (far out of sight) until it respawns.</summary>
        public void Park(Vector3 parkPosition)
        {
            if (_body.isKinematic) return;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.isKinematic = true;
            _body.position = parkPosition;
            transform.position = parkPosition;
            IsParked = true;
        }

        /// <summary>Host: moves the prop to <paramref name="position"/> at rest, e.g. dropping it back in at the elevator.</summary>
        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            if (IsParked)
            {
                _body.isKinematic = false;
                IsParked = false;
            }
            if (_body.isKinematic) return;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.position = position;
            _body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
