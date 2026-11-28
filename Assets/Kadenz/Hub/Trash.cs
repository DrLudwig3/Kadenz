using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// A crushed can left after drinking: a loose prop that shrinks away at the end of its short life.
    /// The host despawns it after <see cref="HubTuning.TrashLifetime"/>; every instance plays the shrink.
    /// </summary>
    public sealed class Trash : MonoBehaviour
    {
        [SerializeField] private HubTuning _tuning;
        [SerializeField] private Transform _visual;

        private float _age;

        private void OnEnable()
        {
            _age = 0f;
            _visual.localScale = Vector3.one;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            var shrinkStart = _tuning.TrashLifetime - _tuning.TrashShrinkTime;
            if (_age <= shrinkStart || _tuning.TrashShrinkTime <= 0f) return;
            var scale = Mathf.Clamp01(1f - (_age - shrinkStart) / _tuning.TrashShrinkTime);
            _visual.localScale = Vector3.one * scale;
        }
    }
}
