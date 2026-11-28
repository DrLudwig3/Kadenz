using System.Collections.Generic;
using Kadenz.Core;
using Kadenz.Hub;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>
    /// Host-side: checks every dashing player against the others (knockback) and against the room's
    /// props (kicked away), and lets walking players push props.
    /// </summary>
    internal sealed class BumpReferee
    {
        // A prop counts as touched a little before the character controller actually stops at it.
        private const float PropContactMargin = 0.1f;

        private readonly HubTuning _tuning;
        private readonly BumpConfig _config;
        private readonly BumpConfig _propConfig;
        private readonly Dictionary<ulong, Vec2> _lastPositions = new Dictionary<ulong, Vec2>();

        public BumpReferee(HubTuning tuning)
        {
            _tuning = tuning;
            _config = tuning.ToBumpConfig();
            _propConfig = tuning.ToPropHitConfig();
        }

        public void Update(IReadOnlyList<CrewPlayer> players, IReadOnlyList<DashableProp> props, double now, float deltaTime)
        {
            foreach (var dasher in players)
            {
                var current = dasher.FloorPosition;
                var previous = _lastPositions.TryGetValue(dasher.PlayerId, out var p) ? p : current;
                _lastPositions[dasher.PlayerId] = current;

                if (!dasher.HostDashActive(now))
                {
                    PushProps(previous, current, props, deltaTime);
                    continue;
                }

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

                KickProps(dasher, previous, current, props);
            }
        }

        private void KickProps(CrewPlayer dasher, Vec2 previous, Vec2 current, IReadOnlyList<DashableProp> props)
        {
            for (var i = 0; i < props.Count; i++)
            {
                var prop = props[i];
                if (!BumpResolver.TryResolveSwept(
                        previous, current, dasher.HostDashDirection, Floor(prop.Position), false, _propConfig, out var result))
                    continue;
                if (!dasher.HostRegisterPropHit(i)) continue;
                prop.Hit(new Vector3(result.Direction.X, 0f, result.Direction.Z), _tuning);
            }
        }

        private void PushProps(Vec2 previous, Vec2 current, IReadOnlyList<DashableProp> props, float deltaTime)
        {
            if (deltaTime <= 0f) return;
            var velocity = (current - previous) * (1f / deltaTime);
            foreach (var prop in props)
            {
                var offset = Floor(prop.Position) - current;
                var distance = offset.Length;
                if (distance > _tuning.PlayerRadius + prop.Radius + PropContactMargin || distance < 0.0001f) continue;
                var away = offset.Normalized;
                // Only push when walking towards the prop, scaled by how much of the walk speed goes into it.
                var strength = Mathf.Clamp01(Vec2.Dot(velocity, away) / Mathf.Max(_tuning.MoveSpeed, 0.01f));
                if (strength > 0f) prop.Nudge(new Vector3(away.X, 0f, away.Z), strength, _tuning);
            }
        }

        private static Vec2 Floor(Vector3 position) => new Vec2(position.x, position.z);

        /// <summary>Forget positions, e.g. after players were teleported.</summary>
        public void Reset() => _lastPositions.Clear();
    }
}
