using System.Collections.Generic;

namespace Kadenz.Core
{
    public readonly struct ThrowConfig
    {
        /// <summary>Seconds a catch stays open after the button press.</summary>
        public readonly float CatchWindow;

        /// <summary>Seconds after a catch press before the next one counts (no catching by button mashing).</summary>
        public readonly float CatchCooldown;

        /// <summary>Seconds after which a thrown item counts as landed even if it still moves.</summary>
        public readonly float FlightTimeout;

        /// <summary>Seconds after the throw during which the thrower is never hit by their own item.</summary>
        public readonly float ThrowerGrace;

        public ThrowConfig(float catchWindow, float catchCooldown, float flightTimeout, float throwerGrace)
        {
            CatchWindow = catchWindow;
            CatchCooldown = catchCooldown < catchWindow ? catchWindow : catchCooldown;
            FlightTimeout = flightTimeout;
            ThrowerGrace = throwerGrace;
        }
    }

    public enum ThrowContact
    {
        /// <summary>Nothing happens; the item flies on.</summary>
        None,
        /// <summary>The player catches the item into their empty hands.</summary>
        Catch,
        /// <summary>The item hits the player, who is staggered; the item stops flying.</summary>
        Hit,
    }

    /// <summary>
    /// Host rules for thrown items: which items are in flight, whose catch is open, and what happens when a
    /// flying item reaches a player. Geometry (is the item touching the player?) is the caller's job.
    /// </summary>
    public sealed class ThrowCatch
    {
        private readonly struct Flight
        {
            public readonly ulong Thrower;
            public readonly double LaunchedAt;
            public readonly double LobTime;

            public Flight(ulong thrower, double launchedAt, double lobTime)
            {
                Thrower = thrower;
                LaunchedAt = launchedAt;
                LobTime = lobTime;
            }
        }

        private readonly ThrowConfig _config;
        private readonly Dictionary<ulong, Flight> _flights = new Dictionary<ulong, Flight>();
        private readonly Dictionary<ulong, double> _catchPressedAt = new Dictionary<ulong, double>();
        private readonly Dictionary<ulong, bool> _catchUsed = new Dictionary<ulong, bool>();
        private readonly List<ulong> _snapshot = new List<ulong>();

        public ThrowCatch(ThrowConfig config)
        {
            _config = config;
        }

        public int FlyingCount => _flights.Count;

        /// <param name="lobTime">
        /// For a lob (a high arc aimed to come down on a target after this many seconds), &gt; 0. A lob does not
        /// count as landed just for being slow before then (it is slow at its top). See <see cref="MayLandWhenSlow"/>.
        /// </param>
        public void Launch(ulong item, ulong thrower, double now, double lobTime = 0.0) =>
            _flights[item] = new Flight(thrower, now, lobTime);

        public bool IsLob(ulong item) => _flights.TryGetValue(item, out var flight) && flight.LobTime > 0.0;

        public bool IsInFlight(ulong item) => _flights.ContainsKey(item);

        /// <summary>The items in flight right now, as a copy: <see cref="Land"/> may be called while iterating.</summary>
        public IReadOnlyList<ulong> FlyingItems()
        {
            _snapshot.Clear();
            _snapshot.AddRange(_flights.Keys);
            return _snapshot;
        }

        /// <summary>The item stopped flying (slowed down, was picked up, disappeared).</summary>
        public void Land(ulong item) => _flights.Remove(item);

        public bool HasTimedOut(ulong item, double now) =>
            _flights.TryGetValue(item, out var flight) && now - flight.LaunchedAt >= _config.FlightTimeout;

        /// <summary>False while a lob has not reached its planned end yet.</summary>
        public bool MayLandWhenSlow(ulong item, double now) =>
            !_flights.TryGetValue(item, out var flight) || now - flight.LaunchedAt >= flight.LobTime;

        /// <summary>The player pressed catch. Ignored during the cooldown of their previous press.</summary>
        public bool OpenCatch(ulong player, double now)
        {
            if (_catchPressedAt.TryGetValue(player, out var last) && now - last < _config.CatchCooldown && !_catchUsed[player])
                return false;
            _catchPressedAt[player] = now;
            _catchUsed[player] = false;
            return true;
        }

        public bool IsCatching(ulong player, double now) =>
            _catchPressedAt.TryGetValue(player, out var pressedAt) && !_catchUsed[player] && now - pressedAt < _config.CatchWindow;

        /// <summary>A flying <paramref name="item"/> touches <paramref name="player"/>: catch, hit, or nothing.</summary>
        public ThrowContact Resolve(ulong item, ulong player, bool handsEmpty, bool playerIsStaggered, double now)
        {
            if (!_flights.TryGetValue(item, out var flight)) return ThrowContact.None;
            if (player == flight.Thrower && now - flight.LaunchedAt < _config.ThrowerGrace) return ThrowContact.None;

            if (handsEmpty && IsCatching(player, now))
            {
                // A successful catch frees the button right away for the next one.
                _catchUsed[player] = true;
                _flights.Remove(item);
                return ThrowContact.Catch;
            }

            // A staggered player is not hit again (no stun lock); the item flies past.
            if (playerIsStaggered) return ThrowContact.None;
            _flights.Remove(item);
            return ThrowContact.Hit;
        }

        public void Clear()
        {
            _flights.Clear();
            _catchPressedAt.Clear();
            _catchUsed.Clear();
        }
    }
}
