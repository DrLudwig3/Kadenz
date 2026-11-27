using System;
using System.Collections.Generic;

namespace Kadenz.Core
{
    /// <summary>
    /// Which player holds which role zone. Fed with "player entered/left zone" reports.
    /// Rules: one player per zone (first come, first served), one zone per player,
    /// leaving frees the zone at once. A player who waits inside an occupied zone
    /// takes it over when the occupant leaves.
    /// </summary>
    public sealed class RoleSlots
    {
        private readonly List<ulong>[] _insideInEntryOrder = new List<ulong>[Roles.Count];
        private readonly ulong?[] _occupants = new ulong?[Roles.Count];

        public RoleSlots()
        {
            for (var i = 0; i < Roles.Count; i++) _insideInEntryOrder[i] = new List<ulong>();
        }

        /// <summary>Raised after any occupant changed.</summary>
        public event Action Changed;

        public bool BothOccupied => _occupants[(int)Role.Engineer].HasValue && _occupants[(int)Role.Pilot].HasValue;

        public ulong? OccupantOf(Role role) => _occupants[(int)role];

        public bool TryGetRoleOf(ulong player, out Role role)
        {
            foreach (var r in Roles.All)
            {
                if (_occupants[(int)r] == player)
                {
                    role = r;
                    return true;
                }
            }

            role = default;
            return false;
        }

        public bool IsInside(ulong player, Role zone) => _insideInEntryOrder[(int)zone].Contains(player);

        public void Enter(ulong player, Role zone)
        {
            var list = _insideInEntryOrder[(int)zone];
            if (list.Contains(player)) return;
            list.Add(player);
            Recompute();
        }

        public void Exit(ulong player, Role zone)
        {
            if (_insideInEntryOrder[(int)zone].Remove(player)) Recompute();
        }

        public void RemovePlayer(ulong player)
        {
            var removed = false;
            foreach (var list in _insideInEntryOrder) removed |= list.Remove(player);
            if (removed) Recompute();
        }

        public void Clear()
        {
            foreach (var list in _insideInEntryOrder) list.Clear();
            Recompute();
        }

        private void Recompute()
        {
            var changed = false;

            foreach (var role in Roles.All)
            {
                var occupant = _occupants[(int)role];
                if (occupant.HasValue && !_insideInEntryOrder[(int)role].Contains(occupant.Value))
                {
                    _occupants[(int)role] = null;
                    changed = true;
                }
            }

            foreach (var role in Roles.All)
            {
                if (_occupants[(int)role].HasValue) continue;
                foreach (var candidate in _insideInEntryOrder[(int)role])
                {
                    if (TryGetRoleOf(candidate, out _)) continue;
                    _occupants[(int)role] = candidate;
                    changed = true;
                    break;
                }
            }

            if (changed) Changed?.Invoke();
        }
    }
}
