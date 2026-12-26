using System;

namespace Kadenz.Core.Sequences
{
    public enum AbilityEffect
    {
        /// <summary>Fires <see cref="AbilityDefinition.Count"/> shots.</summary>
        Shots = 0,
        /// <summary>Absorbs the next hit for <see cref="AbilityDefinition.Amount"/> seconds.</summary>
        Shield = 1,
        /// <summary>Adds <see cref="AbilityDefinition.Amount"/> energy.</summary>
        Energy = 2,
        /// <summary>
        /// Multiplies the strength of the ability of type <see cref="AbilityDefinition.Boosts"/> that ends
        /// directly before this sequence's last token by <see cref="AbilityDefinition.Amount"/>.
        /// </summary>
        Boost = 3,
    }

    /// <summary>An ability: the token sequence that triggers it and what it does.</summary>
    [Serializable]
    public sealed class AbilityDefinition
    {
        public string Name = "";
        public string Sequence = "";
        public TokenType Type;
        /// <summary>Set on purpose when this sequence contains another ability, which then always fires along.</summary>
        public bool MayContainOthers;

        public AbilityEffect Effect;
        public float Amount;
        public TokenType Boosts;

        // Shots. Angles are degrees to the right of straight ahead.
        public int Count = 1;
        public float Damage;
        public float Speed;
        public float Radius;
        public float BlastRadius;
        public float Angle;
        public float Spread;
    }
}
