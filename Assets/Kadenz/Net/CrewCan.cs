using Kadenz.Hub;
using Unity.Netcode;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>Network side of a can: who carries it (host decides, everyone shows it in that hand).</summary>
    public sealed class CrewCan : NetworkBehaviour
    {
        [SerializeField] private Can _can;
        [SerializeField] private DashableProp _prop;

        private readonly NetworkVariable<ulong> _holder = new NetworkVariable<ulong>(CrewSession.NoPlayer);

        public Can Can => _can;
        public DashableProp Prop => _prop;
        public ulong Holder => _holder.Value;
        public bool IsHeld => _holder.Value != CrewSession.NoPlayer;

        internal void HostSetHolder(ulong playerId) => _holder.Value = playerId;

        private void Update()
        {
            if (!IsSpawned) return;
            Transform hand = null;
            if (IsHeld)
            {
                var holder = CrewPlayer.FindFor(NetworkManager, _holder.Value);
                if (holder != null) hand = holder.HoldPoint;
            }
            _can.SetHeld(hand);
        }

        public override void OnNetworkDespawn() => _can.SetHeld(null);
    }
}
