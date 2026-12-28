using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>What a player has in their hands, as far as interactables care.</summary>
    public readonly struct HandContent
    {
        public readonly bool IsFull;
        /// <summary>The carried token; only valid while <see cref="HasToken"/>.</summary>
        public readonly char Token;
        public readonly bool HasToken;
        public readonly bool HasBattery;

        public HandContent(bool isFull, char? token, bool hasBattery = false)
        {
            HasBattery = hasBattery;
            IsFull = isFull;
            HasToken = token.HasValue;
            Token = token ?? default;
        }
    }

    /// <summary>
    /// Something a crew member can use (vending machine, token socket, crate, map table). A player's
    /// "interact" request is routed to the host, which checks range and calls
    /// <see cref="HandleInteractOnHost"/>. In slice 0 the map table uses this with no behaviour.
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        [SerializeField] private string _interactionId;
        [SerializeField] private Transform _anchor;
        [Tooltip("Shown as \"[button] text\" when the local player is in range. Empty = nothing to do here, no prompt.")]
        [SerializeField] private string _promptText;
        [Tooltip("Where the prompt floats.")]
        [SerializeField] private Transform _promptPoint;

        public string InteractionId => _interactionId;
        /// <summary>What Interact would do here for someone with these hands; null or empty = nothing.</summary>
        public virtual string PromptFor(HandContent hands) => _promptText;
        public Vector3 PromptPosition => _promptPoint != null ? _promptPoint.position : AnchorPosition + Vector3.up * 1.6f;
        public Vector3 AnchorPosition => _anchor != null ? _anchor.position : transform.position;

        /// <summary>False while switched off, e.g. in a gondola that is out of order.</summary>
        public bool IsInRange(Vector3 position, float range)
        {
            if (!isActiveAndEnabled) return false;
            var offset = position - AnchorPosition;
            offset.y = 0f;
            return offset.sqrMagnitude <= range * range;
        }

        /// <summary>Runs on the host only, after range validation.</summary>
        public virtual void HandleInteractOnHost(ulong playerId)
        {
        }
    }
}
