using System;
using System.Collections.Generic;

namespace Kadenz.Core.Sequences
{
    public enum LintSeverity
    {
        Warning,
        Error,
    }

    public readonly struct LintFinding
    {
        public readonly LintSeverity Severity;
        public readonly string Ability;
        public readonly string Message;

        public LintFinding(LintSeverity severity, string ability, string message)
        {
            Severity = severity;
            Ability = ability;
            Message = message;
        }

        public override string ToString() => $"{Severity}: {Ability}: {Message}";
    }

    /// <summary>Checks an ability library against the design rules (concept, sections 5 and 6).</summary>
    public static class LibraryLinter
    {
        public static List<LintFinding> Lint(SequenceLibrary library)
        {
            var findings = new List<LintFinding>();
            foreach (var ability in library.Abilities) LintOne(library, ability, findings);
            LintPairs(library, findings);
            return findings;
        }

        /// <summary>
        /// Most tokens the end of <paramref name="first"/> shares with the start of <paramref name="second"/>
        /// when chained (never the whole sequence).
        /// </summary>
        public static int OverlapDepth(string first, string second)
        {
            for (var depth = Math.Min(first.Length, second.Length) - 1; depth > 0; depth--)
            {
                if (string.CompareOrdinal(first, first.Length - depth, second, 0, depth) == 0) return depth;
            }
            return 0;
        }

        /// <summary>Extra tokens needed to fire <paramref name="second"/> as well, directly after <paramref name="first"/>.</summary>
        public static int MarginalCost(string first, string second) => second.Length - OverlapDepth(first, second);

        private static void LintOne(SequenceLibrary library, AbilityDefinition ability, List<LintFinding> findings)
        {
            void Error(string message) => findings.Add(new LintFinding(LintSeverity.Error, ability.Name, message));
            void Warn(string message) => findings.Add(new LintFinding(LintSeverity.Warning, ability.Name, message));

            var sequence = ability.Sequence;
            if (string.IsNullOrEmpty(sequence))
            {
                Error("has no sequence");
                return;
            }

            var hasOwnType = false;
            for (var i = 0; i < sequence.Length; i++)
            {
                if (!library.TryGetToken(sequence[i], out var token))
                {
                    Error($"unknown token '{sequence[i]}'");
                    continue;
                }
                hasOwnType |= token.Type == ability.Type;
                var atEdge = i == 0 || i == sequence.Length - 1;
                if (token.Type == TokenType.Upgrade)
                {
                    if (i != sequence.Length - 1) Error($"upgrade token '{token.Symbol}' has to be the last one");
                }
                // An upgrade is short on purpose: it docks onto the typed token inside the ability it improves.
                else if (atEdge && token.Type != TokenType.Neutral && ability.Type != TokenType.Upgrade)
                {
                    Warn($"typed token '{token.Symbol}' on the edge docks onto every ability of its type");
                }
            }
            if (!hasOwnType) Error($"contains no {ability.Type} token");
        }

        private static void LintPairs(SequenceLibrary library, List<LintFinding> findings)
        {
            var abilities = library.Abilities;
            for (var i = 0; i < abilities.Count; i++)
            {
                for (var j = 0; j < abilities.Count; j++)
                {
                    if (i == j || string.IsNullOrEmpty(abilities[i].Sequence) || string.IsNullOrEmpty(abilities[j].Sequence)) continue;
                    if (abilities[i].Sequence == abilities[j].Sequence)
                    {
                        if (i < j) findings.Add(new LintFinding(LintSeverity.Error, abilities[i].Name, $"same sequence as {abilities[j].Name}"));
                    }
                    else if (!abilities[i].MayContainOthers && abilities[i].Sequence.Contains(abilities[j].Sequence))
                    {
                        findings.Add(new LintFinding(LintSeverity.Error, abilities[i].Name, $"contains {abilities[j].Name}, which would always fire along"));
                    }
                }
            }
        }
    }
}
