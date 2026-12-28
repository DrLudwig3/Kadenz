using System.Collections.Generic;
using Kadenz.Core;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// Scene entry point of a place players walk around in: the crew room, and the engineering deck in a
    /// mission (which has no role zones). Holds spawn points, interactables and loose props.
    /// <see cref="Active"/> is set while such a scene is loaded, so the persistent
    /// session objects can reach it without searching the scene.
    /// </summary>
    public sealed class CrewRoom : MonoBehaviour
    {
        [SerializeField] private RoleZone[] _zones;
        [SerializeField] private Transform[] _spawnPoints;
        [SerializeField] private Interactable[] _interactables;
        [SerializeField] private DashableProp[] _props;
        [Tooltip("Button hint over the thing the local player can interact with.")]
        [SerializeField] private InteractionPrompt _targetPrompt;
        [Tooltip("Where players who fell out come back (the elevator).")]
        [SerializeField] private Transform _respawnPoint;
        [Tooltip("Half size (m) of the area around this object players can be in; far outside counts as fallen out.")]
        [SerializeField] private Vector2 _playHalfExtents = new Vector2(8f, 8f);

        [Tooltip("Height of the lowest place to stand; falling out is measured from here.")]
        [SerializeField] private float _lowestFloor;

        public static CrewRoom Active { get; private set; }

        public IReadOnlyList<RoleZone> Zones => _zones;
        public int SpawnPointCount => _spawnPoints.Length;
        public InteractionPrompt TargetPrompt => _targetPrompt;
        /// <summary>Loose props right now: the scene's stools plus spawned cans.</summary>
        public IReadOnlyList<DashableProp> Props => _liveProps;

        private readonly List<DashableProp> _liveProps = new List<DashableProp>();

        public void RegisterProp(DashableProp prop)
        {
            if (prop != null && !_liveProps.Contains(prop)) _liveProps.Add(prop);
        }

        public void UnregisterProp(DashableProp prop) => _liveProps.Remove(prop);

        /// <summary>A can appeared at <paramref name="position"/>: the machine it came out of shakes.</summary>
        public void NotifyDispensed(Vector3 position)
        {
            const float range = 0.6f;
            foreach (var candidate in _interactables)
            {
                if (candidate is VendingMachine machine && machine.DispensePoint != null
                    && (machine.DispensePoint.position - position).sqrMagnitude < range * range)
                    machine.PlayDispenseJolt();
            }
        }

        /// <summary>
        /// True when <paramref name="position"/> has fallen out: more than <paramref name="fallDepth"/> below the
        /// lowest floor (e.g. off the balcony) or far outside the room.
        /// </summary>
        public bool HasFallenOut(Vector3 position, float fallDepth)
        {
            var local = position - transform.position;
            return local.y < _lowestFloor - fallDepth
                || Mathf.Abs(local.x) > _playHalfExtents.x
                || Mathf.Abs(local.z) > _playHalfExtents.y;
        }

        /// <summary>Respawn spot at the elevator; slots get a small offset so simultaneous fallers do not overlap.</summary>
        public Vector3 RespawnPosition(int slot)
        {
            var angle = Mathf.Abs(slot) * 90f;
            var offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * (slot == 0 ? 0f : 0.35f);
            return _respawnPoint.position + offset;
        }

        public float RespawnYaw => _respawnPoint.eulerAngles.y;

        public Transform SpawnPoint(int slot) => _spawnPoints[Mathf.Abs(slot) % _spawnPoints.Length];

        public RoleZone ZoneFor(Role role)
        {
            foreach (var zone in _zones)
            {
                if (zone.Role == role) return zone;
            }
            return null;
        }

        public bool TryGetInteractable(string interactionId, out Interactable interactable)
        {
            foreach (var candidate in _interactables)
            {
                if (candidate.InteractionId == interactionId)
                {
                    interactable = candidate;
                    return true;
                }
            }
            interactable = null;
            return false;
        }

        /// <summary>The closest interactable with something to do (a prompt) within <paramref name="range"/>, or null.</summary>
        public Interactable FindNearestInteractable(Vector3 position, float range, HandContent hands)
        {
            Interactable best = null;
            var bestDistance = float.MaxValue;
            foreach (var candidate in _interactables)
            {
                if (!candidate.IsInRange(position, range) || string.IsNullOrEmpty(candidate.PromptFor(hands))) continue;
                var distance = (candidate.AnchorPosition - position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private void Awake()
        {
            foreach (var prop in _props) RegisterProp(prop);
        }

        private void OnEnable() => Active = this;

        private void OnDisable()
        {
            if (Active == this) Active = null;
        }
    }
}
