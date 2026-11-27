using Kadenz.Core;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// A role zone on the crew room floor. The host checks positions against <see cref="Area"/>;
    /// every client shows the replicated state through <see cref="Show"/>.
    /// </summary>
    public sealed class RoleZone : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Role _role;
        [SerializeField] private HubTuning _tuning;
        [SerializeField] private Renderer _floor;
        [SerializeField] private Renderer[] _frame;
        [SerializeField] private TextMesh _label;
        [SerializeField] private Transform _anchor;

        private MaterialPropertyBlock _block;
        private string _shownText;

        public Role Role => _role;
        public Transform Anchor => _anchor;

        public ZoneArea Area => new ZoneArea(new Vec2(transform.position.x, transform.position.z), _tuning.ZoneSize);

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            Show(null, Color.clear, -1f);
        }

        /// <param name="occupantName">Null when the zone is free.</param>
        /// <param name="countdown">Seconds left before launch, or negative when no countdown runs.</param>
        public void Show(string occupantName, Color occupantColor, float countdown)
        {
            var occupied = occupantName != null;
            var roleColor = CrewPalette.ForRole(_role);

            SetColor(_floor, occupied ? Color.Lerp(occupantColor, Color.black, 0.25f) : CrewPalette.ZoneFree);
            foreach (var edge in _frame) SetColor(edge, occupied ? occupantColor : roleColor);

            var text = CrewPalette.LabelForRole(_role) + "\n" + (occupied ? occupantName : "free");
            if (countdown >= 0f) text += "\n" + Mathf.CeilToInt(countdown);
            if (text != _shownText)
            {
                _shownText = text;
                _label.text = text;
            }
            _label.color = occupied ? occupantColor : roleColor;
        }

        private void SetColor(Renderer target, Color color)
        {
            target.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            target.SetPropertyBlock(_block);
        }
    }
}
