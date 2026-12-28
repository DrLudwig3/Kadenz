using System.Collections.Generic;
using Kadenz.Content;
using Kadenz.Core.Pilot;
using Kadenz.Core.Sequences;
using Kadenz.Hub;
using Kadenz.Net;
using UnityEngine;

namespace Kadenz.Pilot
{
    /// <summary>
    /// On-screen display of a mission (IMGUI placeholder): ship status for everyone, the slots for the
    /// pilot, the recipe list for engineers.
    /// </summary>
    internal sealed class MissionHud
    {
        private const float ReferenceHeight = 800f;
        private const float LitTime = 0.35f;
        private const float NoticeTime = 3f;

        private static readonly Color s_panel = new Color(0.10f, 0.08f, 0.07f, 0.72f);
        private static readonly Color s_track = new Color(1f, 1f, 1f, 0.15f);
        private static readonly Color s_hull = new Color(0.90f, 0.35f, 0.25f);
        private static readonly Color s_energy = new Color(0.95f, 0.80f, 0.25f);
        private static readonly Color s_shield = new Color(0.40f, 0.75f, 1f);
        private static readonly Color s_progress = new Color(0.75f, 0.60f, 0.35f);
        private static readonly Color s_fizzled = new Color(1f, 0.5f, 0.4f);

        private readonly uint[] _lit = new uint[Loadout.MaxSlots];
        private readonly float[] _litUntil = new float[Loadout.MaxSlots];
        private readonly float[] _fizzledUntil = new float[Loadout.MaxSlots];
        private readonly string[] _describedTokens = new string[Loadout.MaxSlots];
        private readonly string[] _descriptions = new string[Loadout.MaxSlots];
        private readonly List<Activation> _matches = new List<Activation>();
        private float _cargoNoticeUntil;
        private GUIStyle _left;
        private GUIStyle _center;
        private GUIStyle _big;

        /// <summary>Lights up the chips of everything that fired.</summary>
        public void ShowFired(SequenceLibrary library, int slot, string tokens, uint fizzledMask)
        {
            SequenceMatcher.FindAll(library, tokens, _matches);
            _lit[slot] = 0;
            for (var i = 0; i < _matches.Count; i++)
            {
                if ((fizzledMask & (1u << i)) != 0) continue;
                for (var at = _matches[i].Start; at < _matches[i].End; at++) _lit[slot] |= 1u << at;
            }
            _litUntil[slot] = Time.time + LitTime;
            if (fizzledMask != 0) _fizzledUntil[slot] = Time.time + 1f;
        }

        public void ShowCargoCaught() => _cargoNoticeUntil = Time.time + NoticeTime;

        /// <param name="sim">The simulation if this machine flies, for values without network delay.</param>
        public void Draw(MissionLink link, PilotSim sim, bool cockpit)
        {
            if (Event.current.type != EventType.Repaint) return;
            EnsureStyles();
            var scale = Screen.height / ReferenceHeight;
            var width = Screen.width / scale;
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            DrawStatus(link, sim, width);
            if (cockpit && sim != null) DrawSlots(link.Tuning, sim, width);
            else DrawRecipes(link.Tuning.Library, width);
            DrawBatteries(link.Batteries, width);
            DrawOutcome(sim != null ? sim.Outcome : link.Status.Outcome, width);

            GUI.matrix = previous;
        }

        private void DrawStatus(MissionLink link, PilotSim sim, float width)
        {
            var pilot = link.Tuning.Pilot;
            var status = link.Status;
            var hull = sim?.Hull ?? status.Hull;
            var energy = sim?.Energy ?? status.Energy;
            var kills = sim?.Kills ?? status.Kills;
            var shielded = sim != null ? sim.ShieldTime > 0f : status.Shielded;
            var distance = sim?.ScrollDistance ?? status.Scroll;

            const float panelWidth = 420f;
            var x = (width - panelWidth) * 0.5f;
            TokenChips.Fill(new Rect(x, 8f, panelWidth, 78f), s_panel, 8f);
            Bar(new Rect(x + 80f, 16f, 250f, 16f), (float)hull / pilot.Hull, shielded ? s_shield : s_hull);
            GUI.Label(new Rect(x + 10f, 12f, 70f, 24f), shielded ? "Shield" : "Hull", _left);
            GUI.Label(new Rect(x + 340f, 12f, 80f, 24f), $"{hull}/{pilot.Hull}", _left);
            Bar(new Rect(x + 80f, 40f, 250f, 16f), (float)energy / pilot.MaxEnergy, s_energy);
            GUI.Label(new Rect(x + 10f, 36f, 70f, 24f), "Energy", _left);
            GUI.Label(new Rect(x + 340f, 36f, 80f, 24f), $"{energy}/{pilot.MaxEnergy}", _left);
            Bar(new Rect(x + 80f, 66f, 250f, 8f), distance / (pilot.MissionSeconds * pilot.ScrollSpeed), s_progress);
            GUI.Label(new Rect(x + 10f, 58f, 70f, 24f), "Route", _left);
            GUI.Label(new Rect(x + 340f, 58f, 80f, 24f), $"{kills} down", _left);
        }

