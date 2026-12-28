using Kadenz.Core.Sequences;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>One place for a token in a gondola or a propeller. The host decides what is in it.</summary>
    public sealed class TokenSocket : Interactable
    {
        [Tooltip("Row of the loadout: a slot, or a propeller after the slots.")]
        [SerializeField] private int _slot;
        [SerializeField] private int _socket;
        [SerializeField] private TokenFace _face;
        [Tooltip("Hull that fills this place while the niche does not reach here.")]
        [SerializeField] private GameObject _closedHull;

        private char _token = TokenDefinition.Empty;

        public int Slot => _slot;
        public int Socket => _socket;
        public TokenFace Face => _face;
        public Vector3 TokenPosition => _face.transform.position;

        /// <summary>From the socket towards where the engineer stands (flat, length 1).</summary>
        public Vector3 Outward => Vector3.ProjectOnPlane(AnchorPosition - TokenPosition, Vector3.up).normalized;

        /// <summary>Carves this place out of the hull, or fills it up again.</summary>
        public void SetOpen(bool open)
        {
            gameObject.SetActive(open);
            _closedHull.SetActive(!open);
        }

        public void Show(char token, Color color)
        {
            _token = token;
            _face.Show(token, color);
        }

        public override string PromptFor(HandContent hands)
        {
            var filled = _token != TokenDefinition.Empty;
            if (hands.HasToken) return filled ? $"Swap {_token} for {hands.Token}" : $"Insert {hands.Token}";
            return !hands.IsFull && filled ? $"Take {_token}" : null;
        }
    }
}
