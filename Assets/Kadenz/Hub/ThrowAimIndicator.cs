using Kadenz.Core;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// Local-player aid while the throw button is held: dots along the predicted flight of the carried item and
    /// a marker where it comes down (on the floor, or where it would hit a wall first). Also shows a short
    /// disc at the feet while a catch is open. Only the owner drives it, so other players never see it.
    /// </summary>
    public sealed class ThrowAimIndicator : MonoBehaviour
    {
        [SerializeField] private Transform[] _dots;
        [SerializeField] private Transform _target;
        [SerializeField] private Transform _catchDisc;
        [Tooltip("What stops the predicted flight (walls, furniture). Players and small props are left out.")]
        [SerializeField] private LayerMask _blockers = ~0;

        private float _catchDiscUntil = float.NegativeInfinity;

        private void Awake()
        {
            HideArc();
            if (_catchDisc != null) _catchDisc.gameObject.SetActive(false);
        }

        /// <summary>Shows the flight from <paramref name="start"/> at <paramref name="velocity"/>, landing at <paramref name="floorY"/>.</summary>
        public void ShowArc(Vector3 start, Vector3 velocity, float gravity, float damping, float floorY)
        {
            var landing = ThrowArc.LandingTime(velocity.y, Mathf.Max(0f, start.y - floorY), gravity, damping);
            var end = PointAt(start, velocity, gravity, damping, landing);
            var previous = start;
            var blocked = false;
            var segments = _dots.Length + 1;
            for (var i = 0; i < _dots.Length; i++)
            {
                var point = PointAt(start, velocity, gravity, damping, landing * (i + 1) / segments);
                if (!blocked && Physics.Linecast(previous, point, out var hit, _blockers, QueryTriggerInteraction.Ignore))
                {
                    blocked = true;
                    end = hit.point + hit.normal * 0.05f;
                }
                _dots[i].gameObject.SetActive(!blocked);
                if (!blocked) _dots[i].position = point;
                previous = point;
            }
            if (!blocked && Physics.Linecast(previous, end, out var last, _blockers, QueryTriggerInteraction.Ignore))
                end = last.point + last.normal * 0.05f;

            _target.gameObject.SetActive(true);
            _target.position = new Vector3(end.x, floorY + 0.02f, end.z);
        }

        public void HideArc()
        {
            foreach (var dot in _dots) dot.gameObject.SetActive(false);
            if (_target != null) _target.gameObject.SetActive(false);
        }

        /// <summary>Shows the catch disc at the feet for <paramref name="duration"/> s.</summary>
        public void FlashCatch(float duration)
        {
            if (_catchDisc == null) return;
            _catchDiscUntil = Time.time + duration;
            _catchDisc.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_catchDisc != null && _catchDisc.gameObject.activeSelf && Time.time >= _catchDiscUntil)
                _catchDisc.gameObject.SetActive(false);
        }

        private static Vector3 PointAt(Vector3 start, Vector3 velocity, float gravity, float damping, float time)
        {
            var flat = new Vector3(velocity.x, 0f, velocity.z);
            var speed = flat.magnitude;
            var along = speed > 0.0001f ? flat / speed : Vector3.zero;
            return start + along * ThrowArc.Displacement(speed, 0f, damping, time)
                         + Vector3.up * ThrowArc.Displacement(velocity.y, -gravity, damping, time);
        }
    }
}
