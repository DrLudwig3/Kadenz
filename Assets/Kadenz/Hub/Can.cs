using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// A drink can from the vending machine: a loose prop that can be picked up, dropped and drunk.
    /// While held, its look sits in the holder's hand on every instance (no network lag on the hand),
    /// and its collider is off.
    /// </summary>
    [RequireComponent(typeof(DashableProp))]
    public sealed class Can : MonoBehaviour
    {
        [SerializeField] private DashableProp _prop;
        [SerializeField] private Transform _visual;
        [SerializeField] private Collider _collider;
        [SerializeField] private CatchSparkle _sparkle;
        [Tooltip("Shown in the HUD while carried.")]
        [SerializeField] private string _displayName = "Can";

        private Transform _holdPoint;

        public DashableProp Prop => _prop;
        public string DisplayName => _displayName;
        public bool IsHeld => _holdPoint != null;

        /// <summary>Local player only: the can sparkles while pressing catch would catch it.</summary>
        public void ShowCatchable(bool catchable) => _sparkle.SetShown(catchable);

        private void OnEnable()
        {
            _sparkle.SetShown(false);
            var room = CrewRoom.Active;
            if (room != null) room.NotifyDispensed(transform.position);
        }

        /// <summary>Puts the can into a hand (<paramref name="holdPoint"/>), or back into the world (null).</summary>
        public void SetHeld(Transform holdPoint)
        {
            if (_holdPoint == holdPoint) return;
            _holdPoint = holdPoint;
            _collider.enabled = holdPoint == null;
            if (holdPoint == null)
            {
                _visual.localPosition = Vector3.zero;
                _visual.localRotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            if (_holdPoint != null) _visual.SetPositionAndRotation(_holdPoint.position, _holdPoint.rotation);
        }
    }
}
