using System;
using System.Collections.Generic;

namespace Kadenz.Core.Sequences
{
    /// <summary>All tokens and abilities of the game.</summary>
    public sealed class SequenceLibrary
    {
        private readonly Dictionary<char, TokenDefinition> _bySymbol = new Dictionary<char, TokenDefinition>();

        public SequenceLibrary(IReadOnlyList<TokenDefinition> tokens, IReadOnlyList<AbilityDefinition> abilities)
        {
            Tokens = tokens;
            Abilities = abilities;
            foreach (var token in tokens)
            {
                if (token.Symbol == TokenDefinition.Empty || _bySymbol.ContainsKey(token.Symbol))
                    throw new ArgumentException($"Token symbol '{token.Symbol}' is reserved or used twice.");
                _bySymbol.Add(token.Symbol, token);
            }
        }

        public IReadOnlyList<TokenDefinition> Tokens { get; }
        public IReadOnlyList<AbilityDefinition> Abilities { get; }

        public bool IsToken(char symbol) => _bySymbol.ContainsKey(symbol);

        public bool TryGetToken(char symbol, out TokenDefinition token) => _bySymbol.TryGetValue(symbol, out token);

        /// <summary>Energy one activation of <paramref name="ability"/> costs: the sum over its tokens.</summary>
        public int EnergyCost(AbilityDefinition ability)
        {
            var cost = 0;
            foreach (var symbol in ability.Sequence)
            {
                if (_bySymbol.TryGetValue(symbol, out var token)) cost += token.EnergyCost;
            }
            return cost;
        }
    }
}
