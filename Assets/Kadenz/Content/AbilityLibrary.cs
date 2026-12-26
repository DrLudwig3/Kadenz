using System;
using Kadenz.Core.Sequences;
using UnityEngine;

namespace Kadenz.Content
{
    /// <summary>The token alphabet with its colours and all abilities. Data only; the rules are in Core.</summary>
    [CreateAssetMenu(menuName = "Kadenz/Ability Library", fileName = "AbilityLibrary")]
    public sealed class AbilityLibrary : ScriptableObject
    {
        [Tooltip("Symbols are single characters; sequences are written with them.")]
        public TokenDefinition[] Tokens = Array.Empty<TokenDefinition>();
        [Tooltip("One colour per token, in the same order.")]
        public Color[] TokenColors = Array.Empty<Color>();
        public AbilityDefinition[] Abilities = Array.Empty<AbilityDefinition>();

        private SequenceLibrary _library;

        /// <summary>The Core view of this asset.</summary>
        public SequenceLibrary Library => _library ??= new SequenceLibrary(Tokens, Abilities);

        public Color ColorOf(char symbol)
        {
            for (var i = 0; i < Tokens.Length && i < TokenColors.Length; i++)
            {
                if (Tokens[i].Symbol == symbol) return TokenColors[i];
            }
            return Color.grey;
        }

        // Rebuilt after edits in the inspector; also covers Play mode without a script reload.
        private void OnEnable() => _library = null;
        private void OnValidate() => _library = null;
    }
}
