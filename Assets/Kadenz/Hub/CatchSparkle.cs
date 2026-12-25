using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>
    /// Spinning, twinkling star in front of a flying can while the local player could catch it.
    /// The mesh is generated (no art assets); hidden while not shown.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class CatchSparkle : MonoBehaviour
    {
        // Long tip, notch, short tip, notch: four times around.
        private const int Corners = 16;

        [Tooltip("Tip radius (m) of the star.")]
        [SerializeField] private float _size = 0.55f;
        [Tooltip("How far (m) the star sits in front of the can, towards the camera.")]
        [SerializeField] private float _towardsCamera = 0.4f;
        [SerializeField] private float _spinDegrees = 200f;
        [Tooltip("Twinkles per second.")]
        [SerializeField] private float _twinkleFrequency = 6f;
        [Tooltip("Seconds of the 'bling' (oversized flash) when it appears.")]
        [SerializeField] private float _popTime = 0.12f;

        private Mesh _mesh;
        private float _shownFor;

        private void Awake()
        {
            _mesh = BuildStar();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void OnDestroy() => Destroy(_mesh);

        public void SetShown(bool shown)
        {
            if (gameObject.activeSelf == shown) return;
            _shownFor = 0f;
            transform.localScale = Vector3.zero;
            gameObject.SetActive(shown);
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            _shownFor += Time.deltaTime;
            var pop = 1f + Mathf.Clamp01(1f - _shownFor / _popTime);
            var twinkle = 1f + 0.25f * Mathf.Sin(_shownFor * _twinkleFrequency * 2f * Mathf.PI);
            var item = transform.parent.position;
            transform.SetPositionAndRotation(
                item + (cam.transform.position - item).normalized * _towardsCamera,
                cam.transform.rotation * Quaternion.Euler(0f, 0f, _shownFor * _spinDegrees));
            transform.localScale = Vector3.one * (_size * pop * twinkle);
        }

        private static Mesh BuildStar()
        {
            var vertices = new Vector3[Corners + 1];
            var colors = new Color[Corners + 1];
            var triangles = new int[Corners * 3];
            colors[0] = Color.white;
            for (var i = 0; i < Corners; i++)
            {
                var radius = i % 4 == 0 ? 1f : i % 4 == 2 ? 0.5f : 0.16f;
                var angle = i * 2f * Mathf.PI / Corners;
                vertices[i + 1] = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
                // Fades towards the tips.
                colors[i + 1] = i % 2 == 0 ? new Color(1f, 0.8f, 0.25f, 0.55f) : new Color(1f, 0.95f, 0.6f, 1f);
                // Clockwise from the camera's side.
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % Corners + 1;
            }
            var mesh = new Mesh { name = "CatchStar", vertices = vertices, colors = colors, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
