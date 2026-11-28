using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// A floating button hint ("[E] Pick up") in the world. Each game instance drives it for its own
    /// local player only, so other players never see it.
    /// </summary>
    public sealed class InteractionPrompt : MonoBehaviour
    {
        [SerializeField] private TextMesh _text;

        private void Awake() => gameObject.SetActive(false);

        public void Show(Vector3 worldPosition, string text)
        {
            transform.position = worldPosition;
            if (_text.text != text) _text.text = text;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
