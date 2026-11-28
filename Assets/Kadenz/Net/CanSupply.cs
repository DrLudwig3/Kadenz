using System.Collections.Generic;
using Kadenz.Core;
using Kadenz.Hub;
using Unity.Netcode;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>
    /// Host-side: spawns a can when a vending machine is used, within the <see cref="Dispenser"/> rules
    /// (cooldown, cap on live cans; the oldest can goes when the cap is reached).
    /// </summary>
    internal sealed class CanSupply
    {
        private readonly NetworkManager _networkManager;
        private readonly NetworkObject _canPrefab;
        private readonly HubTuning _tuning;
        private readonly Dispenser _dispenser;
        private readonly LinkedList<NetworkObject> _live = new LinkedList<NetworkObject>();

        public CanSupply(NetworkManager networkManager, NetworkObject canPrefab, HubTuning tuning)
        {
            _networkManager = networkManager;
            _canPrefab = canPrefab;
            _tuning = tuning;
            _dispenser = new Dispenser(tuning.ToDispenserConfig());
        }

        public int LiveCount
        {
            get
            {
                Prune();
                return _live.Count;
            }
        }

        public void Dispense(VendingMachine machine, double now)
        {
            if (_canPrefab == null || machine.DispensePoint == null) return;
            Prune();
            if (!_dispenser.TryDispense(now, out var evictOldest)) return;
            if (evictOldest && _live.First != null)
            {
                var oldest = _live.First.Value;
                _live.RemoveFirst();
                if (oldest != null && oldest.IsSpawned) oldest.Despawn();
            }

            var point = machine.DispensePoint;
            var instance = Object.Instantiate(_canPrefab, point.position, point.rotation);
            instance.SpawnWithOwnership(NetworkManager.ServerClientId);
            _live.AddLast(instance);

            var body = instance.GetComponent<Rigidbody>();
            if (body != null && !body.isKinematic)
            {
                var spin = new Vector3(Random.Range(-3f, 3f), Random.Range(-6f, 6f), Random.Range(-3f, 3f));
                body.AddForce(point.forward * _tuning.CanEjectSpeed + Vector3.up * 0.5f, ForceMode.VelocityChange);
                body.AddTorque(spin, ForceMode.VelocityChange);
            }
        }

        /// <summary>Removes a can that got lost (e.g. fell off the balcony).</summary>
        public void Remove(NetworkObject can)
        {
            if (!_live.Remove(can)) return;
            _dispenser.OnItemRemoved();
            if (can != null && can.IsSpawned) can.Despawn();
        }

        /// <summary>The crew room was left: NGO destroyed the cans with the scene.</summary>
        public void Clear()
        {
            _live.Clear();
            _dispenser.Clear();
        }

        // Cans destroyed by something else (scene unload) are dropped from the list.
        private void Prune()
        {
            var node = _live.First;
            while (node != null)
            {
                var next = node.Next;
                if (node.Value == null || !node.Value.IsSpawned)
                {
                    _live.Remove(node);
                    _dispenser.OnItemRemoved();
                }
                node = next;
            }
        }
    }
}
