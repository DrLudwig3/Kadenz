using System.Collections.Generic;
using System.Text;
using Kadenz.Content;
using Kadenz.Core.Sequences;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// The racks of the engineering deck: shows the loadout the network layer hands in and lights up the
    /// tokens that fired. <see cref="Active"/> is set while the mission scene is loaded.
    /// </summary>
    public sealed class EngineeringDeck : MonoBehaviour
    {
        private static readonly Color s_fired = Color.white;
        private static readonly Color s_fizzled = new Color(0.15f, 0.15f, 0.15f);

        [SerializeField] private MissionTuning _tuning;
        [Tooltip("All sockets, slot by slot.")]
        [SerializeField] private TokenSocket[] _sockets;
        [Tooltip("One sign per slot.")]
        [SerializeField] private TextMesh[] _signs;

        private readonly string[] _shown = new string[Loadout.SlotCount];
        private readonly TriggerKind[] _shownTriggers = new TriggerKind[Loadout.SlotCount];
        private readonly List<Activation> _matches = new List<Activation>();

        public static EngineeringDeck Active { get; private set; }

        private void OnEnable() => Active = this;

        private void OnDisable()
        {
            if (Active == this) Active = null;
        }

        public TokenSocket SocketAt(int slot, int socket) => _sockets[slot * Loadout.SocketCount + socket];

        public void Show(int slot, TriggerKind trigger, string tokens)
        {
            if (_shown[slot] == tokens && _shownTriggers[slot] == trigger) return;
            _shown[slot] = tokens;
            _shownTriggers[slot] = trigger;
            for (var i = 0; i < Loadout.SocketCount; i++) SocketAt(slot, i).Show(tokens[i], _tuning.Library.ColorOf(tokens[i]));
            _signs[slot].text = $"{_tuning.Pilot.TriggerFor(trigger).Name}: {AbilitySummary.Describe(_tuning.Library.Library, tokens)}";
        }

        /// <summary>The slot went off with <paramref name="tokens"/> (the rack may have changed since).</summary>
        public void ShowFired(int slot, string tokens, uint fizzledMask)
        {
            SequenceMatcher.FindAll(_tuning.Library.Library, tokens, _matches);
            // Fizzled matches first, so a token that also belongs to one that fired lights up.
            for (var pass = 0; pass < 2; pass++)
            {
                for (var i = 0; i < _matches.Count; i++)
                {
                    var fizzled = (fizzledMask & (1u << i)) != 0;
                    if (fizzled != (pass == 0)) continue;
                    for (var at = _matches[i].Start; at < _matches[i].End; at++) SocketAt(slot, at).Face.Flash(fizzled ? s_fizzled : s_fired);
                }
            }
        }
    }

    /// <summary>Which abilities a sequence sets off, as text: "2x Basic shot, Shield".</summary>
    public static class AbilitySummary
    {
        public static string Describe(SequenceLibrary library, string tokens)
        {
            var counts = new int[library.Abilities.Count];
            var matches = SequenceMatcher.FindAll(library, tokens);
            foreach (var match in matches) counts[match.Ability]++;
            var text = new StringBuilder();
            foreach (var match in matches)
            {
                var count = counts[match.Ability];
                if (count == 0) continue;
                counts[match.Ability] = 0;
                if (text.Length > 0) text.Append(", ");
                if (count > 1) text.Append(count).Append("x ");
                text.Append(library.Abilities[match.Ability].Name);
            }
            return text.Length > 0 ? text.ToString() : "nothing";
        }
    }
}
