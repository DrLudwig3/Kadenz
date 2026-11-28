using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// A drink can from the vending machine. For now it is a loose prop (dashed into, pushed around);
    /// picking up, drinking and throwing will hang off this component later.
    /// While it exists it is part of the room's prop list on every instance.
    /// </summary>
    [RequireComponent(typeof(DashableProp))]
    public sealed class Can : MonoBehaviour
    {
        [SerializeField] private DashableProp _prop;

        public DashableProp Prop => _prop;

        private CrewRoom _room;

        private void OnEnable()
        {
            _room = CrewRoom.Active;
            if (_room == null) return;
            _room.RegisterProp(_prop);
            _room.NotifyDispensed(transform.position);
        }

        private void OnDisable()
        {
            if (_room != null) _room.UnregisterProp(_prop);
            _room = null;
        }
    }
}
