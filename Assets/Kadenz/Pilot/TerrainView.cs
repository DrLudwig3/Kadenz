using System.Collections.Generic;
using Kadenz.Core.Pilot;
using UnityEngine;

namespace Kadenz.Pilot
{
    /// <summary>
    /// The ground far below ship and bridges. Rows are built from the mission's seed and move towards the
    /// camera with the distance flown, so pilot and engineers see the same ground.
    /// </summary>
    public sealed class TerrainView : MonoBehaviour
    {
        private const int RowCount = 16;
        private const float NearestZ = -30f;
        private const float HalfWidth = 42f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Mesh _box;
        [SerializeField] private Mesh _ball;
        [SerializeField] private Material _material;

        private readonly Transform[] _rows = new Transform[RowCount];
        private readonly int[] _rowNumbers = new int[RowCount];
        private readonly MeshFilter[,] _items = new MeshFilter[RowCount, TerrainRow.FeatureCount];
        private readonly List<TerrainFeature> _features = new List<TerrainFeature>();
        private MaterialPropertyBlock _properties;
        private int _seed;

        private void Awake()
        {
            _properties = new MaterialPropertyBlock();
            for (var i = 0; i < RowCount; i++)
            {
                _rows[i] = new GameObject($"Row_{i}").transform;
                _rows[i].SetParent(transform, false);
                _rowNumbers[i] = int.MinValue;
                for (var j = 0; j < TerrainRow.FeatureCount; j++)
                {
                    var item = new GameObject("Feature", typeof(MeshFilter), typeof(MeshRenderer)) { layer = gameObject.layer };
                    item.transform.SetParent(_rows[i], false);
                    item.GetComponent<MeshRenderer>().sharedMaterial = _material;
                    _items[i, j] = item.GetComponent<MeshFilter>();
                }
            }
        }

        public void Show(int seed, float distance)
        {
            if (seed != _seed)
            {
                _seed = seed;
                for (var i = 0; i < RowCount; i++) _rowNumbers[i] = int.MinValue;
            }
            var first = Mathf.FloorToInt((distance + NearestZ) / TerrainRow.Length);
            for (var number = first; number < first + RowCount; number++)
            {
                var index = (number % RowCount + RowCount) % RowCount;
                if (_rowNumbers[index] != number) Build(index, number);
                _rows[index].localPosition = new Vector3(0f, 0f, number * TerrainRow.Length - distance);
            }
        }

        private void Build(int index, int number)
        {
            _rowNumbers[index] = number;
            TerrainRow.Generate(_seed, number, HalfWidth, _features);
            for (var i = 0; i < _features.Count; i++) Place(_items[index, i], _features[i], i + 2 * (index % 4));
        }

        private void Place(MeshFilter item, TerrainFeature feature, int layer)
        {
            var size = feature.Size;
            Vector3 scale;
            Color color;
            switch (feature.Kind)
            {
                case TerrainFeatureKind.Field:
                    // Tiny height steps, also between neighbouring rows, keep overlapping fields from flickering.
                    scale = new Vector3(13f * size, 0.06f + 0.05f * layer, 7f * size);
                    color = Color.Lerp(new Color(0.52f, 0.50f, 0.26f), new Color(0.34f, 0.46f, 0.24f), feature.Shade);
                    break;
                case TerrainFeatureKind.Tree:
                    scale = new Vector3(1.7f, 2.2f, 1.7f) * size;
                    color = Color.Lerp(new Color(0.18f, 0.32f, 0.16f), new Color(0.30f, 0.40f, 0.18f), feature.Shade);
                    break;
                case TerrainFeatureKind.House:
                    scale = new Vector3(2.2f, 1.6f, 1.6f) * size;
                    color = Color.Lerp(new Color(0.55f, 0.30f, 0.22f), new Color(0.62f, 0.50f, 0.36f), feature.Shade);
                    break;
                default:
                    scale = new Vector3(1.8f, 0.9f, 1.4f) * size;
                    color = Color.Lerp(new Color(0.40f, 0.40f, 0.40f), new Color(0.52f, 0.50f, 0.46f), feature.Shade);
                    break;
            }
            var round = feature.Kind == TerrainFeatureKind.Tree || feature.Kind == TerrainFeatureKind.Rock;
            item.sharedMesh = round ? _ball : _box;
            item.transform.localPosition = new Vector3(feature.X, feature.Kind == TerrainFeatureKind.Field ? 0f : scale.y * 0.4f, feature.Z);
            item.transform.localRotation = Quaternion.Euler(0f, feature.Kind == TerrainFeatureKind.House ? feature.Shade * 90f : 0f, 0f);
            item.transform.localScale = scale;
            _properties.SetColor(BaseColorId, color);
            item.GetComponent<MeshRenderer>().SetPropertyBlock(_properties);
        }
    }
}
