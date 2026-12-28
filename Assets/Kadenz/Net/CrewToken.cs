using Kadenz.Content;
using Kadenz.Core.Sequences;
using Kadenz.Hub;
using Unity.Netcode;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>Makes a carriable item (<see cref="CrewCan"/>) a token: which one it is, set by the host.</summary>
    public sealed class CrewToken : NetworkBehaviour
    {
        [SerializeField] private TokenFace _face;
        [SerializeField] private AbilityLibrary _library;

        private readonly NetworkVariable<byte> _symbol = new NetworkVariable<byte>((byte)TokenDefinition.Empty);

        public char Symbol => (char)_symbol.Value;

        internal void HostSetSymbol(char symbol) => _symbol.Value = (byte)symbol;

        public override void OnNetworkSpawn()
        {
            _symbol.OnValueChanged += OnSymbolChanged;
            Refresh();
        }

        public override void OnNetworkDespawn() => _symbol.OnValueChanged -= OnSymbolChanged;

        private void OnSymbolChanged(byte previous, byte current) => Refresh();

        private void Refresh() => _face.Show(Symbol, _library.ColorOf(Symbol));
    }
}
