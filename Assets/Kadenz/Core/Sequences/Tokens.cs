using System;

namespace Kadenz.Core.Sequences
{
    /// <summary>What a token stands for. Neutral tokens only bridge; the others give an ability its type.</summary>
    public enum TokenType
    {
        Neutral = 0,
        Attack = 1,
        Shield = 2,
        Energy = 3,
        Upgrade = 4,
    }

    /// <summary>
    /// One token kind. <see cref="Symbol"/> is its id: sequences are strings of symbols, and a token only
    /// ever matches itself.
    /// </summary>
    [Serializable]
    public sealed class TokenDefinition
    {
        /// <summary>An empty socket. Matches nothing, so a gap splits a master sequence.</summary>
        public const char Empty = '.';

        public char Symbol;
        public TokenType Type;
        /// <summary>Energy each activation containing this token costs.</summary>
        public int EnergyCost;

        public TokenDefinition()
        {
        }

        public TokenDefinition(char symbol, TokenType type, int energyCost = 0)
        {
            Symbol = symbol;
            Type = type;
            EnergyCost = energyCost;
        }
    }
}
