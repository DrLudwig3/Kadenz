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
            out BumpResult result) =>
            TryResolveSwept(dasherPosition, dasherPosition, dashDirection, targetPosition, targetIsStaggered, config, out result);

        /// <summary>
        /// Checks the whole path the dasher covered since the last check (<paramref name="from"/> to
        /// <paramref name="to"/>), so a fast dash at a low frame rate cannot skip past someone.
        /// </summary>
        public static bool TryResolveSwept(
            Vec2 from,
            Vec2 to,
            Vec2 dashDirection,
            Vec2 targetPosition,
            bool targetIsStaggered,
            BumpConfig config,
            out BumpResult result)
        {
            result = default;

            // A staggered player is not hit again, so nobody gets stun-locked.
            if (targetIsStaggered) return false;

            var contact = ClosestPointOnSegment(from, to, targetPosition);
            var toTarget = targetPosition - contact;
            if (toTarget.Length > config.Radius) return false;

            var dash = dashDirection.Normalized;

            // Only what is ahead of where this stretch of the dash began gets hit, not someone you dash away from.
            var fromStart = (targetPosition - from).Normalized;
            if (dash.Length > 0f && fromStart.Length > 0f && Vec2.Dot(dash, fromStart) < 0f) return false;

            var away = toTarget.Normalized;
            var direction = (dash + away).Normalized;
            if (direction.Length <= 0f) direction = dash.Length > 0f ? dash : new Vec2(1f, 0f);

            result = new BumpResult(direction, config.Impulse, config.StaggerDuration);
            return true;
        }

        private static Vec2 ClosestPointOnSegment(Vec2 a, Vec2 b, Vec2 point)
        {
            var ab = b - a;
            var lengthSquared = Vec2.Dot(ab, ab);
            if (lengthSquared < 1e-8f) return a;
            var t = Vec2.Dot(point - a, ab) / lengthSquared;
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;
            return a + ab * t;
        }
    }
}
