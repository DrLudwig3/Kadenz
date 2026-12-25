using Kadenz.Hub;
using Unity.Netcode;
using UnityEngine;

namespace Kadenz.Net
{
    public enum FlightKind : byte
    {
        /// <summary>Lying around or carried.</summary>
        None,
        Throw,
        Lob,
    }

    /// <summary>
    /// A can's free flight as the host launched it, so every instance can compute where the can is on the host
    /// (what a client sees lags behind). Times are network server times.
    /// </summary>
    public struct CanFlight : INetworkSerializeByMemcpy, System.IEquatable<CanFlight>
    {
        public FlightKind Kind;
        public ulong Thrower;
        public double LaunchedAt;
        /// <summary>Start of the current free path: the launch, or the last bounce.</summary>
        public double PathStartedAt;
        public Vector3 Position;
        public Vector3 Velocity;

        public bool Equals(CanFlight other) =>
            Kind == other.Kind && Thrower == other.Thrower && LaunchedAt == other.LaunchedAt
            && PathStartedAt == other.PathStartedAt && Position == other.Position && Velocity == other.Velocity;

        public override bool Equals(object obj) => obj is CanFlight other && Equals(other);

        public override int GetHashCode() => PathStartedAt.GetHashCode();
    }

    /// <summary>
    /// Network side of a can: who carries it (host decides, everyone shows it in that hand) and whether it is
    /// flying, i.e. can only be caught, not picked up.
    /// </summary>
    public sealed class CrewCan : NetworkBehaviour
    {
        [SerializeField] private Can _can;
        [SerializeField] private DashableProp _prop;

        private readonly NetworkVariable<ulong> _holder = new NetworkVariable<ulong>(CrewSession.NoPlayer);

        private readonly NetworkVariable<CanFlight> _flight = new NetworkVariable<CanFlight>();

        public Can Can => _can;
        public DashableProp Prop => _prop;
        public ulong Holder => _holder.Value;
        public bool IsHeld => _holder.Value != CrewSession.NoPlayer;

        public CanFlight Flight => _flight.Value;
        public bool IsFlying => _flight.Value.Kind != FlightKind.None;

        internal void HostSetFlight(CanFlight flight) => _flight.Value = flight;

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
