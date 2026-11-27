using System.Collections.Generic;
using Kadenz.Core;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// Scene entry point of the crew room: role zones, spawn points and interactables.
    /// <see cref="Active"/> is set while the crew room scene is loaded, so the persistent
    /// session objects can reach it without searching the scene.
    /// </summary>
    public sealed class CrewRoom : MonoBehaviour
    {
        [SerializeField] private RoleZone[] _zones;
        [SerializeField] private Transform[] _spawnPoints;
        [SerializeField] private Interactable[] _interactables;

        public static CrewRoom Active { get; private set; }

        public IReadOnlyList<RoleZone> Zones => _zones;
        public int SpawnPointCount => _spawnPoints.Length;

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

        /// <summary>The closest interactable within <paramref name="range"/>, or null.</summary>
        public Interactable FindNearestInteractable(Vector3 position, float range)
        {
            Interactable best = null;
            var bestDistance = float.MaxValue;
            foreach (var candidate in _interactables)
            {
                if (!candidate.IsInRange(position, range)) continue;
                var distance = (candidate.AnchorPosition - position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private void OnEnable() => Active = this;

        private void OnDisable()
        {
            if (Active == this) Active = null;
        }
    }
}
