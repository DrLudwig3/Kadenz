using System.Collections.Generic;
using Kadenz.Core;

namespace Kadenz.Net
{
    /// <summary>Host-side: checks every dashing player against the others and sends knockback.</summary>
    internal sealed class BumpReferee
    {
        private readonly BumpConfig _config;
        private readonly Dictionary<ulong, Vec2> _lastPositions = new Dictionary<ulong, Vec2>();

        public BumpReferee(BumpConfig config)
        {
            _config = config;
        }

        public void Update(IReadOnlyList<CrewPlayer> players, double now)
        {
            foreach (var dasher in players)
            {
                var current = dasher.FloorPosition;
                var previous = _lastPositions.TryGetValue(dasher.PlayerId, out var p) ? p : current;
                _lastPositions[dasher.PlayerId] = current;
                if (!dasher.HostDashActive(now)) continue;

                foreach (var target in players)
                {
                    if (target == dasher) continue;
                    if (!BumpResolver.TryResolveSwept(
                            previous, current, dasher.HostDashDirection, target.FloorPosition,
                            target.HostIsStaggered(now), _config, out var result))
                        continue;
                    if (!dasher.HostRegisterHit(target.PlayerId)) continue;
                    target.SendKnockback(result.ToKnockback(), now);
                }
            }
        }

        /// <summary>Forget positions, e.g. after players were teleported.</summary>
        public void Reset() => _lastPositions.Clear();
    }
}
