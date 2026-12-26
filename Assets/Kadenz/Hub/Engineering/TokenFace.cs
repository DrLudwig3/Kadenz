using Kadenz.Core.Sequences;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Placeholder look of a token: a coloured block with its letter. Used for loose tokens, sockets and crates.</summary>
    public sealed class TokenFace : MonoBehaviour
    {
        private const float FlashTime = 0.35f;
        private const float FlashScale = 1.35f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private GameObject _root;
        [SerializeField] private Renderer _block;
        [SerializeField] private TextMesh _letter;

        private MaterialPropertyBlock _properties;
        private Color _color;
        private Color _flashColor;
        private float _flashLeft;
        private char _symbol = TokenDefinition.Empty;

        public void Show(char symbol, Color color)
        {
            _symbol = symbol;
            _color = color;
            var shown = symbol != TokenDefinition.Empty;
            _root.SetActive(shown);
            if (!shown) return;
            _letter.text = symbol.ToString();
            Tint(color);
        }

        /// <summary>Lights up and pops for a moment: this token just fired.</summary>
        public void Flash(Color color)
        {
            if (_symbol == TokenDefinition.Empty) return;
            _flashColor = color;
            _flashLeft = FlashTime;
        }

        private void Update()
        {
            if (_flashLeft <= 0f) return;
            _flashLeft -= Time.deltaTime;
            var strength = Mathf.Clamp01(_flashLeft / FlashTime);
            _root.transform.localScale = Vector3.one * Mathf.Lerp(1f, FlashScale, strength);
            Tint(Color.Lerp(_color, _flashColor, strength));
        }

        private void Tint(Color color)
        {
            _properties ??= new MaterialPropertyBlock();
            _properties.SetColor(BaseColorId, color);
            _block.SetPropertyBlock(_properties);
        }
    }
}
