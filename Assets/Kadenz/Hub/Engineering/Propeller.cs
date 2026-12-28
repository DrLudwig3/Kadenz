using System.Collections.Generic;
using Kadenz.Core.Pilot;
using Kadenz.Core.Sequences;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>A propeller next to the stern deck: turns faster the more tokens are in it; the sign shows their bonus.</summary>
    public sealed class Propeller : MonoBehaviour
    {
        [SerializeField] private Transform _blades;
        [SerializeField] private TextMesh _sign;
        [SerializeField, Min(0f)] private float _degreesPerSecondPerToken = 240f;

        private float _speed;

        public void Show(string tokens, PropellerBonus bonus)
        {
            _speed = SequenceMatcher.TokenCount(tokens) * _degreesPerSecondPerToken;
            var parts = new List<string>();
            if (bonus.Speed > 0f) parts.Add($"+{bonus.Speed * 100f:0}% speed");
            if (bonus.Damage > 0f) parts.Add($"+{bonus.Damage * 100f:0}% damage");
            if (bonus.ShieldsPerSecond > 0f) parts.Add($"Shield every {1f / bonus.ShieldsPerSecond:0.#} s");
            if (bonus.EnergyPerSecond > 0f) parts.Add($"Energy every {1f / bonus.EnergyPerSecond:0.#} s");
            _sign.text = "Propeller\n" + (parts.Count > 0 ? string.Join("\n", parts) : "no bonus");
        }

        private void Update() => _blades.Rotate(0f, 0f, _speed * Time.deltaTime, Space.Self);
    }
}
