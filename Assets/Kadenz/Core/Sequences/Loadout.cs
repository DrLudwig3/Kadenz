using System;
using System.Collections.Generic;

namespace Kadenz.Core.Sequences
{
    /// <summary>What sets a slot off: a pilot button (active) or an event (passive).</summary>
    public enum TriggerKind : byte
    {
        Primary = 0,
        Secondary = 1,
        Special = 2,
        EnemyDestroyed = 3,
        DamageDealt = 4,
    }

    [Serializable]
    public sealed class TriggerConfig
    {
        public TriggerKind Kind;
        public string Name = "";
        /// <summary>Cooldown = base + per token in the slot, so long sequences fire less often.</summary>
        public float BaseCooldown;
        public float CooldownPerToken;

        public float CooldownFor(string master) => BaseCooldown + CooldownPerToken * SequenceMatcher.TokenCount(master);
    }

    [Serializable]
    public sealed class SlotConfig
    {
        public TriggerKind Trigger;
        public string Tokens = "";
        /// <summary>How many sockets the niche of this gondola has.</summary>
        public int Sockets = 6;
    }

    /// <summary>The sockets of one propeller at the start.</summary>
    [Serializable]
    public sealed class PropellerSlotConfig
    {
        public string Tokens = "";
        /// <summary>0 = this propeller takes no tokens.</summary>
        public int Sockets = 3;
    }

    /// <summary>
    /// The rows of token sockets on the ship. First the slots, one per gondola: each has a trigger, and a trigger
    /// is in at most one of them. Then the propellers, which have no trigger. How many slots there are and how
    /// many sockets each row has comes from the start values, so a ship can have more of both.
    /// </summary>
    public sealed class Loadout
    {
        public const int MaxSlots = 4;
        public const int MaxSockets = 8;
        public const int Propellers = 2;
        public const int MaxPropellerSockets = 4;
        /// <summary>Slots and propellers; the propellers follow the slots.</summary>
        public const int Rows = MaxSlots + Propellers;

        private static readonly TriggerKind[] s_allTriggers = (TriggerKind[])Enum.GetValues(typeof(TriggerKind));

        private readonly char[][] _sockets;
        private readonly TriggerKind[] _triggers;

        public Loadout(IReadOnlyList<SlotConfig> start, IReadOnlyList<PropellerSlotConfig> propellers = null)
        {
            if (start.Count < 1 || start.Count > MaxSlots) throw new ArgumentException($"A loadout has 1 to {MaxSlots} slots.");
            if (propellers != null && propellers.Count > Propellers) throw new ArgumentException($"A ship has {Propellers} propellers.");
            _sockets = new char[Rows][];
            for (var row = 0; row < Rows; row++) _sockets[row] = Array.Empty<char>();
            _triggers = new TriggerKind[start.Count];
            for (var slot = 0; slot < start.Count; slot++)
            {
                _triggers[slot] = start[slot].Trigger;
                if (start[slot].Sockets < 1) throw new ArgumentException($"Slot {slot} needs at least one socket.");
                _sockets[slot] = Fill($"Slot {slot}", start[slot].Tokens, start[slot].Sockets, MaxSockets);
            }
            for (var i = 0; propellers != null && i < propellers.Count; i++)
                _sockets[MaxSlots + i] = Fill($"Propeller {i}", propellers[i].Tokens, propellers[i].Sockets, MaxPropellerSockets);
        }

        private static char[] Fill(string what, string tokens, int sockets, int most)
        {
            if (sockets < 0 || sockets > most) throw new ArgumentException($"{what} has {sockets} sockets, at most {most} are possible.");
            if (tokens.Length > sockets) throw new ArgumentException($"{what} has more than {sockets} tokens.");
            return tokens.PadRight(sockets, TokenDefinition.Empty).ToCharArray();
        }

        /// <summary>Slots that work.</summary>
        public int SlotCount => _triggers.Length;

        public TriggerKind TriggerOf(int slot) => _triggers[slot];

        /// <summary>One character per socket, <see cref="TokenDefinition.Empty"/> for gaps; empty for a slot that is out of order.</summary>
        public string TokensOf(int row) => new string(_sockets[row]);

        public char TokenAt(int row, int socket) => _sockets[row][socket];

        /// <summary>Puts <paramref name="token"/> (or Empty) into a socket and returns what was in it.</summary>
        public char Exchange(int row, int socket, char token)
        {
            var previous = _sockets[row][socket];
            _sockets[row][socket] = token;
            return previous;
        }

        /// <summary>Switches a slot to the next trigger no other slot uses.</summary>
        public void CycleTrigger(int slot)
        {
            var kind = (int)_triggers[slot];
            do
            {
                kind = (kind + 1) % s_allTriggers.Length;
            } while (Array.IndexOf(_triggers, (TriggerKind)kind) is var user && user >= 0 && user != slot);
            _triggers[slot] = (TriggerKind)kind;
        }

        /// <summary>A hit shakes a token loose: removes a random one. False when every socket is empty.</summary>
        public bool TryKnockOut(ref Rng random, out int row, out int socket, out char token)
        {
            var filled = 0;
            for (var i = 0; i < Rows; i++) filled += SequenceMatcher.TokenCount(TokensOf(i));
            row = socket = 0;
            token = TokenDefinition.Empty;
            if (filled == 0) return false;

            var pick = random.Range(0, filled);
            for (row = 0; row < Rows; row++)
            {
                for (socket = 0; socket < _sockets[row].Length; socket++)
                {
                    if (_sockets[row][socket] == TokenDefinition.Empty || pick-- > 0) continue;
                    token = Exchange(row, socket, TokenDefinition.Empty);
                    return true;
                }
            }
            return false;
        }
    }
}
