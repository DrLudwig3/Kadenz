namespace Kadenz.Core
{
    public readonly struct BumpResult
    {
        /// <summary>Unit direction the target is pushed in.</summary>
        public readonly Vec2 Direction;

        /// <summary>Knockback speed at the moment of impact (m/s); decays to 0 over the stagger.</summary>
        public readonly float Speed;

        public readonly float StaggerDuration;

        public BumpResult(Vec2 direction, float speed, float staggerDuration)
        {
            Direction = direction;
            Speed = speed;
            StaggerDuration = staggerDuration;
        }

        public Knockback ToKnockback() => new Knockback(Direction * Speed, StaggerDuration);
    }

    /// <summary>Decides whether a dashing player hits another one, and how hard.</summary>
    public static class BumpResolver
    {
        public static bool TryResolve(
            Vec2 dasherPosition,
            Vec2 dashDirection,
            Vec2 targetPosition,
            bool targetIsStaggered,
            BumpConfig config,
            out BumpResult result)
        {
            result = default;

            // A staggered player is not hit again, so nobody gets stun-locked.
            if (targetIsStaggered) return false;

            var toTarget = targetPosition - dasherPosition;
            if (toTarget.Length > config.Radius) return false;

            var dash = dashDirection.Normalized;
            var away = toTarget.Normalized;

            // Only what is ahead of the dash gets hit, not someone you dash away from.
            if (dash.Length > 0f && away.Length > 0f && Vec2.Dot(dash, away) < 0f) return false;

            var direction = (dash + away).Normalized;
            if (direction.Length <= 0f) direction = dash.Length > 0f ? dash : new Vec2(1f, 0f);

            result = new BumpResult(direction, config.Impulse, config.StaggerDuration);
            return true;
        }
    }
}
