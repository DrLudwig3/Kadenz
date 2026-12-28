using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Door of the machine room in the deckhouse: batteries go in here. What they buy is not decided yet.</summary>
    public sealed class MachineRoom : Interactable
    {
        [SerializeField] private TextMesh _sign;

        private int _shown = -1;

        public override string PromptFor(HandContent hands) => hands.HasBattery ? "Load battery" : null;

        public void Show(int batteries)
        {
            if (_shown == batteries) return;
            _shown = batteries;
            _sign.text = $"Batteries: {batteries}";
        }
    }
}
