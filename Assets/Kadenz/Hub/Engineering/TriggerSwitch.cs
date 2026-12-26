using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Chooses what sets a slot off (a pilot button or an event).</summary>
    public sealed class TriggerSwitch : Interactable
    {
        [SerializeField] private int _slot;

        public int Slot => _slot;
    }
}