        private void DrawBatteries(int count, float width)
        {
            var caught = Time.time < _cargoNoticeUntil;
            if (count == 0 && !caught) return;
            var panel = new Rect((width - 420f) * 0.5f, 90f, 420f, 28f);
            TokenChips.Fill(panel, s_panel, 8f);
            GUI.Label(new Rect(panel.x + 10f, panel.y + 2f, 400f, 24f),
                caught ? "Battery caught! It lands on the stern deck." : $"Batteries in the machine room: {count}", _left);
        }

        private void DrawSlots(MissionTuning tuning, PilotSim sim, float width)
        {
            const float panelWidth = 300f;
            const float panelHeight = 92f;
            const float gap = 14f;
            var count = 0;
            while (count < Loadout.MaxSlots && sim.TokensOf(count).Length > 0) count++;
            var x = (width - (panelWidth * count + gap * (count - 1))) * 0.5f;
            var y = ReferenceHeight - panelHeight - 10f;
            for (var slot = 0; slot < count; slot++, x += panelWidth + gap)
            {
                var tokens = sim.TokensOf(slot);
                TokenChips.Fill(new Rect(x, y, panelWidth, panelHeight), s_panel, 8f);
                GUI.Label(new Rect(x + 10f, y + 4f, panelWidth - 20f, 22f), tuning.Pilot.TriggerFor(sim.TriggerOf(slot)).Name, _left);
                TokenChips.Draw(tuning.Library, tokens, x + 12f, y + 28f, 29f, Time.time < _litUntil[slot] ? _lit[slot] : 0u);
                var fizzled = Time.time < _fizzledUntil[slot];
                _left.normal.textColor = fizzled ? s_fizzled : Color.white;
                GUI.Label(new Rect(x + 10f, y + 60f, panelWidth - 20f, 22f), fizzled ? "Not enough energy!" : Describe(tuning, slot, tokens), _left);
                _left.normal.textColor = Color.white;
                Bar(new Rect(x + 10f, y + panelHeight - 8f, panelWidth - 20f, 4f), 1f - sim.CooldownFraction(slot), s_progress);
            }
        }

        private string Describe(MissionTuning tuning, int slot, string tokens)
        {
            if (_describedTokens[slot] == tokens) return _descriptions[slot];
            _describedTokens[slot] = tokens;
            return _descriptions[slot] = AbilitySummary.Describe(tuning.Library.Library, tokens);
        }

        private void DrawRecipes(AbilityLibrary library, float width)
        {
            const float rowHeight = 24f;
            const float panelWidth = 262f;
            const float top = 8f;
            var x = width - panelWidth - 8f;
            var height = library.Abilities.Length * rowHeight + 34f;
            TokenChips.Fill(new Rect(x, top, panelWidth, height), s_panel, 8f);
            GUI.Label(new Rect(x + 10f, top + 2f, panelWidth, 24f), "Recipes (overlap them!)", _left);
            for (var i = 0; i < library.Abilities.Length; i++)
            {
                var y = top + 28f + i * rowHeight;
                TokenChips.Draw(library, library.Abilities[i].Sequence, x + 8f, y, 17f);
                GUI.Label(new Rect(x + 128f, y - 4f, panelWidth - 128f, 24f), library.Abilities[i].Name, _left);
            }
        }

        private void DrawOutcome(MissionOutcome outcome, float width)
        {
            if (outcome == MissionOutcome.Flying) return;
            var arrived = outcome == MissionOutcome.Arrived;
            TokenChips.Fill(new Rect(0f, 300f, width, 130f), s_panel);
            GUI.Label(new Rect(0f, 310f, width, 70f), arrived ? "Destination reached!" : "The ship is lost", _big);
            GUI.Label(new Rect(0f, 380f, width, 30f), "Back to the crew room...", _center);
        }

        private static void Bar(Rect rect, float fraction, Color color)
        {
            TokenChips.Fill(rect, s_track, rect.height * 0.4f);
            fraction = Mathf.Clamp01(fraction);
            if (fraction > 0f) TokenChips.Fill(new Rect(rect.x, rect.y, rect.width * fraction, rect.height), color, rect.height * 0.4f);
        }

        private void EnsureStyles()
        {
            if (_left != null) return;
            _left = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false };
            _left.normal.textColor = Color.white;
            _center = new GUIStyle(_left) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            _big = new GUIStyle(_center) { fontSize = 46 };
        }
    }
}
