using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Placeholder look of a crew member: colour, name tag, dash trail, stagger wobble, cooldown bar.</summary>
    public sealed class PlayerVisuals : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private GameObject _visualRoot;
        [SerializeField] private Transform _wobbleRoot;
        [SerializeField] private Renderer _body;
        [SerializeField] private TextMesh _nameTag;
        [SerializeField] private TrailRenderer _trail;
        [SerializeField] private GameObject _cooldownRoot;
        [SerializeField] private Transform _cooldownFill;
        [SerializeField] private Renderer _cooldownFillRenderer;

        [Header("Look (cosmetic only)")]
        [SerializeField] private float _wobbleDegrees = 20f;
        [SerializeField] private float _wobbleFrequency = 25f;
        [SerializeField] private Color _cooldownCharging = new Color(0.6f, 0.6f, 0.6f);
        [SerializeField] private Color _cooldownReady = new Color(1f, 1f, 1f);

        private MaterialPropertyBlock _block;
        private bool _staggered;
        private float _lastReadiness = -1f;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _trail.emitting = false;
            _cooldownRoot.SetActive(false);
        }

        public void SetIdentity(string displayName, Color color)
        {
            _body.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _body.SetPropertyBlock(_block);
            _nameTag.text = displayName;
            _nameTag.color = color;
            _trail.startColor = color;
            _trail.endColor = new Color(color.r, color.g, color.b, 0f);
        }

        public void SetHidden(bool hidden)
        {
            if (_visualRoot.activeSelf == hidden) _visualRoot.SetActive(!hidden);
            if (hidden) _trail.Clear();
        }

        public void SetDashing(bool dashing) => _trail.emitting = dashing;

        public void SetStaggered(bool staggered) => _staggered = staggered;

        /// <summary>Shows the dash cooldown above the head; only for the local player.</summary>
        public void SetCooldown(float readiness, bool visible)
        {
            if (_cooldownRoot.activeSelf != visible) _cooldownRoot.SetActive(visible);
            if (!visible || Mathf.Approximately(readiness, _lastReadiness)) return;
            _lastReadiness = readiness;
            var scale = _cooldownFill.localScale;
            scale.x = Mathf.Clamp01(readiness);
            _cooldownFill.localScale = scale;
            _cooldownFillRenderer.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, readiness >= 1f ? _cooldownReady : _cooldownCharging);
            _cooldownFillRenderer.SetPropertyBlock(_block);
        }

        private void Update()
        {
            if (_staggered)
            {
                var t = Time.time * _wobbleFrequency;
                _wobbleRoot.localRotation = Quaternion.Euler(Mathf.Sin(t) * _wobbleDegrees, 0f, Mathf.Cos(t * 0.8f) * _wobbleDegrees);
            }
            else if (_wobbleRoot.localRotation != Quaternion.identity)
            {
                _wobbleRoot.localRotation = Quaternion.identity;
            }
        }
    }
}
