namespace Kadenz.Core
{
    public readonly struct DispenserConfig
    {
        /// <summary>Minimum time (s) between two items.</summary>
        public readonly float Cooldown;

        /// <summary>Most items alive at once; the oldest goes when a new one would exceed it.</summary>
        public readonly int MaxItems;

        public DispenserConfig(float cooldown, int maxItems)
        {
            Cooldown = cooldown;
            MaxItems = maxItems < 1 ? 1 : maxItems;
        }
    }

    /// <summary>An endless supply (vending machine): a cooldown between uses and a cap on live items.</summary>
    public sealed class Dispenser
    {
        private readonly DispenserConfig _config;
        private double _lastDispense = double.NegativeInfinity;

        public Dispenser(DispenserConfig config)
        {
            _config = config;
        }

        public int LiveItems { get; private set; }

        /// <summary>
        /// Hands out an item if the cooldown allows it. <paramref name="evictOldest"/> is true when the cap is
        /// reached: the caller removes the oldest item (the count already accounts for that).
        /// </summary>
        public bool TryDispense(double now, out bool evictOldest)
        {
            evictOldest = false;
            if (now - _lastDispense < _config.Cooldown) return false;
            _lastDispense = now;
            if (LiveItems >= _config.MaxItems) evictOldest = true;
            else LiveItems++;
            return true;
        }

        /// <summary>An item disappeared for another reason (fell out, scene left).</summary>
        public void OnItemRemoved()
        {
            if (LiveItems > 0) LiveItems--;
        }

        public void Clear() => LiveItems = 0;
    }
}
