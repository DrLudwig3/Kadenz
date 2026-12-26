using Kadenz.Hub;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>
    /// Bottom of the screen: the controls drawn as keycaps (or pad buttons). A button lights up only while it
    /// does something, and Catch glows while pressing it would catch a can. IMGUI placeholder.
    /// </summary>
    internal sealed class ControlsBar
    {
        private enum CapState { Dim, Ready, Glow }

        // Layout in units of an 800 px high screen; scaled to the window.
        private const float ReferenceHeight = 800f;
        private const float Gap = 18f;
        private const float MoveCap = 38f;
        private const float MoveGap = 4f;
        private const float MoveWidth = MoveCap * 3f + MoveGap * 2f;
        private const float DashWidth = 130f;
        private const float Column = 96f;
        private const float ThrowColumn = 124f;
        private const float Cap = 50f;
        private const float ThrowCap = 66f;
        private const float LabelHeight = 26f;
        private const float BottomMargin = 10f;
        private const float TotalWidth = MoveWidth + DashWidth + Column * 3f + ThrowColumn + Gap * 5f;

        private static readonly Color s_dimFace = new Color(0.16f, 0.14f, 0.13f, 0.55f);
        private static readonly Color s_dimText = new Color(1f, 1f, 1f, 0.4f);
        private static readonly Color s_readyFace = new Color(0.96f, 0.91f, 0.80f, 1f);
        private static readonly Color s_readyEdge = new Color(0.58f, 0.48f, 0.34f, 1f);
        private static readonly Color s_glowFace = new Color(1f, 0.82f, 0.25f, 1f);
        private static readonly Color s_glowEdge = new Color(0.75f, 0.45f, 0.05f, 1f);
        private static readonly Color s_darkText = new Color(0.18f, 0.13f, 0.10f, 1f);

        private GUIStyle _capText;
        private GUIStyle _label;

        public void Draw(CrewPlayer player)
        {
            if (Event.current.type != EventType.Repaint || player.IsFalling) return;
            EnsureStyles();

            var scale = Mathf.Min(Screen.height / ReferenceHeight, Screen.width / (TotalWidth + 2f * Gap));
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            // Caps stand on this line, their labels hang below it.
            var baseline = Screen.height / scale - BottomMargin - LabelHeight;
            var x = (Screen.width / scale - TotalWidth) * 0.5f;
            var pad = player.UsesGamepad;
            var carrying = player.IsCarrying;

            DrawMove(player, pad, x, baseline);
            x += MoveWidth + Gap;

            DrawButton(player.ButtonLabel(PlayerInputReader.DashAction), "Dash", CapState.Ready, pad, x, baseline, DashWidth,
                pad ? Cap : DashWidth, pad ? Cap : MoveCap);
            x += DashWidth + Gap;

            var hint = player.InteractHint;
            DrawButton(player.ButtonLabel(PlayerInputReader.InteractAction), hint ?? "Interact", hint != null ? CapState.Ready : CapState.Dim,
                pad, x, baseline, Column, Cap, Cap);
            x += Column + Gap;

            if (carrying)
            {
                _label.normal.textColor = Color.white;
                var width = ThrowColumn + 2f * (Column + Gap);
                GUI.Label(new Rect(x, baseline - ThrowCap - LabelHeight - 6f, width, LabelHeight), $"In hand: {player.CarriedItemName}", _label);
            }
            var throwState = player.CanCatchNow ? CapState.Glow : carrying ? CapState.Ready : CapState.Dim;
            var throwLabel = player.CanCatchNow ? "CATCH!" : carrying ? "Throw (hold)" : "Catch";
            DrawButton(player.ButtonLabel(PlayerInputReader.ThrowAction), throwLabel, throwState, pad, x, baseline, ThrowColumn, ThrowCap, ThrowCap);
            x += ThrowColumn + Gap;

            var handState = carrying ? CapState.Ready : CapState.Dim;
            DrawButton(player.ButtonLabel(PlayerInputReader.UseAction), "Drink", player.CarriedToken != null ? CapState.Dim : handState, pad, x, baseline, Column, Cap, Cap);
            x += Column + Gap;
            DrawButton(player.ButtonLabel(PlayerInputReader.DropAction), "Drop", handState, pad, x, baseline, Column, Cap, Cap);

            GUI.matrix = previous;
        }

        private void DrawMove(CrewPlayer player, bool pad, float x, float baseline)
        {
            if (pad)
            {
                var size = MoveCap * 2f + MoveGap;
                var ring = new Rect(x + (MoveWidth - size) * 0.5f, baseline - size, size, size);
                Fill(ring, s_dimFace, size * 0.5f);
                var knob = Grow(ring, -size * 0.2f);
                DrawCap(knob, "L", CapState.Ready, knob.width * 0.5f);
            }
            else
            {
                const float step = MoveCap + MoveGap;
                DrawMoveKey(player, "up", x + step, baseline - MoveCap - step);
                DrawMoveKey(player, "left", x, baseline - MoveCap);
                DrawMoveKey(player, "down", x + step, baseline - MoveCap);
                DrawMoveKey(player, "right", x + 2f * step, baseline - MoveCap);
            }
            DrawLabel("Move", CapState.Ready, x, baseline, MoveWidth);
        }

        private void DrawMoveKey(CrewPlayer player, string direction, float x, float y) =>
            DrawCap(new Rect(x, y, MoveCap, MoveCap), player.MoveKeyLabel(direction), CapState.Ready, 7f);

        private void DrawButton(string key, string label, CapState state, bool round, float x, float baseline, float columnWidth, float width, float height)
        {
            var rect = new Rect(x + (columnWidth - width) * 0.5f, baseline - height, width, height);
            if (state == CapState.Glow)
            {
                var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f);
                rect = Grow(rect, 3f + 4f * pulse);
                for (var ring = 3; ring >= 1; ring--)
                {
                    var halo = Grow(rect, ring * (4f + 2f * pulse));
                    Fill(halo, new Color(1f, 0.8f, 0.2f, 0.22f), round ? halo.height * 0.5f : 10f + ring * 5f);
                }
            }
            DrawCap(rect, key, state, round ? rect.height * 0.5f : 9f);
            DrawLabel(label, state, x, baseline, columnWidth);
        }

        private void DrawCap(Rect rect, string text, CapState state, float radius)
        {
            if (state == CapState.Dim) Fill(rect, s_dimFace, radius);
            else
            {
                // The darker edge below makes it look like a raised key.
                Fill(rect, state == CapState.Glow ? s_glowEdge : s_readyEdge, radius);
                rect.height -= 4f;
                Fill(rect, state == CapState.Glow ? s_glowFace : s_readyFace, radius);
            }
            _capText.normal.textColor = state == CapState.Dim ? s_dimText : s_darkText;
            // Long names ("Triangle") have to fit into a round button.
            _capText.fontSize = Mathf.RoundToInt(Mathf.Min(rect.height * 0.5f, 1.5f * rect.width / Mathf.Max(1, text.Length)));
            GUI.Label(rect, text, _capText);
        }

        private void DrawLabel(string text, CapState state, float x, float baseline, float width)
        {
            _label.normal.textColor = state == CapState.Glow ? s_glowFace : state == CapState.Ready ? Color.white : s_dimText;
            GUI.Label(new Rect(x - Gap * 0.5f, baseline + 4f, width + Gap, LabelHeight - 2f), text, _label);
        }

        private static void Fill(Rect rect, Color color, float radius) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);

        private static Rect Grow(Rect rect, float by) => new Rect(rect.x - by, rect.y - by, rect.width + 2f * by, rect.height + 2f * by);

        private void EnsureStyles()
        {
            if (_label != null) return;
            _capText = CenteredBold();
            _label = CenteredBold();
            _label.fontSize = 16;
        }

        private static GUIStyle CenteredBold() => new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Overflow,
            padding = new RectOffset(),
        };
    }
}
