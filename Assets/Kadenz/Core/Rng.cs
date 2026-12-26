namespace Kadenz.Core
{
    /// <summary>Small seeded random generator: the same seed gives the same numbers on every machine.</summary>
    public struct Rng
    {
        private uint _state;

        public Rng(int seed)
        {
            // Spreads neighbouring seeds apart; xorshift must not start at 0.
            var mixed = unchecked((uint)seed * 2654435761u) ^ 0x9E3779B9u;
            mixed ^= mixed >> 16;
            mixed = unchecked(mixed * 0x85EBCA6Bu);
            mixed ^= mixed >> 13;
            _state = mixed == 0 ? 1u : mixed;
        }

        private uint Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return _state;
        }

        /// <summary>0 (inclusive) to 1 (exclusive).</summary>
        public float Value() => (Next() >> 8) * (1f / 16777216f);

        public float Range(float min, float max) => min + (max - min) * Value();

        /// <summary><paramref name="max"/> is exclusive.</summary>
        public int Range(int min, int max) => min + (int)(Next() % (uint)(max - min));
    }
}
