using Unity.Netcode;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>
    /// Lives in the boot scene. Creates the persistent network manager once; coming back to the
    /// boot scene after a disconnect reuses the existing one.
    /// </summary>
    public sealed class Bootstrapper : MonoBehaviour
    {
        [SerializeField] private NetworkManager _networkManagerPrefab;

        private void Awake()
        {
            if (NetworkManager.Singleton == null) Instantiate(_networkManagerPrefab);
        }
    }
}
