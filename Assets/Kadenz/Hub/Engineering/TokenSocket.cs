using Kadenz.Core.Sequences;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>One place for a token in a slot's rack. The host decides what is in it.</summary>
    public sealed class TokenSocket : Interactable
    {
        [SerializeField] private int _slot;
        [SerializeField] private int _socket;
        [SerializeField] private TokenFace _face;

        private char _token = TokenDefinition.Empty;

        public int Slot => _slot;
        public int Socket => _socket;
        public TokenFace Face => _face;
        public Vector3 TokenPosition => _face.transform.position;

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
