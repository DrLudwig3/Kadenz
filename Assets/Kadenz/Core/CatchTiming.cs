namespace Kadenz.Core
{
    /// <summary>Space around a player in which a flying item can be caught (or hits): a flat radius and a height range above the feet.</summary>
    public readonly struct ContactZone
    {
        public readonly float Radius;
        public readonly float MinHeight;
        public readonly float MaxHeight;

        public ContactZone(float radius, float minHeight, float maxHeight)
        {
            Radius = radius;
            MinHeight = minHeight;
            MaxHeight = maxHeight;
        }

        public bool Contains(Vec2 flatOffset, float height) =>
            flatOffset.X * flatOffset.X + flatOffset.Z * flatOffset.Z <= Radius * Radius && height >= MinHeight && height <= MaxHeight;
    }

    /// <summary>Start of an item's free flight as seen from a player: offset from the player's feet, and velocity.</summary>
    public readonly struct FlightView
    {
        public readonly Vec2 Offset;
        public readonly float Height;
        public readonly Vec2 Velocity;
        public readonly float UpSpeed;
        /// <summary>A lob touches nobody on its way up.</summary>
        public readonly bool IsLob;

        public FlightView(Vec2 offset, float height, Vec2 velocity, float upSpeed, bool isLob)
        {
            Offset = offset;
            Height = height;
            Velocity = velocity;
            UpSpeed = upSpeed;
            IsLob = isLob;
        }
    }

    /// <summary>Predicts when a flying item reaches a (standing) player, to show when pressing catch would work.</summary>
    public static class CatchTiming
    {
        private const float Step = 0.02f;
        // An item starting lower than this (m) rolls along the floor instead of falling.
        private const float RollingHeight = 0.2f;

        /// <summary>First moment the item is inside <paramref name="zone"/>, between <paramref name="from"/> and <paramref name="to"/> s after its flight started.</summary>
        public static bool TryTimeToContact(FlightView item, ContactZone zone, float gravity, float damping, float from, float to, out float time)
        {
            for (time = from; time < to; time += Step)
            {
                var height = HeightAt(item, gravity, damping, time);
                if (item.IsLob && HeightAt(item, gravity, damping, time + Step) >= height) continue;
                var offset = new Vec2(
                    item.Offset.X + ThrowArc.Displacement(item.Velocity.X, 0f, damping, time),
                    item.Offset.Z + ThrowArc.Displacement(item.Velocity.Z, 0f, damping, time));
                if (zone.Contains(offset, height)) return true;
            }
            return false;
        }

        private static float HeightAt(FlightView item, float gravity, float damping, float time)
        {
            var height = item.Height + ThrowArc.Displacement(item.UpSpeed, -gravity, damping, time);
            return item.Height < RollingHeight && !item.IsLob && height < item.Height ? item.Height : height;
        }
    }
}
