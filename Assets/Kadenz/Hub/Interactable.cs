using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// Something a crew member can use (map table, later terminals and props). A player's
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
        public string PromptText => _promptText;
        public bool HasPrompt => !string.IsNullOrEmpty(_promptText);
        public Vector3 PromptPosition => _promptPoint != null ? _promptPoint.position : AnchorPosition + Vector3.up * 1.6f;
        public Vector3 AnchorPosition => _anchor != null ? _anchor.position : transform.position;

        public bool IsInRange(Vector3 position, float range)
        {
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
