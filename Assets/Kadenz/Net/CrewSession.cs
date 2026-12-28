using System.Collections.Generic;
using Kadenz.Core;
using Kadenz.Core.Sequences;
using Kadenz.Hub;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kadenz.Net
{
    /// <summary>
    /// Host-authoritative state of the crew room and the engineering deck, spawned once by the host and kept across scene loads.
    /// The host runs the Core rules (<see cref="RoleSlots"/>, <see cref="HubFlow"/>) and the bump
    /// referee; clients only read the replicated values.
    /// </summary>
    public sealed class CrewSession : NetworkBehaviour
    {
        public const ulong NoPlayer = ulong.MaxValue;

        [SerializeField] private HubTuning _tuning;
        [SerializeField] private NetworkObject _canPrefab;
        [SerializeField] private NetworkObject _trashPrefab;
        [SerializeField] private NetworkObject _tokenPrefab;
        [SerializeField] private NetworkObject _batteryPrefab;
        [SerializeField] private MissionLink _mission;

        private readonly NetworkVariable<FlowState> _state = new NetworkVariable<FlowState>(FlowState.Idle);
        private readonly NetworkVariable<float> _countdown = new NetworkVariable<float>(-1f);
        private readonly NetworkVariable<ulong> _engineer = new NetworkVariable<ulong>(NoPlayer);
        private readonly NetworkVariable<ulong> _pilot = new NetworkVariable<ulong>(NoPlayer);
        private readonly NetworkVariable<ulong> _launchedEngineer = new NetworkVariable<ulong>(NoPlayer);
        private readonly NetworkVariable<ulong> _launchedPilot = new NetworkVariable<ulong>(NoPlayer);
        private readonly NetworkVariable<bool> _areaReady = new NetworkVariable<bool>(false);
        private readonly NetworkVariable<bool> _soloOnDeck = new NetworkVariable<bool>(false);

        // Host only.
        private readonly List<CrewPlayer> _players = new List<CrewPlayer>();
        // Players walking around right now; in a mission that is everyone but the pilot.
        private readonly List<CrewPlayer> _walkers = new List<CrewPlayer>();
        private readonly List<PlayerPosition> _positions = new List<PlayerPosition>();
        private readonly ZoneArea[] _zoneAreas = new ZoneArea[Roles.Count];
        private RoleSlots _slots;
        private HubFlow _flow;
        private ZoneTracker _zoneTracker;
        private BumpReferee _referee;
        private CanSupply _cans;
        private readonly List<DashableProp> _lostProps = new List<DashableProp>();
        private readonly List<(DashableProp prop, double respawnAt)> _pendingRespawns = new List<(DashableProp, double)>();
        private string _pendingScene;

        // After the host places a player, their old position is still replicated until the owner has
        // applied the teleport. Until then the player is ignored for zones, so a stale position inside
        // a zone cannot start a countdown right after returning from the mission.
        private const float PlacementTolerance = 0.5f;
        private const float PlacementTimeout = 3f;
        private readonly Dictionary<ulong, (Vector3 target, float deadline)> _pendingPlacements =
            new Dictionary<ulong, (Vector3, float)>();

        // Keyed by NetworkManager so several managers in one process (integration tests) stay apart.
        private static readonly Dictionary<NetworkManager, CrewSession> s_byManager = new Dictionary<NetworkManager, CrewSession>();
        private NetworkManager _registeredWith;

        // Entering Play mode does not reload scripts in this project, so statics survive from the last run.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_byManager.Clear();

        /// <summary>The session of the running game (the game has one network manager).</summary>
        public static CrewSession Current => For(NetworkManager.Singleton);

        public static CrewSession For(NetworkManager networkManager) =>
            networkManager != null && s_byManager.TryGetValue(networkManager, out var session) ? session : null;

        public FlowState State => _state.Value;

        /// <summary>Seconds left in the launch countdown, negative when none runs.</summary>
        public float Countdown => _countdown.Value;

        public MissionLink Mission => _mission;

        /// <summary>True while players are in the crew room and can move (not launching or in the mission).</summary>
        public bool InCrewRoom =>
            _areaReady.Value && (_state.Value == FlowState.Idle || _state.Value == FlowState.Counting);

        public bool InMission => _areaReady.Value && _state.Value == FlowState.InMission;

        /// <summary>One player has both roles and changes seats (testing alone).</summary>
        public bool IsSolo => LaunchedPilot != NoPlayer && LaunchedPilot == LaunchedEngineer;

        /// <summary>True while this player walks around: in the crew room, or on the engineering deck.</summary>
        public bool IsWalking(ulong playerId) =>
            InCrewRoom || (InMission && (playerId != LaunchedPilot || (IsSolo && _soloOnDeck.Value)));

        public ulong OccupantOf(Role role) => role == Role.Pilot ? _pilot.Value : _engineer.Value;
        public ulong LaunchedPilot => _launchedPilot.Value;
        public ulong LaunchedEngineer => _launchedEngineer.Value;

        public ulong LocalPlayerId => NetworkManager != null ? NetworkManager.LocalClientId : NoPlayer;

        // Exposed for tests.
        internal RoleSlots Slots => _slots;
        internal HubFlow Flow => _flow;
        internal int LiveCans => _cans?.LiveCount ?? 0;
        internal int LiveTrash => _cans?.TrashCount ?? 0;
        internal int LiveTokens => _cans?.TokenCount ?? 0;
        internal int LiveBatteries => _cans?.BatteryCount ?? 0;

        /// <summary>Tests only: the test loads the scenes itself and reports them.</summary>
        internal bool SkipSceneLoads { get; set; }

        /// <summary>Tests only: use other tuning (e.g. a longer countdown). Must be called before spawning.</summary>
        internal void SetTuningForTests(HubTuning tuning) => _tuning = tuning;

        public override void OnNetworkSpawn()
        {
            _registeredWith = NetworkManager;
            s_byManager[_registeredWith] = this;
            if (!IsServer) return;

            _slots = new RoleSlots();
            _flow = new HubFlow(_slots, _tuning.ToFlowConfig());
            _zoneTracker = new ZoneTracker(_slots);
            _referee = new BumpReferee(_tuning);
            _cans = new CanSupply(NetworkManager, _canPrefab, _trashPrefab, _tokenPrefab, _batteryPrefab, _tuning, _mission.Tuning.MaxLooseTokens);
            _flow.StateChanged += OnFlowStateChanged;
            NetworkManager.SceneManager.OnLoadEventCompleted += OnLoadEventCompleted;

            foreach (var player in CrewPlayer.AllFor(NetworkManager)) RegisterPlayer(player);
        }

        public override void OnNetworkDespawn()
        {
            if (_registeredWith != null && s_byManager.TryGetValue(_registeredWith, out var current) && current == this)
                s_byManager.Remove(_registeredWith);
            if (!IsServer) return;
            _flow.StateChanged -= OnFlowStateChanged;
            if (NetworkManager != null && NetworkManager.SceneManager != null)
                NetworkManager.SceneManager.OnLoadEventCompleted -= OnLoadEventCompleted;
        }

        // ---------- players ----------

        internal void RegisterPlayer(CrewPlayer player)
        {
            if (!IsServer || _players.Contains(player)) return;
            player.SetSlot(LowestFreeSlot());
            _players.Add(player);
            if (_areaReady.Value) Place(player);
        }

        internal void UnregisterPlayer(CrewPlayer player)
        {
            if (!IsServer || !_players.Contains(player)) return;
            _cans.ForceDrop(player);
            _players.Remove(player);
            _pendingPlacements.Remove(player.PlayerId);
            _flow.OnPlayerRemoved(player.PlayerId);
            PublishState();
        }

        private int LowestFreeSlot()
        {
            for (var slot = 0; ; slot++)
            {
                var taken = false;
                foreach (var p in _players) taken |= p.Slot == slot;
                if (!taken) return slot;
            }
        }

        private void Place(CrewPlayer player)
        {
            var room = CrewRoom.Active;
            if (room == null) return;
            var spawn = room.SpawnPoint(player.Slot);
            _pendingPlacements[player.PlayerId] = (spawn.position, Time.time + PlacementTimeout);
            player.SendTeleport(spawn.position, spawn.eulerAngles.y);
        }

        private bool IsPlaced(CrewPlayer player)
        {
            if (!_pendingPlacements.TryGetValue(player.PlayerId, out var pending)) return true;
            var offset = player.transform.position - pending.target;
            offset.y = 0f;
            if (offset.magnitude > PlacementTolerance && Time.time < pending.deadline) return false;
            _pendingPlacements.Remove(player.PlayerId);
            return true;
        }

        internal void HandleInteract(CrewPlayer player, string interactionId)
        {
            var room = CrewRoom.Active;
            if (!IsWalking(player.PlayerId) || room == null || !room.TryGetInteractable(interactionId, out var target)) return;
            if (!target.IsInRange(player.transform.position, _tuning.InteractRange)) return;
            switch (target)
            {
                case VendingMachine machine: _cans.Dispense(machine, player, Time.timeAsDouble); break;
                case TokenSocket socket: UseSocket(player, socket); break;
                case TokenCrate crate: UseCrate(player, crate); break;
                case MachineRoom _:
                    if (_cans.TakeBattery(player)) _mission.HostStoreBattery();
                    break;
                case TriggerSwitch trigger: _mission.HostCycleTrigger(trigger.Slot); break;
                default: target.HandleInteractOnHost(player.PlayerId); break;
            }
        }

        // ---------- building sequences ----------

        /// <summary>Inserts the carried token, takes the one in the socket, or swaps them.</summary>
        private void UseSocket(CrewPlayer player, TokenSocket socket)
        {
            var inHand = _cans.TakeToken(player);
            // Something else in the hands.
            if (player.IsCarrying) return;
            var previous = _mission.HostExchange(socket.Slot, socket.Socket, inHand ?? TokenDefinition.Empty);
            if (previous != TokenDefinition.Empty) _cans.GiveToken(player, previous);
        }

        private void UseCrate(CrewPlayer player, TokenCrate crate)
        {
            if (_cans.TakeToken(player) == null) _cans.GiveToken(player, crate.Token);
        }

        /// <summary>Host: a hit knocked a token out of its socket; it lands on the catwalk in front of the niche.</summary>
        internal void HostSpillToken(int slot, int socket, char token)
        {
            var deck = EngineeringDeck.Active;
            if (deck == null || !InMission) return;
            var from = deck.SocketAt(slot, socket);
            var direction = from.Outward + Vector3.Cross(Vector3.up, from.Outward) * Random.Range(-0.4f, 0.4f);
            _cans.SpillToken(token, from.TokenPosition, direction * _mission.Tuning.KnockOutSpeed + Vector3.up * _mission.Tuning.KnockOutLift);
        }

        /// <summary>Host: the pilot caught a crate; its battery comes down on the stern deck. False outside a mission.</summary>
        internal bool HostDropBattery()
        {
            var deck = EngineeringDeck.Active;
            if (deck == null || !InMission) return false;
            var aside = Random.insideUnitCircle * _mission.Tuning.BatteryScatter;
            _cans.DropBattery(deck.CargoDrop + new Vector3(aside.x, 0f, aside.y));
            return true;
        }

        // ---------- carrying cans ----------

        internal void HandlePickUp(CrewPlayer player, ulong canObjectId)
        {
            if (IsWalking(player.PlayerId) && !player.IsFalling) _cans.PickUp(player, canObjectId);
        }

        internal void HandleDrop(CrewPlayer player, Vector3 handPosition)
        {
            if (IsWalking(player.PlayerId)) _cans.Drop(player, handPosition);
        }

        internal void HandleThrow(CrewPlayer player, Vector3 handPosition, Vector3 direction)
        {
            if (IsWalking(player.PlayerId)) _cans.Throw(player, handPosition, direction, Time.timeAsDouble);
        }

        internal void HandleCatch(CrewPlayer player)
        {
            if (IsWalking(player.PlayerId) && !player.IsFalling) _cans.OpenCatch(player, Time.timeAsDouble);
        }

        internal void HandleUse(CrewPlayer player)
        {
            if (IsWalking(player.PlayerId)) _cans.Use(player, Time.timeAsDouble);
        }

        internal void ForceDrop(CrewPlayer player)
        {
            if (IsServer && _cans != null) _cans.ForceDrop(player);
        }

        internal void RequestReturn(CrewPlayer player)
        {
            if (_flow.IsLaunchedCrew(player.PlayerId)) _flow.RequestReturn();
        }

        /// <summary>Host, alone in the crew room: fly and build by changing seats.</summary>
        public void LaunchSolo()
        {
            if (!IsServer || !InCrewRoom || _players.Count != 1) return;
            _flow.LaunchSolo(_players[0].PlayerId);
            PublishState();
        }

        /// <summary>Host in a solo mission: from the cockpit to the deck and back. The ship flies on.</summary>
        public void ChangeSoloSeat()
        {
            if (IsServer && IsSolo && InMission) _soloOnDeck.Value = !_soloOnDeck.Value;
        }

        // ---------- playtest cheats (host only, see CrewCheats) ----------

        /// <summary>Puts the two lowest-slot players into the engineer and pilot zones; the normal countdown follows.</summary>
        internal void CheatOccupyBothZones()
        {
            var room = CrewRoom.Active;
            if (!IsServer || !InCrewRoom || room == null || _players.Count < 2)
            {
                Debug.Log("[Cheat] Launch needs the crew room and at least two players.");
                return;
            }
            var crew = new List<CrewPlayer>(_players);
            crew.Sort((a, b) => a.Slot.CompareTo(b.Slot));
            crew[0].SendTeleport(room.ZoneFor(Role.Engineer).Anchor.position, 0f);
            crew[1].SendTeleport(room.ZoneFor(Role.Pilot).Anchor.position, 0f);
        }

        internal void CheatReturn()
        {
            if (IsServer) _flow.RequestReturn();
        }

        internal void CheatResetPlayers()
        {
            if (!IsServer) return;
            foreach (var player in _players)
            {
                if (IsWalking(player.PlayerId)) Place(player);
            }
        }

        internal void CheatResetProps()
        {
            var room = CrewRoom.Active;
            if (!IsServer || room == null) return;
            _lostProps.Clear();
            _lostProps.AddRange(room.Props);
            foreach (var prop in _lostProps)
            {
                if (prop.WhenLost == LostBehaviour.Disappear) _cans.Remove(prop.GetComponent<NetworkObject>());
                else PlaceProp(prop, prop.HomePosition, prop.HomeRotation);
            }
            _pendingRespawns.Clear();
        }

        // ---------- host loop ----------

        private void Update()
        {
            if (!IsServer || !IsSpawned) return;

            var room = CrewRoom.Active;
            if (room != null && (InCrewRoom || InMission))
            {
                _walkers.Clear();
                foreach (var player in _players)
                {
                    if (IsWalking(player.PlayerId)) _walkers.Add(player);
                }
                if (InCrewRoom) UpdateZones(room);
                _referee.Update(_walkers, room.Props, Time.timeAsDouble, Time.deltaTime);
                _cans.Update(_walkers, Time.timeAsDouble);
                KeepInsideRoom(room);
            }

            _flow.Tick(Time.deltaTime);
            if (_mission.HostIsOver(Time.deltaTime)) _flow.RequestReturn();
            TryLoadPendingScene();
            PublishState();
        }

        private void UpdateZones(CrewRoom room)
        {
            _positions.Clear();
            foreach (var player in _walkers)
            {
                if (IsPlaced(player)) _positions.Add(new PlayerPosition(player.PlayerId, player.FloorPosition));
            }
            foreach (var zone in room.Zones) _zoneAreas[(int)zone.Role] = zone.Area;
            _zoneTracker.Update(_zoneAreas, _positions);
        }

        /// <summary>
        /// Anyone who fell out of the room (off the balcony, or through any gap) plays the fall sequence and
        /// comes back at the elevator. Fallen props follow their LostBehaviour: disappear (cans), drop back
        /// in at the elevator (must never be lost) or return to their start after a delay (stools).
        /// </summary>
        private void KeepInsideRoom(CrewRoom room)
        {
            foreach (var player in _walkers)
            {
                if (!IsPlaced(player) || !room.HasFallenOut(player.Position, _tuning.FallDepth)) continue;
                var respawn = room.RespawnPosition(player.Slot);
                // Ignored for zones and fall checks until the owner has arrived at the elevator.
                _pendingPlacements[player.PlayerId] = (respawn, Time.time + PlacementTimeout);
                player.SendFallOut(respawn, room.RespawnYaw);
            }
            _lostProps.Clear();
            foreach (var prop in room.Props)
            {
                if (!prop.IsParked && room.HasFallenOut(prop.Position, _tuning.FallDepth * 4f)) _lostProps.Add(prop);
            }
            // Despawning a can changes the room's prop list, so act after the loop.
            var now = Time.timeAsDouble;
            foreach (var prop in _lostProps)
            {
                switch (prop.WhenLost)
                {
                    case LostBehaviour.Disappear:
                        _cans.Remove(prop.GetComponent<NetworkObject>());
                        break;
                    case LostBehaviour.RespawnAtElevator:
                        PlaceProp(prop, room.RespawnPosition(0) + Vector3.up * 0.8f, Quaternion.identity);
                        break;
                    case LostBehaviour.RespawnAtOrigin:
                        // Far below the room, so it is out of sight while it waits (not frozen in view under the balcony).
                        prop.Park(prop.Position + Vector3.down * 100f);
                        SnapProp(prop);
                        _pendingRespawns.Add((prop, now + _tuning.PropRespawnDelay));
                        break;
                }
            }
            for (var i = _pendingRespawns.Count - 1; i >= 0; i--)
            {
                var (prop, respawnAt) = _pendingRespawns[i];
                if (prop != null && now < respawnAt) continue;
                if (prop != null) PlaceProp(prop, prop.HomePosition, prop.HomeRotation);
                _pendingRespawns.RemoveAt(i);
            }
        }

        /// <summary>Host: moves a prop instantly on every instance (a network teleport, no visible slide).</summary>
        private static void PlaceProp(DashableProp prop, Vector3 position, Quaternion rotation)
        {
            prop.PlaceAt(position, rotation);
            SnapProp(prop);
        }

        private static void SnapProp(DashableProp prop)
        {
            if (prop.TryGetComponent(out Unity.Netcode.Components.NetworkTransform networkTransform) && networkTransform.IsSpawned)
                networkTransform.Teleport(prop.transform.position, prop.transform.rotation, prop.transform.localScale);
        }

        private void PublishState()
        {
            _state.Value = _flow.State;
            _countdown.Value = _flow.State == FlowState.Counting ? _flow.CountdownRemaining : -1f;
            _engineer.Value = _slots.OccupantOf(Role.Engineer) ?? NoPlayer;
            _pilot.Value = _slots.OccupantOf(Role.Pilot) ?? NoPlayer;
            var launched = _flow.State != FlowState.Idle && _flow.State != FlowState.Counting;
            _launchedEngineer.Value = launched ? _flow.LaunchedEngineer : NoPlayer;
            _launchedPilot.Value = launched ? _flow.LaunchedPilot : NoPlayer;
        }

        private void OnFlowStateChanged(FlowState state)
        {
            if (state == FlowState.Launching) RequestScene(SceneNames.Mission);
            else if (state == FlowState.Returning) RequestScene(SceneNames.CrewRoom);
        }

        private void RequestScene(string sceneName)
        {
            // Cans, tokens and trash stay behind; nobody carries anything afterwards.
            foreach (var player in _players) player.HostSetCarried(CrewPlayer.NothingCarried);
            _cans.Clear();
            _pendingRespawns.Clear();
            _areaReady.Value = false;
            _mission.HostStop();
            if (SkipSceneLoads) return;
            _pendingScene = sceneName;
            TryLoadPendingScene();
        }

        // A scene event already in progress refuses a new load, so keep retrying each frame.
        private void TryLoadPendingScene()
        {
            if (_pendingScene == null) return;
            var status = NetworkManager.SceneManager.LoadScene(_pendingScene, LoadSceneMode.Single);
            if (status == SceneEventProgressStatus.Started) _pendingScene = null;
        }

        private void OnLoadEventCompleted(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
        {
            if (sceneName == SceneNames.CrewRoom) OnCrewRoomLoaded();
            else if (sceneName == SceneNames.Mission) OnMissionSceneLoaded();
            PublishState();
        }

        /// <summary>Host: everyone has the mission scene loaded. Tests call this after loading the scene themselves.</summary>
        internal void OnMissionSceneLoaded()
        {
            // The crew may have left while the scene was loading.
            if (_flow.State != FlowState.Launching) return;
            _cans.Clear();
            _referee.Reset();
            _soloOnDeck.Value = false;
            _mission.HostStart(Random.Range(1, int.MaxValue));
            // The pilot too: their (hidden) body has to be somewhere sensible, and solo players use it.
            foreach (var player in _players) Place(player);
            _flow.OnMissionLoaded();
            _areaReady.Value = true;
            PublishState();
        }

        /// <summary>Host: everyone has the crew room loaded. Tests call this after loading the scene themselves.</summary>
        internal void OnCrewRoomLoaded()
        {
            _cans.Clear();
            _zoneTracker.Reset();
            _referee.Reset();
            _flow.OnHubLoaded();
            foreach (var player in _players) Place(player);
            _areaReady.Value = true;
            PublishState();
        }
    }
}
