using Kadenz.Content;
using Kadenz.Core.Sequences;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Draws a token sequence as coloured chips (IMGUI placeholder).</summary>
    public static class TokenChips
    {
        private static readonly Color s_empty = new Color(1f, 1f, 1f, 0.12f);

        private static GUIStyle s_letter;

        // Entering Play mode does not reload scripts in this project; a style from the last run can be stale.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_letter = null;

        /// <summary>Draws from <paramref name="x"/> to the right. Bit i of <paramref name="lit"/> gives chip i a bright frame.</summary>
        public static void Draw(AbilityLibrary library, string tokens, float x, float y, float size, uint lit = 0)
        {
            s_letter ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, padding = new RectOffset(), clipping = TextClipping.Overflow,
            };
            s_letter.fontSize = Mathf.RoundToInt(size * 0.6f);
            s_letter.normal.textColor = new Color(0.1f, 0.08f, 0.06f);
            var gap = size * 0.12f;
            for (var i = 0; i < tokens.Length; i++)
            {
                var rect = new Rect(x + i * (size + gap), y, size, size);
                var empty = tokens[i] == TokenDefinition.Empty;
                if ((lit & (1u << i)) != 0) Fill(new Rect(rect.x - gap, rect.y - gap, size + 2f * gap, size + 2f * gap), Color.white, size * 0.25f);
                Fill(rect, empty ? s_empty : library.ColorOf(tokens[i]), size * 0.2f);
                if (!empty) GUI.Label(rect, tokens[i].ToString(), s_letter);
            }
        }

        public static void Fill(Rect rect, Color color, float radius = 0f) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
    }
}
