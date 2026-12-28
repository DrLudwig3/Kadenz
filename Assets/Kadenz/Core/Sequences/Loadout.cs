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

    /// <summary>
    /// The slots of the ship, one per gondola: each has a trigger and a row of token sockets. Active and passive
    /// triggers share the slots, and a trigger is in at most one of them. How many slots there are and how many
    /// sockets each has comes from the start loadout, so a ship can have more of both.
    /// </summary>
    public sealed class Loadout
    {
        public const int MaxSlots = 4;
        public const int MaxSockets = 8;

        private static readonly TriggerKind[] s_allTriggers = (TriggerKind[])Enum.GetValues(typeof(TriggerKind));

        private readonly char[][] _sockets;
        private readonly TriggerKind[] _triggers;

        public Loadout(IReadOnlyList<SlotConfig> start)
        {
            if (start.Count < 1 || start.Count > MaxSlots) throw new ArgumentException($"A loadout has 1 to {MaxSlots} slots.");
            _sockets = new char[start.Count][];
            _triggers = new TriggerKind[start.Count];
            for (var slot = 0; slot < start.Count; slot++)
            {
                _triggers[slot] = start[slot].Trigger;
                var tokens = start[slot].Tokens;
                var sockets = start[slot].Sockets;
                if (sockets < 1 || sockets > MaxSockets) throw new ArgumentException($"Slot {slot} needs 1 to {MaxSockets} sockets.");
                if (tokens.Length > sockets) throw new ArgumentException($"Slot {slot} has more than {sockets} tokens.");
                _sockets[slot] = tokens.PadRight(sockets, TokenDefinition.Empty).ToCharArray();
            }
        }

        public int SlotCount => _sockets.Length;

        public TriggerKind TriggerOf(int slot) => _triggers[slot];

        /// <summary>The master sequence, one character per socket, <see cref="TokenDefinition.Empty"/> for gaps.</summary>
        public string TokensOf(int slot) => new string(_sockets[slot]);

        public char TokenAt(int slot, int socket) => _sockets[slot][socket];

        /// <summary>Puts <paramref name="token"/> (or Empty) into a socket and returns what was in it.</summary>
        public char Exchange(int slot, int socket, char token)
        {
            var previous = _sockets[slot][socket];
            _sockets[slot][socket] = token;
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
        public bool TryKnockOut(ref Rng random, out int slot, out int socket, out char token)
        {
            var filled = 0;
            for (var i = 0; i < SlotCount; i++) filled += SequenceMatcher.TokenCount(TokensOf(i));
            slot = socket = 0;
            token = TokenDefinition.Empty;
            if (filled == 0) return false;

            var pick = random.Range(0, filled);
            for (slot = 0; slot < SlotCount; slot++)
            {
                for (socket = 0; socket < _sockets[slot].Length; socket++)
                {
                    if (_sockets[slot][socket] == TokenDefinition.Empty || pick-- > 0) continue;
                    token = Exchange(slot, socket, TokenDefinition.Empty);
                    return true;
                }
            }
            return false;
        }
    }
}
