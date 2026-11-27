using System.Collections.Generic;
using Kadenz.Core;
using Kadenz.Hub;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>
    /// Network side of a crew member. The owner moves its own capsule (owner-authoritative
    /// <see cref="NetworkTransform"/>) and asks the host for dashes; the host validates dashes,
    /// resolves bumps and places players, and sends results back to the owner.
    /// </summary>
    public sealed class CrewPlayer : NetworkBehaviour
    {
        private static readonly List<CrewPlayer> s_all = new List<CrewPlayer>();

        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private PlayerVisuals _visuals;
        [SerializeField] private NetworkTransform _networkTransform;
        [SerializeField] private CharacterController _controller;

        private readonly NetworkVariable<int> _slot = new NetworkVariable<int>(-1);
        private readonly NetworkVariable<bool> _dashing =
            new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<bool> _staggered =
            new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private readonly HashSet<ulong> _hostHitsThisDash = new HashSet<ulong>();
        private DashState _ownerDash;
        private DashState _hostDash;
        private Vec2 _hostDashDirection;
        private double _hostStaggerUntil = double.NegativeInfinity;

        /// <summary>Every spawned crew member on this machine.</summary>
        public static IReadOnlyList<CrewPlayer> All => s_all;

        public ulong PlayerId => OwnerClientId;
        public int Slot => _slot.Value;
        public string DisplayName => CrewPalette.NameForSlot(_slot.Value);
        public Color Color => CrewPalette.ForSlot(_slot.Value);
        public Vec2 FloorPosition => new Vec2(transform.position.x, transform.position.z);
        public bool IsDashing => _dashing.Value;
        public bool IsStaggered => _staggered.Value;

        /// <summary>Local dash readiness 0..1 (owner only).</summary>
        public float DashReadiness => _ownerDash?.Readiness(Time.timeAsDouble) ?? 1f;

        private HubTuning Tuning => _motor.Tuning;

        public static CrewPlayer Find(ulong playerId)
        {
            foreach (var player in s_all)
            {
                if (player.PlayerId == playerId) return player;
            }
            return null;
        }

        public override void OnNetworkSpawn()
        {
            s_all.Add(this);
            _ownerDash = new DashState(Tuning.ToDashConfig());
            _hostDash = new DashState(Tuning.ToDashConfig());
            _slot.OnValueChanged += OnSlotChanged;
            RefreshIdentity();

            _controller.enabled = IsOwner;
            _input.SetActive(IsOwner);

            if (IsServer && CrewSession.Current != null) CrewSession.Current.RegisterPlayer(this);
        }

        public override void OnNetworkDespawn()
        {
            s_all.Remove(this);
            _slot.OnValueChanged -= OnSlotChanged;
            _input.SetActive(false);
            if (IsServer && CrewSession.Current != null) CrewSession.Current.UnregisterPlayer(this);
        }

        private void OnSlotChanged(int previous, int current) => RefreshIdentity();

        private void RefreshIdentity()
        {
            _visuals.SetIdentity(DisplayName, Color);
            name = $"CrewPlayer {DisplayName} (client {OwnerClientId})";
        }

        private void Update()
        {
            if (!IsSpawned) return;

            var session = CrewSession.Current;
            var active = session == null || session.PlayersActive;
            _visuals.SetHidden(!active);

            if (IsOwner) UpdateOwner(session, active);

            _visuals.SetDashing(_dashing.Value && active);
            _visuals.SetStaggered(_staggered.Value && active);
        }

        private void UpdateOwner(CrewSession session, bool active)
        {
            if (!active)
            {
                if (session != null && session.State == FlowState.InMission && _input.InteractPressed) RequestReturnRpc();
                _visuals.SetCooldown(1f, false);
                return;
            }

            var now = Time.timeAsDouble;
            if (_input.DashPressed && !_motor.IsStaggered && _ownerDash.CanDash(now))
            {
                var move = _input.Move;
                var direction = move.sqrMagnitude > 0.01f ? new Vector3(move.x, 0f, move.y) : transform.forward;
                if (_motor.StartDash(direction))
                {
                    _ownerDash.TryStart(now);
                    direction.Normalize();
                    RequestDashRpc(new Vector2(direction.x, direction.z));
                }
            }

            if (_input.InteractPressed) TryInteract();

            _motor.Tick(_input.Move, SoftPush(), Time.deltaTime);

            if (_dashing.Value != _motor.IsDashing) _dashing.Value = _motor.IsDashing;
            if (_staggered.Value != _motor.IsStaggered) _staggered.Value = _motor.IsStaggered;
            _visuals.SetCooldown(_ownerDash.Readiness(now), true);
        }

        /// <summary>Walking into someone pushes both apart gently instead of blocking.</summary>
        private Vector3 SoftPush()
        {
            var push = Vector3.zero;
            var minDistance = Tuning.PlayerRadius * 2f;
            var me = transform.position;
            foreach (var other in s_all)
            {
                if (other == this || !other.IsSpawned) continue;
                var offset = me - other.transform.position;
                offset.y = 0f;
                var distance = offset.magnitude;
                if (distance >= minDistance) continue;
                var away = distance > 0.001f ? offset / distance : Quaternion.Euler(0f, OwnerClientId * 137f, 0f) * Vector3.forward;
                push += away * ((minDistance - distance) * Tuning.SoftPushStrength);
            }
            return push;
        }

        private void TryInteract()
        {
            var room = CrewRoom.Active;
            if (room == null) return;
            var target = room.FindNearestInteractable(transform.position, Tuning.InteractRange);
            if (target != null) RequestInteractRpc(target.InteractionId);
        }

        // ---------- host side ----------

        internal bool HostDashActive(double now) => _hostDash.IsActive(now);
        internal Vec2 HostDashDirection => _hostDashDirection;
        internal bool HostIsStaggered(double now) => now < _hostStaggerUntil || _staggered.Value;
        internal bool HostRegisterHit(ulong targetId) => _hostHitsThisDash.Add(targetId);

        internal void SetSlot(int slot) => _slot.Value = slot;

        internal void SendKnockback(Knockback knockback, double now)
        {
            _hostStaggerUntil = now + knockback.Duration;
            _hostDash.Cancel(now);
            KnockbackRpc(new Vector2(knockback.InitialVelocity.X, knockback.InitialVelocity.Z), knockback.Duration);
        }

        internal void SendTeleport(Vector3 position, float yawDegrees) => TeleportRpc(position, yawDegrees);

        [Rpc(SendTo.Server)]
        private void RequestDashRpc(Vector2 direction)
        {
            var now = Time.timeAsDouble;
            if (now < _hostStaggerUntil || !_hostDash.TryStart(now, Tuning.DashValidationTolerance))
            {
                DashRejectedRpc();
                return;
            }
            _hostDashDirection = new Vec2(direction.x, direction.y);
            _hostHitsThisDash.Clear();
        }

        [Rpc(SendTo.Server)]
        private void RequestInteractRpc(string interactionId)
        {
            if (CrewSession.Current != null) CrewSession.Current.HandleInteract(this, interactionId);
        }

        [Rpc(SendTo.Server)]
        private void RequestReturnRpc()
        {
            if (CrewSession.Current != null) CrewSession.Current.RequestReturn(this);
        }

        // ---------- owner side ----------

        [Rpc(SendTo.Owner)]
        private void DashRejectedRpc()
        {
            _motor.CancelDash();
            _ownerDash.Revert();
        }

        [Rpc(SendTo.Owner)]
        private void KnockbackRpc(Vector2 velocity, float duration)
        {
            _ownerDash.Cancel(Time.timeAsDouble);
            _motor.ApplyKnockback(new Knockback(new Vec2(velocity.x, velocity.y), duration));
        }

        [Rpc(SendTo.Owner)]
        private void TeleportRpc(Vector3 position, float yawDegrees)
        {
            _motor.Teleport(position, yawDegrees);
            _networkTransform.Teleport(position, transform.rotation, transform.localScale);
        }
    }
}
