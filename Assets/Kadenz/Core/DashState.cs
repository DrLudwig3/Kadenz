using System;

namespace Kadenz.Core
{
    /// <summary>Dash timing for one player. Times are absolute seconds from any monotonic clock.</summary>
    public sealed class DashState
    {
        private readonly DashConfig _config;
        private double _lastStart = double.NegativeInfinity;
        private double _activeUntil = double.NegativeInfinity;

        public DashState(DashConfig config)
        {
            _config = config;
        }

        public bool IsActive(double now) => now < _activeUntil;

        /// <param name="tolerance">Seconds of slack, used by the host to absorb network jitter.</param>
        public bool CanDash(double now, float tolerance = 0f) =>
            !IsActive(now) && now - _lastStart >= _config.Cooldown - tolerance;

        public bool TryStart(double now, float tolerance = 0f)
        {
            if (!CanDash(now, tolerance)) return false;
            _lastStart = now;
            _activeUntil = now + _config.Duration;
            return true;
        }

        /// <summary>Ends the active window early (bumped, or hit something). Cooldown keeps running.</summary>
        public void Cancel(double now)
        {
            if (IsActive(now)) _activeUntil = now;
        }

        /// <summary>Forget a predicted dash the host rejected, so the player can try again at once.</summary>
        public void Revert()
        {
            _lastStart = double.NegativeInfinity;
            _activeUntil = double.NegativeInfinity;
        }

        public float CooldownRemaining(double now) =>
            (float)Math.Max(0.0, _config.Cooldown - (now - _lastStart));

        /// <summary>0 right after a dash, 1 when ready again.</summary>
        public float Readiness(double now) =>
            _config.Cooldown <= 0f ? 1f : 1f - CooldownRemaining(now) / _config.Cooldown;
    }
}
