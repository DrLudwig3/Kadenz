using System.Collections.Generic;
using Kadenz.Core;
using Kadenz.Hub;
using Unity.Netcode;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>
    /// Host-side: cans from vending machines (cooldown, cap on live cans; the oldest loose can goes when
    /// the cap is reached), carrying them, dropping them, and drinking them (the can becomes short-lived trash).
    /// Tokens and batteries on the engineering deck are carried, dropped, thrown and caught the same way.
    /// </summary>
    internal sealed class CanSupply
    {
        // A drop position sent by the carrier is trusted only this close to where the host sees their hand.
        private const float DropPositionTolerance = 1.5f;
        // Picking up allows a little more than the client-side range, for network delay.
        private const float PickupTolerance = 0.5f;
        // A flying can this much (m/s) off its computed velocity has hit something.
        private const float BounceSpeedChange = 1f;

        private readonly NetworkManager _networkManager;
        private readonly NetworkObject _canPrefab;
        private readonly NetworkObject _trashPrefab;
        private readonly NetworkObject _tokenPrefab;
        private readonly NetworkObject _batteryPrefab;
        private readonly int _maxLooseTokens;
        private readonly HubTuning _tuning;
        private readonly Dispenser _dispenser;
        private readonly ThrowCatch _throws;
        private readonly LinkedList<CrewCan> _live = new LinkedList<CrewCan>();
        private readonly LinkedList<CrewCan> _tokens = new LinkedList<CrewCan>();
        private readonly LinkedList<CrewCan> _batteries = new LinkedList<CrewCan>();
        private readonly List<(NetworkObject trash, double despawnAt)> _trash = new List<(NetworkObject, double)>();

        public CanSupply(NetworkManager networkManager, NetworkObject canPrefab, NetworkObject trashPrefab, NetworkObject tokenPrefab,
            NetworkObject batteryPrefab, HubTuning tuning, int maxLooseTokens)
        {
            _networkManager = networkManager;
            _canPrefab = canPrefab;
            _trashPrefab = trashPrefab;
            _tokenPrefab = tokenPrefab;
            _batteryPrefab = batteryPrefab;
            _maxLooseTokens = maxLooseTokens;
            _tuning = tuning;
            _dispenser = new Dispenser(tuning.ToDispenserConfig());
            _throws = new ThrowCatch(tuning.ToThrowConfig());
        }

        public int LiveCount
        {
            get
            {
                Prune();
                return _live.Count;
            }
        }

        public int TrashCount => _trash.Count;
        public int TokenCount => _tokens.Count;
        public int BatteryCount => _batteries.Count;
        public int FlyingCount => _throws.FlyingCount;

        // ---------- vending ----------

        /// <summary>
        /// A can comes out of <paramref name="machine"/>: lobbed at <paramref name="user"/> (a throw they can catch)
        /// or, with <see cref="HubTuning.VendingLobTime"/> 0, simply pushed out of the slot.
        /// </summary>
        public void Dispense(VendingMachine machine, CrewPlayer user, double now)
        {
            if (_canPrefab == null || machine.DispensePoint == null) return;
            Prune();
            if (!_dispenser.TryDispense(now, out var evictOldest)) return;
            if (evictOldest) EvictOldestLoose(_live);

            var point = machine.DispensePoint;
            var instance = Object.Instantiate(_canPrefab, point.position, point.rotation);
            instance.SpawnWithOwnership(NetworkManager.ServerClientId);
            _live.AddLast(instance.GetComponent<CrewCan>());

            var body = instance.GetComponent<Rigidbody>();
            if (body == null || body.isKinematic) return;
            if (_tuning.VendingLobTime > 0f && user != null)
            {
                var target = user.Position + Vector3.up * _tuning.VendingLobTargetHeight;
                // Set, not AddForce: the flight check reads the velocity before the next physics step.
                body.linearVelocity = LobVelocity(point.position, target, body.linearDamping);
                // Tumbles around the slot's axis: a can tumbling towards the machine's face rubs on it and falls short.
                body.angularVelocity = point.forward * (Random.value < 0.5f ? -_tuning.ThrowSpin : _tuning.ThrowSpin);
                // The machine is nobody's player, so the user gets no thrower grace: catch it or be hit.
                _throws.Launch(instance.NetworkObjectId, CrewSession.NoPlayer, now, _tuning.VendingLobTime);
                PublishLaunch(_live.Last.Value, FlightKind.Lob, CrewSession.NoPlayer, point.position, body.linearVelocity);
            }
            else
            {
                var spin = new Vector3(Random.Range(-3f, 3f), Random.Range(-6f, 6f), Random.Range(-3f, 3f));
                body.AddTorque(spin, ForceMode.VelocityChange);
                body.AddForce(point.forward * _tuning.CanEjectSpeed + Vector3.up * 0.5f, ForceMode.VelocityChange);
            }
        }

        // Start velocity that reaches the target after VendingLobTime under gravity and the can's damping.
        private Vector3 LobVelocity(Vector3 from, Vector3 to, float damping)
        {
            var time = _tuning.VendingLobTime;
            var offset = to - from;
            var gravity = Physics.gravity.y;
            return new Vector3(
                ThrowArc.StartSpeed(offset.x, 0f, damping, time),
                ThrowArc.StartSpeed(offset.y, gravity, damping, time),
                ThrowArc.StartSpeed(offset.z, 0f, damping, time));
        }

        // A carried can is never taken out of someone's hand to make room.
        private static void EvictOldestLoose(LinkedList<CrewCan> items)
        {
            for (var node = items.First; node != null; node = node.Next)
            {
                if (node.Value.IsHeld) continue;
                var can = node.Value;
                items.Remove(node);
                if (can.IsSpawned) can.NetworkObject.Despawn();
                return;
            }
            // Every can is carried: allow one more over the cap rather than refusing silently.
        }

        // ---------- tokens ----------

        /// <summary>Puts a new token into a player's empty hands.</summary>
        public void GiveToken(CrewPlayer player, char symbol)
        {
            if (!player.IsCarrying) GiveTo(player, SpawnToken(symbol, player.HoldPoint.position));
        }

        /// <summary>A token flies out of a socket onto the deck.</summary>
        public void SpillToken(char symbol, Vector3 position, Vector3 velocity)
        {
            var body = SpawnToken(symbol, position).Prop.Body;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * (_tuning.ThrowSpin * 0.3f);
        }

        /// <summary>Takes the carried token out of the game and returns it; null when the player carries none.</summary>
        public char? TakeToken(CrewPlayer player)
        {
            var symbol = player.CarriedToken;
            if (symbol == null || !TryGetCarried(player, out var item)) return null;
            Remove(item.NetworkObject);
            return symbol;
        }

        private CrewCan SpawnToken(char symbol, Vector3 position)
        {
            if (_tokens.Count >= _maxLooseTokens) EvictOldestLoose(_tokens);
            var instance = Object.Instantiate(_tokenPrefab, position, Quaternion.identity);
            instance.SpawnWithOwnership(NetworkManager.ServerClientId);
            instance.GetComponent<CrewToken>().HostSetSymbol(symbol);
            var item = instance.GetComponent<CrewCan>();
            _tokens.AddLast(item);
            return item;
        }

        // ---------- batteries ----------

        /// <summary>A battery falls from <paramref name="position"/>.</summary>
        public void DropBattery(Vector3 position)
        {
            var instance = Object.Instantiate(_batteryPrefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            instance.SpawnWithOwnership(NetworkManager.ServerClientId);
            _batteries.AddLast(instance.GetComponent<CrewCan>());
        }

        /// <summary>Takes the carried battery out of the game; false when the player carries none.</summary>
        public bool TakeBattery(CrewPlayer player)
        {
            if (!TryGetCarried(player, out var item) || !_batteries.Contains(item)) return false;
            Remove(item.NetworkObject);
            return true;
        }

        // ---------- carrying ----------

        public void PickUp(CrewPlayer player, ulong canObjectId)
        {
            if (player.IsCarrying || !TryGetCan(canObjectId, out var can) || can.IsHeld) return;
            // A flying can has to be caught.
            if (_throws.IsInFlight(canObjectId)) return;
            var offset = can.transform.position - player.Position;
            offset.y = 0f;
            if (offset.magnitude > _tuning.PickupRange + PickupTolerance) return;

            GiveTo(player, can);
        }

        private void GiveTo(CrewPlayer player, CrewCan can)
        {
            _throws.Land(can.NetworkObjectId);
            can.HostSetHolder(player.PlayerId);
            player.HostSetCarried(can.NetworkObjectId);
            can.Prop.SetCarried(true, Vector3.zero, Vector3.zero);
        }

        /// <summary>Lets go of the carried can at the carrier's hand, pushed gently forward.</summary>
        public void Drop(CrewPlayer player, Vector3 reportedHandPosition)
        {
            if (!TryGetCarried(player, out var can)) return;
            Release(player, can, TrustedHandPosition(player, reportedHandPosition), player.transform.forward * _tuning.DropSpeed);
        }

        private static Vector3 TrustedHandPosition(CrewPlayer player, Vector3 reported)
        {
            var hand = player.HoldPoint.position;
            return (reported - hand).magnitude <= DropPositionTolerance ? reported : hand;
        }

        /// <summary>Throws the carried can along <paramref name="reportedDirection"/> (the carrier's facing) in a flat arc.</summary>
        public void Throw(CrewPlayer player, Vector3 reportedHandPosition, Vector3 reportedDirection, double now)
        {
            if (!TryGetCarried(player, out var can)) return;
            var position = TrustedHandPosition(player, reportedHandPosition);
            reportedDirection.y = 0f;
            var direction = reportedDirection.sqrMagnitude > 0.01f ? reportedDirection.normalized : player.transform.forward;
            var velocity = direction * _tuning.ThrowSpeed + Vector3.up * _tuning.ThrowLift;
            Release(player, can, position, velocity);

            // Tumbles end over end, away from the thrower.
            can.Prop.Body.angularVelocity = Vector3.Cross(Vector3.up, direction) * _tuning.ThrowSpin;
            _throws.Launch(can.NetworkObjectId, player.PlayerId, now);
            PublishLaunch(can, FlightKind.Throw, player.PlayerId, position, velocity);
        }

        private void PublishLaunch(CrewCan can, FlightKind kind, ulong thrower, Vector3 position, Vector3 velocity)
        {
            var now = _networkManager.ServerTime.Time;
            can.HostSetFlight(new CanFlight
            {
                Kind = kind, Thrower = thrower, LaunchedAt = now, PathStartedAt = now, Position = position, Velocity = velocity,
            });
        }

        // Clears the published flight once the can landed, and publishes a new path when it bounced off something.
        private void UpdatePublishedFlight(CrewCan can)
        {
            if (!can.IsFlying) return;
            if (!_throws.IsInFlight(can.NetworkObjectId))
            {
                can.HostSetFlight(default);
                return;
            }
            var flight = can.Flight;
            var body = can.Prop.Body;
            var now = _networkManager.ServerTime.Time;
            var time = (float)(now - flight.PathStartedAt);
            var damping = body.linearDamping;
            var expected = new Vector3(
                ThrowArc.SpeedAt(flight.Velocity.x, 0f, damping, time),
                ThrowArc.SpeedAt(flight.Velocity.y, Physics.gravity.y, damping, time),
                ThrowArc.SpeedAt(flight.Velocity.z, 0f, damping, time));
            if ((body.linearVelocity - expected).magnitude < BounceSpeedChange) return;
            flight.PathStartedAt = now;
            flight.Position = body.position;
            flight.Velocity = body.linearVelocity;
            can.HostSetFlight(flight);
        }

        /// <summary>The player pressed Throw with empty hands: a can reaching them in the next moment is caught.</summary>
        public void OpenCatch(CrewPlayer player, double now)
        {
            if (!player.IsCarrying) _throws.OpenCatch(player.PlayerId, now);
        }

        /// <summary>The carrier was bumped, fell out or left: the can falls where their hand is.</summary>
        public void ForceDrop(CrewPlayer player)
        {
            if (!TryGetCarried(player, out var can)) return;
            Release(player, can, player.HoldPoint.position, Vector3.zero);
        }

        /// <summary>Drinks the carried can: it disappears and a crushed can is tossed away.</summary>
        public void Use(CrewPlayer player, double now)
        {
            if (!TryGetCarried(player, out var can) || !_live.Contains(can)) return;
            var hand = player.HoldPoint.position;
            player.HostSetCarried(CrewPlayer.NothingCarried);
            can.HostSetHolder(CrewSession.NoPlayer);
            Remove(can.NetworkObject);
            SpawnTrash(hand, player.transform, now);
        }

        private void Release(CrewPlayer player, CrewCan can, Vector3 position, Vector3 velocity)
        {
            player.HostSetCarried(CrewPlayer.NothingCarried);
            can.HostSetHolder(CrewSession.NoPlayer);
            can.Prop.SetCarried(false, position, velocity);
        }

        private void SpawnTrash(Vector3 position, Transform drinker, double now)
        {
            if (_trashPrefab == null) return;
            var instance = Object.Instantiate(_trashPrefab, position, Random.rotation);
            instance.SpawnWithOwnership(NetworkManager.ServerClientId);
            _trash.Add((instance, now + _tuning.TrashLifetime));

            var body = instance.GetComponent<Rigidbody>();
            if (body != null && !body.isKinematic)
            {
                // Tossed over the shoulder, to a random side.
                var side = drinker.right * Random.Range(-1f, 1f);
                var direction = (-drinker.forward + side).normalized;
                body.AddForce(direction * _tuning.TrashTossSpeed + Vector3.up * 2.5f, ForceMode.VelocityChange);
                body.AddTorque(Random.insideUnitSphere * 12f, ForceMode.VelocityChange);
            }
        }

        // ---------- per frame ----------

        /// <summary>Host: carried cans follow their carrier's hand; flying cans hit or are caught; old trash disappears.</summary>
        public void Update(IReadOnlyList<CrewPlayer> players, double now)
        {
            UpdateFlights(players, now);

            foreach (var can in _live) UpdateItem(can);
            foreach (var token in _tokens) UpdateItem(token);
            foreach (var battery in _batteries) UpdateItem(battery);

            for (var i = _trash.Count - 1; i >= 0; i--)
            {
                var (trash, despawnAt) = _trash[i];
                if (trash != null && trash.IsSpawned && now < despawnAt) continue;
                if (trash != null && trash.IsSpawned) trash.Despawn();
                _trash.RemoveAt(i);
            }
        }

        private void UpdateItem(CrewCan item)
        {
            if (item == null) return;
            if (item.IsSpawned) UpdatePublishedFlight(item);
            if (!item.IsHeld) return;
            var holder = CrewPlayer.FindFor(_networkManager, item.Holder);
            if (holder != null) item.Prop.MoveCarried(holder.HoldPoint.position, holder.HoldPoint.rotation);
        }

        private void UpdateFlights(IReadOnlyList<CrewPlayer> players, double now)
        {
            foreach (var id in _throws.FlyingItems())
            {
                if (!TryGetCan(id, out var can) || can.IsHeld)
                {
                    _throws.Land(id);
                    continue;
                }
                var body = can.Prop.Body;
                var slow = body.linearVelocity.magnitude < _tuning.ThrowMinFlightSpeed && _throws.MayLandWhenSlow(id, now);
                if (_throws.HasTimedOut(id, now) || slow)
                {
                    _throws.Land(id);
                    continue;
                }
                // A lob starts right next to its target (the machine's user): it touches nobody on its way up.
                if (_throws.IsLob(id) && body.linearVelocity.y > 0f) continue;
                foreach (var player in players)
                {
                    if (player == null || !player.IsSpawned || player.IsFalling) continue;
                    if (TryResolveContact(can, body, player, now)) break;
                }
            }
        }

        // Cans pass through players physically (no climbing on them), so touching is checked here.
        private bool TryResolveContact(CrewCan can, Rigidbody body, CrewPlayer player, double now)
        {
            var offset = body.position - player.Position;
            var handsEmpty = !player.IsCarrying;
            var zone = handsEmpty && _throws.IsCatching(player.PlayerId, now) ? _tuning.ToCatchZone() : _tuning.ToHitZone();
            if (!zone.Contains(new Vec2(offset.x, offset.z), offset.y)) return false;
            offset.y = 0f;

            var velocity = body.linearVelocity;
            switch (_throws.Resolve(can.NetworkObjectId, player.PlayerId, handsEmpty, player.HostIsStaggered(now), now))
            {
                case ThrowContact.Catch:
                    GiveTo(player, can);
                    player.SendCaught();
                    return true;
                case ThrowContact.Hit:
                    var flat = new Vector3(velocity.x, 0f, velocity.z);
                    var direction = flat.sqrMagnitude > 0.01f ? flat.normalized : -offset.normalized;
                    player.SendKnockback(new Knockback(new Vec2(direction.x, direction.z) * _tuning.ThrowHitImpulse, _tuning.StaggerDuration), now);
                    // Bounces off the player.
                    body.linearVelocity = new Vector3(-velocity.x * 0.25f, 1.5f, -velocity.z * 0.25f);
                    return true;
                default:
                    return false;
            }
        }

        // ---------- bookkeeping ----------

        /// <summary>Removes a can or a piece of trash (fell off the balcony, reset).</summary>
        public void Remove(NetworkObject prop)
        {
            if (prop == null) return;
            var can = prop.GetComponent<CrewCan>();
            var isCan = can != null && _live.Remove(can);
            if (isCan) _dispenser.OnItemRemoved();
            if (isCan || (can != null && (_tokens.Remove(can) || _batteries.Remove(can))))
            {
                if (can.IsHeld)
                {
                    var holder = CrewPlayer.FindFor(_networkManager, can.Holder);
                    if (holder != null) holder.HostSetCarried(CrewPlayer.NothingCarried);
                    can.HostSetHolder(CrewSession.NoPlayer);
                }
            }
            _trash.RemoveAll(t => t.trash == prop);
            if (prop.IsSpawned) prop.Despawn();
        }

        /// <summary>The scene changes: NGO would carry runtime-spawned objects over into the next one.</summary>
        public void Clear()
        {
            foreach (var can in _live) DespawnItem(can != null ? can.NetworkObject : null);
            foreach (var token in _tokens) DespawnItem(token != null ? token.NetworkObject : null);
            foreach (var battery in _batteries) DespawnItem(battery != null ? battery.NetworkObject : null);
            foreach (var (trash, _) in _trash) DespawnItem(trash);
            _live.Clear();
            _tokens.Clear();
            _batteries.Clear();
            _trash.Clear();
            _dispenser.Clear();
            _throws.Clear();
        }

        private static void DespawnItem(NetworkObject item)
        {
            if (item != null && item.IsSpawned) item.Despawn();
        }

        private bool TryGetCan(ulong objectId, out CrewCan can)
        {
            can = null;
            if (!_networkManager.SpawnManager.SpawnedObjects.TryGetValue(objectId, out var networkObject)) return false;
            can = networkObject.GetComponent<CrewCan>();
            return can != null && (_live.Contains(can) || _tokens.Contains(can) || _batteries.Contains(can));
        }

        private bool TryGetCarried(CrewPlayer player, out CrewCan can)
        {
            can = null;
            return player.IsCarrying && TryGetCan(player.CarriedObjectId, out can) && can.Holder == player.PlayerId;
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
