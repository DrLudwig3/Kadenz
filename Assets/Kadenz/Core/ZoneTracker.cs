using System.Collections.Generic;

namespace Kadenz.Core
{
    public readonly struct PlayerPosition
    {
        public readonly ulong PlayerId;
        public readonly Vec2 Position;

        public PlayerPosition(ulong playerId, Vec2 position)
        {
            PlayerId = playerId;
            Position = position;
        }
    }

    /// <summary>Turns player positions into enter/exit reports for <see cref="RoleSlots"/>.</summary>
    public sealed class ZoneTracker
    {
        private readonly RoleSlots _slots;
        private readonly HashSet<(ulong player, Role zone)> _inside = new HashSet<(ulong, Role)>();
        private readonly List<(ulong player, Role zone)> _scratch = new List<(ulong, Role)>();
        private readonly HashSet<ulong> _present = new HashSet<ulong>();

        public ZoneTracker(RoleSlots slots)
        {
            _slots = slots;
        }

        /// <param name="zoneAreas">Indexed by <see cref="Role"/>.</param>
        public void Update(IReadOnlyList<ZoneArea> zoneAreas, IReadOnlyList<PlayerPosition> players)
        {
            _present.Clear();
            foreach (var player in players)
            {
                _present.Add(player.PlayerId);
                foreach (var role in Roles.All)
                {
                    var key = (player.PlayerId, role);
                    var inside = zoneAreas[(int)role].Contains(player.Position);
                    if (inside && _inside.Add(key)) _slots.Enter(player.PlayerId, role);
                    else if (!inside && _inside.Remove(key)) _slots.Exit(player.PlayerId, role);
                }
            }

            // Players missing from the list (e.g. not yet placed) are treated as outside.
            _scratch.Clear();
            foreach (var key in _inside)
            {
                if (!_present.Contains(key.player)) _scratch.Add(key);
            }
            foreach (var key in _scratch)
            {
                _inside.Remove(key);
                _slots.Exit(key.player, key.zone);
            }
        }

        /// <summary>Forget everything, e.g. after a scene change. Does not touch the slots.</summary>
        public void Reset() => _inside.Clear();
    }
}
