namespace Kadenz.Core
{
    /// <summary>An axis-aligned square on the floor. A player counts as inside when their centre is.</summary>
    public readonly struct ZoneArea
    {
        public readonly Vec2 Center;
        public readonly float Size;

        public ZoneArea(Vec2 center, float size)
        {
            Center = center;
            Size = size;
        }

        public bool Contains(Vec2 point)
        {
            var half = Size * 0.5f;
            return point.X >= Center.X - half && point.X <= Center.X + half
                && point.Z >= Center.Z - half && point.Z <= Center.Z + half;
        }
    }
}
