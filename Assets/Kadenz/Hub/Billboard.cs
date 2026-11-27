using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Keeps labels facing the active camera.</summary>
    public sealed class Billboard : MonoBehaviour
    {
        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }
}
