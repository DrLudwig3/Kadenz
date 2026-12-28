using System.Collections.Generic;
using System.Text;
using Kadenz.Content;
using Kadenz.Core.Pilot;
using Kadenz.Core.Sequences;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// The gondolas of the ship, one per slot: shows the loadout the network layer hands in and lights up the
    /// tokens that fired. The length of a sequence is the size of the niche; the gondola
    /// of a slot without sockets is out of order. The propellers follow as further rows of sockets. <see cref="Active"/> is set while the mission scene is loaded.
    /// </summary>
    public sealed class EngineeringDeck : MonoBehaviour
    {
        private static readonly Color s_fired = Color.white;
        private static readonly Color s_fizzled = new Color(0.15f, 0.15f, 0.15f);

        [SerializeField] private MissionTuning _tuning;
        [Tooltip("All sockets, slot by slot; then the propellers, each with Loadout.MaxPropellerSockets.")]
        [SerializeField] private TokenSocket[] _sockets;
        [Tooltip("One sign per slot.")]
        [SerializeField] private TextMesh[] _signs;
        [Tooltip("One trigger lever per slot.")]
        [SerializeField] private GameObject[] _levers;
        [Tooltip("One per slot: what a gondola looks like while it is out of order.")]
        [SerializeField] private GameObject[] _damage;
        [Tooltip("One per slot: shown for a moment when the gun fires.")]
        [SerializeField] private GameObject[] _muzzleFlashes;
        [SerializeField, Min(0f)] private float _muzzleFlashTime = 0.12f;

        [Tooltip("Left and right of the stern.")]
        [SerializeField] private Propeller[] _propellers;
        [SerializeField] private MachineRoom _machineRoom;
        [Tooltip("Batteries the pilot caught fall from here.")]
        [SerializeField] private Transform _cargoDrop;

        private readonly string[] _shown = new string[Loadout.Rows];
        private readonly TriggerKind[] _shownTriggers = new TriggerKind[Loadout.MaxSlots];
        private readonly float[] _flashLeft = new float[Loadout.MaxSlots];
        private readonly List<Activation> _matches = new List<Activation>();

        public static EngineeringDeck Active { get; private set; }

        private void OnEnable() => Active = this;

        private void OnDisable()
        {
            if (Active == this) Active = null;
        }

        private void Update()
        {
            for (var slot = 0; slot < _flashLeft.Length; slot++)
            {
                _flashLeft[slot] -= Time.deltaTime;
                var shown = _flashLeft[slot] > 0f;
                if (_muzzleFlashes[slot].activeSelf != shown) _muzzleFlashes[slot].SetActive(shown);
            }
        }

        public Vector3 CargoDrop => _cargoDrop.position;

        /// <summary>A socket of a slot, or of a propeller (rows from <see cref="Loadout.MaxSlots"/> on).</summary>
        public TokenSocket SocketAt(int row, int socket) => row < Loadout.MaxSlots
            ? _sockets[row * Loadout.MaxSockets + socket]
            : _sockets[Loadout.MaxSlots * Loadout.MaxSockets + (row - Loadout.MaxSlots) * Loadout.MaxPropellerSockets + socket];

        public void ShowBatteries(int count) => _machineRoom.Show(count);

        public void ShowPropeller(int index, string tokens)
        {
            var row = Loadout.MaxSlots + index;
            if (_shown[row] == tokens) return;
            _shown[row] = tokens;
            ShowSockets(row, tokens, Loadout.MaxPropellerSockets);
            _propellers[index].Show(tokens, PropellerBonus.Of(_tuning.Pilot.Propellers, _tuning.Library.Library, tokens));
        }

        private void ShowSockets(int row, string tokens, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var socket = SocketAt(row, i);
                socket.SetOpen(i < tokens.Length);
                if (i < tokens.Length) socket.Show(tokens[i], _tuning.Library.ColorOf(tokens[i]));
            }
        }

        public void Show(int slot, TriggerKind trigger, string tokens)
        {
            if (_shown[slot] == tokens && _shownTriggers[slot] == trigger) return;
            _shown[slot] = tokens;
            _shownTriggers[slot] = trigger;
            var works = tokens.Length > 0;
            _levers[slot].SetActive(works);
            _damage[slot].SetActive(!works);
            ShowSockets(slot, tokens, Loadout.MaxSockets);
            if (!works) _signs[slot].text = "Out of order";
            else _signs[slot].text = $"{_tuning.Pilot.TriggerFor(trigger).Name}\n{AbilitySummary.Describe(_tuning.Library.Library, tokens)}";
        }

        /// <summary>The slot went off with <paramref name="tokens"/> (the niche may have changed since).</summary>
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
                    if (!fizzled) _flashLeft[slot] = _muzzleFlashTime;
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
