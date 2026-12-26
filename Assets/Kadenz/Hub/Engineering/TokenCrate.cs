using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Endless supply of one token; takes back any token.</summary>
    public sealed class TokenCrate : Interactable
    {
        [SerializeField] private char _token;
        [SerializeField] private TokenFace _face;
        [SerializeField] private Content.AbilityLibrary _library;

        public char Token => _token;

        private void Start() => _face.Show(_token, _library.ColorOf(_token));

        public override string PromptFor(HandContent hands) =>
            hands.HasToken ? $"Put {hands.Token} back" : hands.IsFull ? null : $"Take {_token}";
    }
}
