using System.Collections.Generic;

namespace Kadenz.Core.Pilot
{
    public enum TerrainFeatureKind
    {
        Field = 0,
        Tree = 1,
        House = 2,
        Rock = 3,
    }

    public readonly struct TerrainFeature
    {
        public readonly TerrainFeatureKind Kind;
        public readonly float X;
        /// <summary>Offset inside the row, 0..row length.</summary>
        public readonly float Z;
        public readonly float Size;
        /// <summary>0..1, varies the colour.</summary>
        public readonly float Shade;

        public TerrainFeature(TerrainFeatureKind kind, float x, float z, float size, float shade)
        {
            Kind = kind;
            X = x;
            Z = z;
            Size = size;
            Shade = shade;
        }
    }

    /// <summary>
    /// The ground below the ship, one strip at a time. Depends only on seed and row number, so every machine
    /// builds the same ground and only the seed and the distance flown have to be sent.
    /// </summary>
    public static class TerrainRow
    {
        public const float Length = 6f;
        public const int FeatureCount = 9;

        public static void Generate(int seed, int row, float halfWidth, List<TerrainFeature> features)
        {
            features.Clear();
            var random = new Rng(unchecked(seed * 31 + row * 7919));
            for (var i = 0; i < FeatureCount; i++)
            {
                var pick = random.Value();
                var kind = i < 2 ? TerrainFeatureKind.Field
                    : pick < 0.65f ? TerrainFeatureKind.Tree
                    : pick < 0.82f ? TerrainFeatureKind.House
                    : TerrainFeatureKind.Rock;
                features.Add(new TerrainFeature(kind, random.Range(-halfWidth, halfWidth), random.Range(0f, Length),
                    random.Range(0.7f, 1.4f), random.Value()));
            }
        }
    }
}
