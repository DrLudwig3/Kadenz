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
        // Keyed by NetworkManager so several managers in one process (integration tests) stay apart.
        private static readonly Dictionary<NetworkManager, List<CrewPlayer>> s_byManager =
            new Dictionary<NetworkManager, List<CrewPlayer>>();
        private static readonly List<CrewPlayer> s_none = new List<CrewPlayer>();

        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private PlayerVisuals _visuals;
        [SerializeField] private NetworkTransform _networkTransform;
        [SerializeField] private CharacterController _controller;
        [SerializeField] private ThrowAimIndicator _aim;

        private readonly NetworkVariable<int> _slot = new NetworkVariable<int>(-1);
        private readonly NetworkVariable<bool> _dashing =
            new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<bool> _staggered =
            new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // Floor direction of the current knockback, so every instance leans the body the same way.
        private readonly NetworkVariable<Vector2> _knockbackDirection =
            new NetworkVariable<Vector2>(Vector2.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public const ulong NothingCarried = ulong.MaxValue;

        // Network object id of the can this player carries (host decides).
        private readonly NetworkVariable<ulong> _carried = new NetworkVariable<ulong>(NothingCarried);

        // True while this player plays the fall-out sequence; every instance shrinks the body from it.
        private readonly NetworkVariable<bool> _falling =
            new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private readonly HashSet<DashableProp> _hostPropHitsThisDash = new HashSet<DashableProp>();
        private readonly HashSet<ulong> _hostHitsThisDash = new HashSet<ulong>();
        private DashState _ownerDash;
        private DashState _hostDash;
        private Vec2 _hostDashDirection;
        private double _hostStaggerUntil = double.NegativeInfinity;
        private NetworkManager _registeredWith;
        private FallSequence _fall;
        private Vector3 _respawnPosition;
        private float _respawnYaw;
        // Owner: the throw button is held with a can in hand.
        private bool _aiming;
        // Owner: the current aim follows the mouse instead of the movement direction.
        private bool _aimWithPointer;
        // The catch hint starts this much (s) later than the window would allow, so a press at its very start
        // still works with a frame hitch or network jitter.
        private const float CatchHintMargin = 0.05f;

        // Owner: earliest time a catch press counts again (the host applies the same cooldown).
        private double _catchReadyAt = double.NegativeInfinity;

        // Entering Play mode does not reload scripts in this project, so statics survive from the last run.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_byManager.Clear();

        /// <summary>Every spawned crew member of the running session (the game has one network manager).</summary>
        public static IReadOnlyList<CrewPlayer> All => AllFor(NetworkManager.Singleton);

        /// <summary>This machine's own crew member, or null.</summary>
        public static CrewPlayer Local
        {
            get
            {
                foreach (var player in All)
                {
                    if (player.IsOwner) return player;
                }
                return null;
            }
        }

        public static IReadOnlyList<CrewPlayer> AllFor(NetworkManager networkManager) =>
            networkManager != null && s_byManager.TryGetValue(networkManager, out var list) ? list : s_none;

        public ulong PlayerId => OwnerClientId;
        public int Slot => _slot.Value;
        public string DisplayName => CrewPalette.NameForSlot(_slot.Value);
        public Color Color => CrewPalette.ForSlot(_slot.Value);
        public Vec2 FloorPosition => new Vec2(transform.position.x, transform.position.z);
        public bool IsDashing => _dashing.Value;
        public bool IsStaggered => _staggered.Value;

        /// <summary>Local dash readiness 0..1 (owner only).</summary>
        public float DashReadiness => _ownerDash?.Readiness(Time.timeAsDouble) ?? 1f;

        /// <summary>The body this player moves with; the host places it via teleport RPCs.</summary>
        public Vector3 Position => transform.position;

        public bool IsFalling => _falling.Value;
        public bool IsCarrying => _carried.Value != NothingCarried;
        public ulong CarriedObjectId => _carried.Value;
        internal bool IsCatchFlyoutPlaying => _visuals.IsCatchFlyoutPlaying;
        public Transform HoldPoint => _visuals.HoldPoint;

        /// <summary>Name of the carried item for the HUD, or null when the hands are empty.</summary>
        public string CarriedItemName
        {
            get
            {
                if (!IsCarrying || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(_carried.Value, out var item)) return null;
                if (item.TryGetComponent(out CrewToken token)) return $"Token {token.Symbol}";
                return item.TryGetComponent(out Can can) ? can.DisplayName : item.name;
            }
        }

        /// <summary>The carried token, or null when the hands are empty or hold something else.</summary>
        public char? CarriedToken =>
            IsCarrying && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(_carried.Value, out var item)
            && item.TryGetComponent(out CrewToken token) ? token.Symbol : (char?)null;

        /// <summary>Owner: the button for <paramref name="actionName"/> on the device used last.</summary>
        public string ButtonLabel(string actionName) => _input.ButtonLabel(actionName);

        public bool UsesGamepad => _input.UsesGamepad;
        public string MoveKeyLabel(string direction) => _input.MoveKeyLabel(direction);

        /// <summary>Owner: what Interact would do right now, or null.</summary>
        public string InteractHint { get; private set; }

        /// <summary>Owner: pressing catch right now would catch a flying can.</summary>
        public bool CanCatchNow { get; private set; }

        /// <summary>Black screen overlay 0..1 while the local player falls out (owner only).</summary>
        public float FadeAlpha { get; private set; }

        private HubTuning Tuning => _motor.Tuning;

        public static CrewPlayer Find(ulong playerId) => FindFor(NetworkManager.Singleton, playerId);

        public static CrewPlayer FindFor(NetworkManager networkManager, ulong playerId)
        {
            foreach (var player in AllFor(networkManager))
            {
                if (player.PlayerId == playerId) return player;
            }
            return null;
        }

        private CrewSession Session => CrewSession.For(_registeredWith);

        public override void OnNetworkSpawn()
        {
            _registeredWith = NetworkManager;
            if (!s_byManager.TryGetValue(_registeredWith, out var list)) s_byManager[_registeredWith] = list = new List<CrewPlayer>();
            list.Add(this);

            _ownerDash = new DashState(Tuning.ToDashConfig());
            _hostDash = new DashState(Tuning.ToDashConfig());
            _fall = new FallSequence(Tuning.ToFallConfig());
            _slot.OnValueChanged += OnSlotChanged;
            _falling.OnValueChanged += OnFallingChanged;
            RefreshIdentity();

            _controller.enabled = IsOwner;
            _input.SetActive(IsOwner);

            if (IsServer && Session != null) Session.RegisterPlayer(this);
        }

        public override void OnNetworkDespawn()
        {
            if (_registeredWith != null && s_byManager.TryGetValue(_registeredWith, out var list))
            {
                list.Remove(this);
                if (list.Count == 0) s_byManager.Remove(_registeredWith);
            }
            _slot.OnValueChanged -= OnSlotChanged;
            _falling.OnValueChanged -= OnFallingChanged;
            _input.SetActive(false);
            if (IsOwner) HidePrompts();
            if (IsServer && Session != null) Session.UnregisterPlayer(this);
        }

        private void OnSlotChanged(int previous, int current) => RefreshIdentity();

        // Other instances play the same shrink/pop from the replicated flag; the owner started it already.
        private void OnFallingChanged(bool previous, bool current)
        {
            if (IsOwner) return;
            if (current) _fall.Start();
            else _fall.Stop();
        }

        private void RefreshIdentity()
        {
            _visuals.SetIdentity(DisplayName, Color);
            name = $"CrewPlayer {DisplayName} (client {OwnerClientId})";
        }

        private void Update()
        {
            if (!IsSpawned) return;

            var session = Session;
            var active = session == null || session.IsWalking(PlayerId);
            _visuals.SetHidden(!active);

            if (IsOwner) UpdateOwner(session, active);
            else if (_fall.IsActive) _visuals.SetBodyScale(_fall.Tick(Time.deltaTime).BodyScale);
            else _visuals.SetBodyScale(1f);

            _visuals.SetDashing(_dashing.Value && active);
            var knockback = _knockbackDirection.Value;
            _visuals.SetStaggered(_staggered.Value && active, new Vector3(knockback.x, 0f, knockback.y));
        }

        private void UpdateOwner(CrewSession session, bool active)
        {
            if (!active)
            {
                _visuals.SetDashReady(false);
                HidePrompts();
                return;
            }

            if (_fall.IsActive)
            {
                HidePrompts();
                UpdateFall();
                return;
            }

            var now = Time.timeAsDouble;
            if (_input.DashPressed)
            {
                var move = _input.Move;
                TryDash(move.sqrMagnitude > 0.01f ? new Vector3(move.x, 0f, move.y) : transform.forward);
            }

            UpdateCatchHint(now);
            UpdateInteraction();

            _motor.Tick(_aiming ? _input.Move * Tuning.AimMoveFactor : _input.Move, SoftPush(), Time.deltaTime, _aiming && _aimWithPointer);

            if (_dashing.Value != _motor.IsDashing) _dashing.Value = _motor.IsDashing;
            if (_staggered.Value != _motor.IsStaggered) _staggered.Value = _motor.IsStaggered;
            _visuals.SetDashReady(_ownerDash.CanDash(now) && !_motor.IsStaggered);
        }

        /// <summary>Owner: keeps dropping while the body shrinks, then reappears at the respawn point.</summary>
        private void UpdateFall()
        {
            _motor.Tick(Vector2.zero, Vector3.zero, Time.deltaTime);
            var frame = _fall.Tick(Time.deltaTime);
            if (frame.TeleportNow)
            {
                _motor.Teleport(_respawnPosition, _respawnYaw);
                _networkTransform.Teleport(_respawnPosition, transform.rotation, transform.localScale);
            }
            _visuals.SetBodyScale(frame.BodyScale);
            _visuals.SetDashReady(false);
            FadeAlpha = frame.FadeAlpha;
            if (frame.Finished) _falling.Value = false;
        }

        /// <summary>Owner only: starts a dash locally (prediction) and asks the host to validate it.</summary>
        internal bool TryDash(Vector3 direction)
        {
            var now = Time.timeAsDouble;
            if (!IsOwner || _motor.IsStaggered || !_ownerDash.CanDash(now) || !_motor.StartDash(direction)) return false;
            _ownerDash.TryStart(now);
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            RequestDashRpc(new Vector2(direction.x, direction.z));
            return true;
        }

        /// <summary>Owner only: opens a catch, unless a missed one was just tried.</summary>
        internal bool TryCatch()
        {
            var now = Time.timeAsDouble;
            if (!IsOwner || IsCarrying || now < _catchReadyAt) return false;
            _catchReadyAt = now + Tuning.CatchCooldown;
            RequestCatchRpc();
            _aim.FlashCatch(Tuning.CatchWindow);
            return true;
        }

        /// <summary>Walking into someone pushes both apart gently instead of blocking.</summary>
        private Vector3 SoftPush()
        {
            var push = Vector3.zero;
            var minDistance = Tuning.PlayerRadius * 2f;
            var me = transform.position;
            foreach (var other in AllFor(_registeredWith))
            {
                if (other == this || !other.IsSpawned || (Session != null && !Session.IsWalking(other.PlayerId))) continue;
                var offset = me - other.transform.position;
                offset.y = 0f;
                var distance = offset.magnitude;
                if (distance >= minDistance) continue;
                var away = distance > 0.001f ? offset / distance : Quaternion.Euler(0f, OwnerClientId * 137f, 0f) * Vector3.forward;
                push += away * ((minDistance - distance) * Tuning.SoftPushStrength);
            }
            return push;
        }

        /// <summary>
        /// Owner: finds what Interact would do right now (pick up the nearest loose can, or use the nearest
        /// interactable), shows the matching button prompts for this player only, and handles the buttons.
        /// </summary>
        /// <summary>Carries something that can be drunk.</summary>
        public bool CarriesDrink => IsCarrying && CarriedToken == null && !CarriesBattery;

        private bool CarriesBattery =>
            IsCarrying && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(_carried.Value, out var item) && item.TryGetComponent(out CrewBattery _);

        private void UpdateInteraction()
        {
            var room = CrewRoom.Active;
            if (room == null) return;

            var position = transform.position;
            var hands = new HandContent(IsCarrying, CarriedToken, CarriesBattery);
            // While a can is about to arrive only the catch counts; a prompt would also cover the can.
            var interactable = CanCatchNow ? null : room.FindNearestInteractable(position, Tuning.InteractRange, hands);
            var interactableDistance = interactable != null ? FlatDistance(interactable.AnchorPosition, position) : float.MaxValue;
            // Hands full: nothing to pick up. Otherwise the nearer of can and interactable wins.
            CrewCan can = null;
            if (!IsCarrying)
            {
                can = NearestLooseCan(room, position, out var canDistance);
                if (can != null && canDistance > interactableDistance) can = null;
            }

            InteractHint = can != null ? "Pick up" : interactable != null ? interactable.PromptFor(hands) : null;
            var interactLabel = _input.ButtonLabel(PlayerInputReader.InteractAction);
            if (can != null) room.TargetPrompt.Show(can.transform.position + Vector3.up * 0.55f, $"[{interactLabel}] {InteractHint}");
            else if (interactable != null) room.TargetPrompt.Show(interactable.PromptPosition, $"[{interactLabel}] {InteractHint}");
            else room.TargetPrompt.Hide();

            if (_input.InteractPressed)
            {
                if (can != null) RequestPickUpRpc(can.NetworkObjectId);
                else if (interactable != null) RequestInteractRpc(interactable.InteractionId);
            }
            if (IsCarrying && _input.UsePressed) RequestUseRpc();
            if (IsCarrying && _input.DropPressed) RequestDropRpc(HoldPoint.position);
            UpdateThrow();
        }

        /// <summary>
        /// Owner: works out whether pressing catch now would catch a flying can (same zone and window as the host)
        /// and lets that can sparkle.
        /// </summary>
        private void UpdateCatchHint(double now)
        {
            CanCatchNow = false;
            var room = CrewRoom.Active;
            if (room == null) return;
            var ready = !IsCarrying && now >= _catchReadyAt;
            foreach (var prop in room.Props)
            {
                if (!prop.TryGetComponent(out CrewCan can) || !can.IsSpawned || can.NetworkManager != NetworkManager) continue;
                var catchable = ready && IsCatchable(can);
                can.Can.ShowCatchable(catchable);
                CanCatchNow |= catchable;
            }
        }

        private bool IsCatchable(CrewCan can)
        {
            if (!can.IsFlying || can.IsHeld) return false;
            var flight = can.Flight;
            // When the press reaches the host: between now there (halfway between both clocks) and LocalTime,
            // which includes NGO's safety buffer. Both ends have to work. On the host the clocks are equal.
            var latest = NetworkManager.LocalTime.Time;
            var earliest = 0.5 * (latest + NetworkManager.ServerTime.Time);
            var from = Mathf.Max(0f, (float)(latest - flight.PathStartedAt));
            var to = (float)(earliest - flight.PathStartedAt) + Tuning.CatchWindow - CatchHintMargin;

            var offset = flight.Position - transform.position;
            var view = new FlightView(new Vec2(offset.x, offset.z), offset.y,
                new Vec2(flight.Velocity.x, flight.Velocity.z), flight.Velocity.y, flight.Kind == FlightKind.Lob);
            if (!CatchTiming.TryTimeToContact(view, Tuning.ToCatchZone(), Physics.gravity.magnitude, can.Prop.Body.linearDamping,
                    from, to, out var contact)) return false;
            // The host ignores the thrower's own can at first.
            return flight.Thrower != PlayerId || flight.PathStartedAt + contact - flight.LaunchedAt >= Tuning.ThrowerGrace;
        }

        /// <summary>
        /// Owner: hold Throw with a can to aim (flight preview), release to throw along the facing. On
        /// keyboard and mouse the body faces the cursor while aiming; on a gamepad it follows the stick. With empty hands, pressing Throw opens a short catch window for a can flying at you.
        /// </summary>
        private void UpdateThrow()
        {
            if (_input.ThrowPressed)
            {
                if (IsCarrying)
                {
                    _aiming = true;
                    _aimWithPointer = _input.ThrowUsesPointer;
                }
                else TryCatch();
            }
            // Bumped or otherwise lost the can while aiming.
            if (_aiming && !IsCarrying) _aiming = false;

            if (!_aiming)
            {
                _aim.HideArc();
                return;
            }
            if (_aimWithPointer) FacePointer();
            if (!_input.ThrowHeld)
            {
                _aiming = false;
                _aim.HideArc();
                // The owner's facing is sent along: the host's copy of the rotation lags behind.
                RequestThrowRpc(HoldPoint.position, transform.forward);
                return;
            }
            var velocity = transform.forward * Tuning.ThrowSpeed + Vector3.up * Tuning.ThrowLift;
            _aim.ShowArc(HoldPoint.position, velocity, Physics.gravity.magnitude, CarriedDamping(), transform.position.y);
        }

        private void FacePointer()
        {
            var view = Camera.main;
            if (view == null || !_input.TryGetPointerPosition(out var pointer)) return;
            if (PointerAim.TryGetDirection(view.ScreenPointToRay(pointer), transform.position, out var direction)) _motor.Face(direction);
        }

        private float CarriedDamping() =>
            NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(_carried.Value, out var item)
            && item.TryGetComponent(out DashableProp prop) ? prop.Body.linearDamping : 0f;

        private CrewCan NearestLooseCan(CrewRoom room, Vector3 position, out float bestDistance)
        {
            CrewCan best = null;
            bestDistance = float.MaxValue;
            foreach (var prop in room.Props)
            {
                var can = prop.GetComponent<CrewCan>();
                if (can == null || !can.IsSpawned || can.IsHeld || can.IsFlying) continue;
                var distance = FlatDistance(can.transform.position, position);
                if (distance > Tuning.PickupRange || distance >= bestDistance) continue;
                best = can;
                bestDistance = distance;
            }
            return best;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            var offset = a - b;
            offset.y = 0f;
            return offset.magnitude;
        }

        private void HidePrompts()
        {
            InteractHint = null;
            CanCatchNow = false;
            var room = CrewRoom.Active;
            if (room == null) return;
            foreach (var prop in room.Props)
            {
                if (prop.TryGetComponent(out Can can)) can.ShowCatchable(false);
            }
            room.TargetPrompt.Hide();
            _aiming = false;
            _aim.HideArc();
        }

        /// <summary>Owner: ends the mission; the host accepts it from pilot and engineer.</summary>
        public void RequestReturn() => RequestReturnRpc();

        // ---------- host side ----------

        internal bool HostDashActive(double now) => _hostDash.IsActive(now);
        internal Vec2 HostDashDirection => _hostDashDirection;
        internal bool HostIsStaggered(double now) => now < _hostStaggerUntil || _staggered.Value;
        internal bool HostRegisterHit(ulong targetId) => _hostHitsThisDash.Add(targetId);
        internal bool HostRegisterPropHit(DashableProp prop) => _hostPropHitsThisDash.Add(prop);

        internal void SetSlot(int slot) => _slot.Value = slot;

        internal void HostSetCarried(ulong canObjectId) => _carried.Value = canObjectId;

        internal void SendKnockback(Knockback knockback, double now)
        {
            if (Session != null) Session.ForceDrop(this);
            _hostStaggerUntil = now + knockback.Duration;
            _hostDash.Cancel(now);
            KnockbackRpc(new Vector2(knockback.InitialVelocity.X, knockback.InitialVelocity.Z), knockback.Duration);
        }

        /// <summary>Host: this player caught a flying can; everyone sees the flyout.</summary>
        internal void SendCaught() => CaughtRpc();

        internal void SendTeleport(Vector3 position, float yawDegrees) => TeleportRpc(position, yawDegrees);

        /// <summary>Host: this player fell out of the level; they play the fall sequence and come back at the respawn point.</summary>
        internal void SendFallOut(Vector3 respawnPosition, float yawDegrees)
        {
            if (Session != null) Session.ForceDrop(this);
            FallOutRpc(respawnPosition, yawDegrees);
        }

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
            _hostPropHitsThisDash.Clear();
        }

        [Rpc(SendTo.Server)]
        private void RequestInteractRpc(string interactionId)
        {
            if (Session != null) Session.HandleInteract(this, interactionId);
        }

        [Rpc(SendTo.Server)]
        private void RequestPickUpRpc(ulong canObjectId)
        {
            if (Session != null) Session.HandlePickUp(this, canObjectId);
        }

        [Rpc(SendTo.Server)]
        private void RequestDropRpc(Vector3 handPosition)
        {
            if (Session != null) Session.HandleDrop(this, handPosition);
        }

        [Rpc(SendTo.Server)]
        private void RequestThrowRpc(Vector3 handPosition, Vector3 direction)
        {
            if (Session != null) Session.HandleThrow(this, handPosition, direction);
        }

        [Rpc(SendTo.Server)]
        private void RequestCatchRpc()
        {
            if (Session != null) Session.HandleCatch(this);
        }

        [Rpc(SendTo.Server)]
        private void RequestUseRpc()
        {
            if (Session != null) Session.HandleUse(this);
        }

        [Rpc(SendTo.Server)]
        private void RequestReturnRpc()
        {
            if (Session != null) Session.RequestReturn(this);
        }

        [Rpc(SendTo.Everyone)]
        private void CaughtRpc()
        {
            _visuals.PlayCatchFlyout();
            // As on the host: a successful catch allows the next one right away.
            _catchReadyAt = double.NegativeInfinity;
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
            _knockbackDirection.Value = velocity.sqrMagnitude > 0.0001f ? velocity.normalized : Vector2.zero;
            _motor.ApplyKnockback(new Knockback(new Vec2(velocity.x, velocity.y), duration));
        }

        [Rpc(SendTo.Owner)]
        private void FallOutRpc(Vector3 respawnPosition, float yawDegrees)
        {
            if (_fall.IsActive) return;
            _respawnPosition = respawnPosition;
            _respawnYaw = yawDegrees;
            _motor.CancelDash();
            _fall.Start();
            _falling.Value = true;
        }

        [Rpc(SendTo.Owner)]
        private void TeleportRpc(Vector3 position, float yawDegrees)
        {
            // A host placement (e.g. returning from the mission) wins over a running fall.
            if (_fall.IsActive)
            {
                _fall.Stop();
                _falling.Value = false;
                FadeAlpha = 0f;
                _visuals.SetBodyScale(1f);
            }
            _motor.Teleport(position, yawDegrees);
            _networkTransform.Teleport(position, transform.rotation, transform.localScale);
        }
    }
}
