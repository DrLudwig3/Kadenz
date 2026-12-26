using System.Collections.Generic;
using Kadenz.Core.Sequences;

namespace Kadenz.Tests.EditMode
{
    /// <summary>The starter library of the slice 1 spec, independent of the asset's balancing.</summary>
    internal static class TestLibrary
    {
        public static readonly TokenDefinition[] Tokens =
        {
            new TokenDefinition('L', TokenType.Neutral), new TokenDefinition('R', TokenType.Neutral),
            new TokenDefinition('H', TokenType.Neutral), new TokenDefinition('A', TokenType.Attack),
            new TokenDefinition('S', TokenType.Shield), new TokenDefinition('G', TokenType.Energy),
            new TokenDefinition('X', TokenType.Attack, 1), new TokenDefinition('U', TokenType.Upgrade),
        };

        public static SequenceLibrary Create() => new SequenceLibrary(Tokens, new[]
        {
            Shot("Basic", "LAL", 10f), Shot("Strong", "RAL", 25f),
            Shot("BroadsideA", "RHALL", 10f), Shot("BroadsideB", "LLAHR", 10f),
            new AbilityDefinition { Name = "Shield", Sequence = "LSR", Type = TokenType.Shield, Effect = AbilityEffect.Shield, Amount = 3f },
            new AbilityDefinition { Name = "Energy", Sequence = "RGL", Type = TokenType.Energy, Effect = AbilityEffect.Energy, Amount = 1f },
            Shot("Bomb", "RHXAHL", 80f, 2.5f),
            Boost("AttackUp", "ALU", TokenType.Attack, 1.25f), Boost("ShieldUp", "LSRU", TokenType.Shield, 2f),
        });

        private static AbilityDefinition Shot(string name, string sequence, float damage, float blast = 0f) => new AbilityDefinition
        {
            Name = name, Sequence = sequence, Type = TokenType.Attack, Effect = AbilityEffect.Shots,
            Damage = damage, Speed = 20f, Radius = 0.2f, BlastRadius = blast,
        };

        private static AbilityDefinition Boost(string name, string sequence, TokenType boosts, float amount) => new AbilityDefinition
        {
            Name = name, Sequence = sequence, Type = TokenType.Upgrade, Effect = AbilityEffect.Boost,
            Boosts = boosts, Amount = amount, MayContainOthers = boosts == TokenType.Shield,
        };

        public static string Describe(SequenceLibrary library, string master)
        {
            var parts = new List<string>();
            foreach (var match in SequenceMatcher.FindAll(library, master)) parts.Add($"{library.Abilities[match.Ability].Name}@{match.Start}");
            return string.Join(" ", parts);
        }
    }
}
