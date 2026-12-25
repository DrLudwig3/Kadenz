using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Short text that rises and fades out, e.g. "Catch!" over a player. Hidden while not playing.</summary>
    public sealed class Flyout : MonoBehaviour
    {
        [SerializeField] private TextMesh _text;
        [SerializeField] private float _duration = 1f;
        [Tooltip("How far (m) the text rises while it plays.")]
        [SerializeField] private float _rise = 0.7f;

        private Vector3 _start;
        private float _elapsed;

        public bool IsPlaying => gameObject.activeSelf;

        /// <summary>Remembers the start position and hides the text; called once by the owner of the flyout.</summary>
        public void Init()
        {
            _start = transform.localPosition;
            gameObject.SetActive(false);
        }

        public void Play()
        {
            _elapsed = 0f;
            Apply();
            gameObject.SetActive(true);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= _duration) gameObject.SetActive(false);
            else Apply();
        }

        private void Apply()
        {
            var t = _elapsed / _duration;
            transform.localPosition = _start + Vector3.up * (_rise * (1f - (1f - t) * (1f - t)));
            var color = _text.color;
            // Fully readable for the first half, then fading.
            color.a = Mathf.Clamp01(2f * (1f - t));
            _text.color = color;
        }
    }
}
