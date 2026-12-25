using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Placeholder look of a crew member: colour, name tag, dash trail, stagger lean, dash-ready dot.</summary>
    public sealed class PlayerVisuals : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private GameObject _visualRoot;
        [SerializeField] private Transform _wobbleRoot;
        [SerializeField] private Renderer _body;
        [SerializeField] private TextMesh _nameTag;
        [SerializeField] private TrailRenderer _trail;
        [SerializeField] private GameObject _dashReadyDot;
        [SerializeField] private Flyout _catchFlyout;
        [Tooltip("Where a carried item sits (leans with the body).")]
        [SerializeField] private Transform _holdPoint;

        [Header("Stagger look (cosmetic only)")]
        [Tooltip("How far the body leans into the knockback direction.")]
        [SerializeField] private float _leanDegrees = 32f;
        [Tooltip("Time to reach the full lean.")]
        [SerializeField] private float _leanInTime = 0.07f;
        [Tooltip("Time the full lean is held before the body springs back.")]
        [SerializeField] private float _leanHoldTime = 0.18f;
        [Tooltip("Wiggles per second while springing back.")]
        [SerializeField] private float _wiggleFrequency = 3.5f;
        [Tooltip("How quickly the wiggle dies out (1/s).")]
        [SerializeField] private float _wiggleDamping = 5.5f;
        [SerializeField] private float _wiggleDuration = 0.8f;

        public Transform HoldPoint => _holdPoint;

        private MaterialPropertyBlock _block;
        private bool _staggered;
        private bool _leaning;
        private float _leanTime;
        private Vector3 _leanAxis;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _trail.emitting = false;
            _dashReadyDot.SetActive(false);
            _catchFlyout.Init();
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

        public bool IsCatchFlyoutPlaying => _catchFlyout.IsPlaying;

        /// <summary>"Catch!" rising over the player after a successful catch.</summary>
        public void PlayCatchFlyout() => _catchFlyout.Play();

        public void SetDashing(bool dashing) => _trail.emitting = dashing;

        /// <summary>Scales the whole look (body, name tag, dot), e.g. shrinking away while falling out.</summary>
        public void SetBodyScale(float scale)
        {
            var target = Vector3.one * Mathf.Max(scale, 0f);
            if (_visualRoot.transform.localScale != target) _visualRoot.transform.localScale = target;
        }

        /// <summary>Starts the lean when a stagger begins; <paramref name="knockbackDirection"/> is in world space.</summary>
        public void SetStaggered(bool staggered, Vector3 knockbackDirection)
        {
            if (staggered && !_staggered)
            {
                knockbackDirection.y = 0f;
                if (knockbackDirection.sqrMagnitude < 0.0001f) knockbackDirection = -transform.forward;
                // Rotating "up" about this axis tips the top of the body towards the knockback direction.
                _leanAxis = Vector3.Cross(Vector3.up, knockbackDirection.normalized);
                _leanTime = 0f;
                _leaning = true;
            }
            _staggered = staggered;
        }

        /// <summary>Dot over the head while a dash is available; only for the local player.</summary>
        public void SetDashReady(bool ready)
        {
            if (_dashReadyDot.activeSelf != ready) _dashReadyDot.SetActive(ready);
        }

        private void Update()
        {
            if (!_leaning) return;

            _leanTime += Time.deltaTime;
            var angle = LeanAngle(_leanTime);
            if (angle == null)
            {
                _leaning = false;
                _wobbleRoot.localRotation = Quaternion.identity;
                return;
            }
            // The lean is in world space so it does not follow the body's facing.
            _wobbleRoot.rotation = Quaternion.AngleAxis(angle.Value, _leanAxis) * transform.rotation;
        }

        /// <summary>Lean in, hold, then a damped wiggle back to upright; null once finished.</summary>
        private float? LeanAngle(float t)
        {
            if (t < _leanInTime) return _leanDegrees * Mathf.SmoothStep(0f, 1f, t / _leanInTime);
            t -= _leanInTime;
            if (t < _leanHoldTime) return _leanDegrees;
            t -= _leanHoldTime;
            if (t > _wiggleDuration) return null;
            return _leanDegrees * Mathf.Exp(-_wiggleDamping * t) * Mathf.Cos(2f * Mathf.PI * _wiggleFrequency * t);
        }
    }
}
