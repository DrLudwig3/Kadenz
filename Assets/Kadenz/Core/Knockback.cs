namespace Kadenz.Core
{
    /// <summary>Knockback whose velocity falls linearly from the initial value to zero over the stagger.</summary>
    public readonly struct Knockback
    {
        public readonly Vec2 InitialVelocity;
        public readonly float Duration;

        public Knockback(Vec2 initialVelocity, float duration)
        {
            InitialVelocity = initialVelocity;
            Duration = duration;
        }

        public bool IsActive(float elapsed) => elapsed < Duration;

        public Vec2 VelocityAt(float elapsed)
        {
            if (Duration <= 0f || elapsed >= Duration) return Vec2.Zero;
            return InitialVelocity * (1f - elapsed / Duration);
        }

        /// <summary>Distance covered over the whole stagger.</summary>
        public Vec2 TotalDisplacement => InitialVelocity * (Duration * 0.5f);
    }
}
