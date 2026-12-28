using System;
using Kadenz.Content;
using Kadenz.Core;
using Kadenz.Core.Pilot;
using Kadenz.Core.Sequences;
using Kadenz.Hub;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>
    /// The ship's slots as replicated by the host. A sequence is as long as its slot has sockets; it is empty
    /// for a slot that is out of order. The propellers follow after the slots.
    /// </summary>
    public struct LoadoutState : INetworkSerializable, IEquatable<LoadoutState>
    {
        public TriggerKind Trigger0;
        public TriggerKind Trigger1;
        public TriggerKind Trigger2;
        public TriggerKind Trigger3;
        public FixedString32Bytes Tokens0;
        public FixedString32Bytes Tokens1;
        public FixedString32Bytes Tokens2;
        public FixedString32Bytes Tokens3;
        public FixedString32Bytes Propeller0;
        public FixedString32Bytes Propeller1;

        public static LoadoutState From(Loadout loadout) => new LoadoutState
        {
            Trigger0 = TriggerOf(loadout, 0), Trigger1 = TriggerOf(loadout, 1), Trigger2 = TriggerOf(loadout, 2), Trigger3 = TriggerOf(loadout, 3),
            Tokens0 = loadout.TokensOf(0), Tokens1 = loadout.TokensOf(1), Tokens2 = loadout.TokensOf(2), Tokens3 = loadout.TokensOf(3),
            Propeller0 = loadout.TokensOf(Loadout.MaxSlots), Propeller1 = loadout.TokensOf(Loadout.MaxSlots + 1),
        };

        private static TriggerKind TriggerOf(Loadout loadout, int slot) => slot < loadout.SlotCount ? loadout.TriggerOf(slot) : default;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Trigger0);
            serializer.SerializeValue(ref Trigger1);
            serializer.SerializeValue(ref Trigger2);
            serializer.SerializeValue(ref Trigger3);
            serializer.SerializeValue(ref Tokens0);
            serializer.SerializeValue(ref Tokens1);
            serializer.SerializeValue(ref Tokens2);
            serializer.SerializeValue(ref Tokens3);
            serializer.SerializeValue(ref Propeller0);
            serializer.SerializeValue(ref Propeller1);
        }

        public bool Equals(LoadoutState other) =>
            Trigger0 == other.Trigger0 && Trigger1 == other.Trigger1 && Trigger2 == other.Trigger2 && Trigger3 == other.Trigger3
            && Tokens0.Equals(other.Tokens0) && Tokens1.Equals(other.Tokens1) && Tokens2.Equals(other.Tokens2) && Tokens3.Equals(other.Tokens3)
            && Propeller0.Equals(other.Propeller0) && Propeller1.Equals(other.Propeller1);

        public override bool Equals(object obj) => obj is LoadoutState other && Equals(other);
        public override int GetHashCode() => Tokens0.GetHashCode() ^ Tokens1.GetHashCode() ^ Tokens2.GetHashCode() ^ Tokens3.GetHashCode()
            ^ Propeller0.GetHashCode() ^ Propeller1.GetHashCode();
    }

    /// <summary>What a mission is made of; everyone builds the same ground from the seed.</summary>
    public struct MissionInfo : INetworkSerializeByMemcpy, IEquatable<MissionInfo>
    {
        public bool Running;
        public int Seed;

        public bool Equals(MissionInfo other) => Running == other.Running && Seed == other.Seed;
    }

    /// <summary>How the ship is doing, as reported by the pilot's machine.</summary>
    public struct PilotStatus : INetworkSerializeByMemcpy, IEquatable<PilotStatus>
    {
        public MissionOutcome Outcome;
        public bool Shielded;
        public short Hull;
        public short Energy;
        public int Kills;
        /// <summary>Metres flown: where in the terrain the ship is.</summary>
        public float Scroll;

        public bool Equals(PilotStatus other) =>
            Outcome == other.Outcome && Shielded == other.Shielded && Hull == other.Hull && Energy == other.Energy
            && Kills == other.Kills && Scroll.Equals(other.Scroll);
    }

    /// <summary>
    /// Everything pilot and engineers exchange during a mission. The host owns the loadout. The pilot's machine
    /// simulates the combat alone and only reports status, fired slots and hits; the host passes them on.
    /// </summary>
    public sealed class MissionLink : NetworkBehaviour
    {
        [SerializeField] private MissionTuning _tuning;

        private readonly NetworkVariable<MissionInfo> _info = new NetworkVariable<MissionInfo>();
        private readonly NetworkVariable<LoadoutState> _loadoutState = new NetworkVariable<LoadoutState>();
        private readonly NetworkVariable<PilotStatus> _status = new NetworkVariable<PilotStatus>();

        private readonly NetworkVariable<int> _batteries = new NetworkVariable<int>();

        // Unpacked copy of the replicated loadout, so nobody converts strings every frame.
        private readonly string[] _tokens = { "", "", "", "", "", "" };
        private readonly TriggerKind[] _triggers = new TriggerKind[Loadout.MaxSlots];

        // Host only.
        private Loadout _loadout;
        private Rng _random;
        private int _hullHits;
        private float _resultTimeLeft;

        /// <summary>A slot went off: slot, the sequence it had at that moment, fizzled matches (bit mask).</summary>
        public event Action<int, string, uint> Fired;

        /// <summary>The ship was hit. True: the shield absorbed it.</summary>
        public event Action<bool> ShipHit;

        /// <summary>The pilot caught a crate: a battery is coming down on the stern deck.</summary>
        public event Action CargoCaught;

        public MissionTuning Tuning => _tuning;
        public MissionInfo Info => _info.Value;
        public PilotStatus Status => _status.Value;
        /// <summary>One character per socket; empty for a slot that is out of order.</summary>
        public string TokensOf(int slot) => _tokens[slot];
        public string PropellerTokensOf(int index) => _tokens[Loadout.MaxSlots + index];
        /// <summary>Batteries in the machine room. They stay there from one mission to the next.</summary>
        public int Batteries => _batteries.Value;
        public TriggerKind TriggerOf(int slot) => _triggers[slot];
        /// <summary>The loadout arrives with the mission info, or a moment after it.</summary>
        public bool HasLoadout => _tokens[0].Length > 0;

        private CrewSession Session => CrewSession.For(NetworkManager);

        public override void OnNetworkSpawn()
        {
            _loadoutState.OnValueChanged += OnLoadoutChanged;
            Unpack(_loadoutState.Value);
        }

        public override void OnNetworkDespawn() => _loadoutState.OnValueChanged -= OnLoadoutChanged;

        private void OnLoadoutChanged(LoadoutState previous, LoadoutState current) => Unpack(current);

        private void Unpack(LoadoutState state)
        {
            _triggers[0] = state.Trigger0;
            _triggers[1] = state.Trigger1;
            _triggers[2] = state.Trigger2;
            _triggers[3] = state.Trigger3;
            _tokens[0] = state.Tokens0.ToString();
            _tokens[1] = state.Tokens1.ToString();
            _tokens[2] = state.Tokens2.ToString();
            _tokens[3] = state.Tokens3.ToString();
            _tokens[4] = state.Propeller0.ToString();
            _tokens[5] = state.Propeller1.ToString();
        }

        private void Update()
        {
            var deck = EngineeringDeck.Active;
            if (!IsSpawned || deck == null || !_info.Value.Running || !HasLoadout) return;
            for (var slot = 0; slot < Loadout.MaxSlots; slot++) deck.Show(slot, _triggers[slot], _tokens[slot]);
            for (var i = 0; i < Loadout.Propellers; i++) deck.ShowPropeller(i, PropellerTokensOf(i));
            deck.ShowBatteries(Batteries);
        }

        // ---------- host: mission and loadout ----------

        internal void HostStart(int seed)
        {
            _loadout = new Loadout(_tuning.Pilot.StartLoadout, _tuning.Pilot.StartPropellers);
            _random = new Rng(seed);
            _hullHits = 0;
            _resultTimeLeft = _tuning.ResultSeconds;
            _status.Value = new PilotStatus { Hull = (short)_tuning.Pilot.Hull, Energy = (short)_tuning.Pilot.StartEnergy };
            Publish();
            _info.Value = new MissionInfo { Running = true, Seed = seed };
        }

        internal void HostStop() => _info.Value = default;

        /// <summary>Host, every frame: true once the result of a finished mission was shown long enough.</summary>
        internal bool HostIsOver(float deltaTime)
        {
            if (!_info.Value.Running || _status.Value.Outcome == MissionOutcome.Flying) return false;
            _resultTimeLeft -= deltaTime;
            return _resultTimeLeft <= 0f;
        }

        /// <summary>Host: puts a token (or Empty) into a socket and returns what was in it.</summary>
        internal char HostExchange(int slot, int socket, char token)
        {
            var previous = _loadout.Exchange(slot, socket, token);
            Publish();
            return previous;
        }

        internal void HostStoreBattery() => _batteries.Value++;

        internal void HostCycleTrigger(int slot)
        {
            _loadout.CycleTrigger(slot);
            Publish();
        }

        private void Publish() => _loadoutState.Value = LoadoutState.From(_loadout);

        // ---------- pilot's machine → host → everyone ----------

        public void ReportStatus(PilotStatus status) => ReportStatusRpc(status);

        public void ReportFired(int slot, string tokens, uint fizzledMask) => ReportFiredRpc((byte)slot, tokens, fizzledMask);

        public void ReportHit(bool absorbed) => ReportHitRpc(absorbed);

        public void ReportCargoCaught() => ReportCargoCaughtRpc();

        private bool IsPilot(RpcParams rpcParams) =>
            _info.Value.Running && Session != null && rpcParams.Receive.SenderClientId == Session.LaunchedPilot;

        [Rpc(SendTo.Server)]
        private void ReportStatusRpc(PilotStatus status, RpcParams rpcParams = default)
        {
            if (IsPilot(rpcParams)) _status.Value = status;
        }

        [Rpc(SendTo.Server)]
        private void ReportFiredRpc(byte slot, FixedString32Bytes tokens, uint fizzledMask, RpcParams rpcParams = default)
        {
            if (IsPilot(rpcParams) && slot < Loadout.MaxSlots && tokens.Length <= _tokens[slot].Length) FiredRpc(slot, tokens, fizzledMask);
        }

        [Rpc(SendTo.Server)]
        private void ReportHitRpc(bool absorbed, RpcParams rpcParams = default)
        {
            if (!IsPilot(rpcParams)) return;
            ShipHitRpc(absorbed);
            if (absorbed || _tuning.HitsPerLostToken <= 0 || ++_hullHits % _tuning.HitsPerLostToken != 0) return;
            if (!_loadout.TryKnockOut(ref _random, out var slot, out var socket, out var token)) return;
            Publish();
            Session.HostSpillToken(slot, socket, token);
        }

        [Rpc(SendTo.Server)]
        private void ReportCargoCaughtRpc(RpcParams rpcParams = default)
        {
            if (IsPilot(rpcParams) && Session.HostDropBattery()) CargoCaughtRpc();
        }

        [Rpc(SendTo.Everyone)]
        private void CargoCaughtRpc() => CargoCaught?.Invoke();

        [Rpc(SendTo.Everyone)]
        private void FiredRpc(byte slot, FixedString32Bytes tokens, uint fizzledMask)
        {
            var sequence = tokens.ToString();
            var deck = EngineeringDeck.Active;
            if (deck != null) deck.ShowFired(slot, sequence, fizzledMask);
            Fired?.Invoke(slot, sequence, fizzledMask);
        }

        [Rpc(SendTo.Everyone)]
        private void ShipHitRpc(bool absorbed) => ShipHit?.Invoke(absorbed);
    }
}
