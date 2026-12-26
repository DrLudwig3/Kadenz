using System.Collections.Generic;

namespace Kadenz.Core.Sequences
{
    /// <summary>One occurrence of an ability inside a master sequence.</summary>
    public readonly struct Activation
    {
        /// <summary>Index into <see cref="SequenceLibrary.Abilities"/>.</summary>
        public readonly int Ability;
        public readonly int Start;
        public readonly int Length;

        public Activation(int ability, int start, int length)
        {
            Ability = ability;
            Start = start;
            Length = length;
        }

        /// <summary>Position after the last token.</summary>
        public int End => Start + Length;
    }

    /// <summary>
    /// Finds every ability in a master sequence. Only uninterrupted occurrences count, tokens are not used up,
    /// so overlapping abilities all fire, and an ability found twice fires twice.
    /// </summary>
    public static class SequenceMatcher
    {
        /// <summary>
        /// Fills <paramref name="results"/> in firing order: by start position, then shorter first, then
        /// library order.
        /// </summary>
        public static void FindAll(SequenceLibrary library, string master, List<Activation> results)
        {
            results.Clear();
            if (string.IsNullOrEmpty(master)) return;
            for (var start = 0; start < master.Length; start++)
            {
                var first = results.Count;
                for (var i = 0; i < library.Abilities.Count; i++)
                {
                    var sequence = library.Abilities[i].Sequence;
                    if (string.IsNullOrEmpty(sequence) || start + sequence.Length > master.Length) continue;
                    if (string.CompareOrdinal(master, start, sequence, 0, sequence.Length) != 0) continue;

                    var at = results.Count;
                    while (at > first && results[at - 1].Length > sequence.Length) at--;
                    results.Insert(at, new Activation(i, start, sequence.Length));
                }
            }
        }

        public static List<Activation> FindAll(SequenceLibrary library, string master)
        {
            var results = new List<Activation>();
            FindAll(library, master, results);
            return results;
        }

        /// <summary>Tokens placed in <paramref name="master"/>, not counting empty sockets.</summary>
        public static int TokenCount(string master)
        {
            var count = 0;
            foreach (var symbol in master)
            {
                if (symbol != TokenDefinition.Empty) count++;
            }
            return count;
        }
    }
}
