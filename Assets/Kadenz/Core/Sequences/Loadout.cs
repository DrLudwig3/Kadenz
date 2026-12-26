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
    }

    /// <summary>
    /// The slots of the ship: each has a trigger and a row of token sockets. Active and passive triggers share
    /// the slots, and a trigger is in at most one of them.
    /// </summary>
    public sealed class Loadout
    {
        public const int SlotCount = 3;
        public const int SocketCount = 8;

        private static readonly TriggerKind[] s_allTriggers = (TriggerKind[])Enum.GetValues(typeof(TriggerKind));

        private readonly char[][] _sockets = new char[SlotCount][];
        private readonly TriggerKind[] _triggers = new TriggerKind[SlotCount];

        public Loadout(IReadOnlyList<SlotConfig> start)
        {
            if (start.Count != SlotCount) throw new ArgumentException($"A loadout has {SlotCount} slots.");
            for (var slot = 0; slot < SlotCount; slot++)
            {
                _triggers[slot] = start[slot].Trigger;
                var tokens = start[slot].Tokens;
                if (tokens.Length > SocketCount) throw new ArgumentException($"Slot {slot} has more than {SocketCount} tokens.");
                _sockets[slot] = tokens.PadRight(SocketCount, TokenDefinition.Empty).ToCharArray();
            }
        }

        public TriggerKind TriggerOf(int slot) => _triggers[slot];

        /// <summary>The master sequence, one character per socket, <see cref="TokenDefinition.Empty"/> for gaps.</summary>
        public string TokensOf(int slot) => new string(_sockets[slot]);

        public static bool IsSocket(int slot, int socket) =>
            slot >= 0 && slot < SlotCount && socket >= 0 && socket < SocketCount;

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
                for (socket = 0; socket < SocketCount; socket++)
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
