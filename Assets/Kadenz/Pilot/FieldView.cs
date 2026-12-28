using System.Collections.Generic;
using Kadenz.Core;
using Kadenz.Core.Pilot;
using UnityEngine;

namespace Kadenz.Pilot
{
    /// <summary>Shows the simulation: ship, enemies, shots, blasts. Placeholder shapes, reused between frames.</summary>
    public sealed class FieldView : MonoBehaviour
    {
        private const float BlastTime = 0.3f;
        private const float MaxBankDegrees = 25f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color s_shotColor = new Color(1f, 0.85f, 0.35f);
        private static readonly Color s_shellColor = new Color(1f, 0.5f, 0.15f);
        private static readonly Color s_enemyShotColor = new Color(1f, 0.25f, 0.5f);

        [SerializeField] private Transform _ship;
        [SerializeField] private GameObject _shipLook;
        [SerializeField] private GameObject _shield;
        [Tooltip("One template per EnemyKind, in enum order.")]
        [SerializeField] private GameObject[] _enemyTemplates;
        [SerializeField] private GameObject _shotTemplate;
        [SerializeField] private GameObject _blastTemplate;
        [SerializeField] private GameObject _cargoTemplate;

        private readonly List<Pool> _enemies = new List<Pool>();
        private readonly List<(Blast blast, float left)> _activeBlasts = new List<(Blast, float)>();
        private Pool _shots;
        private Pool _blasts;
        private Pool _cargo;

        /// <summary>Copies of a template; the first n are shown. A hit tints the first renderer of a copy.</summary>
        private sealed class Pool
        {
            private readonly GameObject _template;
            private readonly List<(Transform root, Renderer body)> _items = new List<(Transform, Renderer)>();
            private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
            private int _used;

            public Pool(GameObject template) => _template = template;

            public void Begin() => _used = 0;

            public Transform Next(Vec2 position, float size, Color? color)
            {
                if (_used == _items.Count)
                {
                    var copy = Instantiate(_template, _template.transform.parent);
                    _items.Add((copy.transform, copy.GetComponentInChildren<Renderer>(true)));
                }
                var (root, body) = _items[_used++];
                root.gameObject.SetActive(true);
                root.localPosition = new Vector3(position.X, 0f, position.Z);
                root.localScale = Vector3.one * size;
                if (color.HasValue) _properties.SetColor(BaseColorId, color.Value);
                body.SetPropertyBlock(color.HasValue ? _properties : null);
                return root;
            }

            public void End()
            {
                for (var i = _used; i < _items.Count; i++) _items[i].root.gameObject.SetActive(false);
            }
        }

        private void Awake()
        {
            foreach (var template in _enemyTemplates) _enemies.Add(new Pool(template));
            _shots = new Pool(_shotTemplate);
            _blasts = new Pool(_blastTemplate);
            _cargo = new Pool(_cargoTemplate);
        }

        public void AddBlasts(IReadOnlyList<Blast> blasts)
        {
            foreach (var blast in blasts) _activeBlasts.Add((blast, BlastTime));
        }

        public void Show(PilotSim sim, PilotConfig config)
        {
            _ship.localPosition = new Vector3(sim.ShipPosition.X, 0f, sim.ShipPosition.Z);
            // Leans into turns; the ship itself always faces forward.
            _ship.localRotation = Quaternion.Euler(0f, 0f, -MaxBankDegrees * sim.ShipVelocity.X / config.ShipSpeed);
            var blinking = sim.IsInvulnerable && Mathf.Repeat(Time.time, 0.16f) < 0.07f;
            _shipLook.SetActive(sim.Outcome != MissionOutcome.ShipLost && !blinking);
            _shield.SetActive(sim.ShieldTime > 0f);

            foreach (var pool in _enemies) pool.Begin();
            foreach (var enemy in sim.Enemies)
                _enemies[(int)enemy.Config.Kind].Next(enemy.Position, enemy.Config.Radius * 2f, enemy.HitFlash > 0f ? Color.white : (Color?)null);
            foreach (var pool in _enemies) pool.End();

            _cargo.Begin();
            foreach (var crate in sim.Cargo) _cargo.Next(crate, config.Cargo.Radius * 2f, null);
            _cargo.End();

            _shots.Begin();
            foreach (var shot in sim.Shots) PlaceShot(shot, shot.BlastRadius > 0f ? s_shellColor : s_shotColor, 2.2f);
            foreach (var shot in sim.EnemyShots) PlaceShot(shot, s_enemyShotColor, 1f);
            _shots.End();

            _blasts.Begin();
            for (var i = _activeBlasts.Count - 1; i >= 0; i--)
            {
                var (blast, left) = _activeBlasts[i];
                left -= Time.deltaTime;
                if (left <= 0f)
                {
                    _activeBlasts.RemoveAt(i);
                    continue;
                }
                _activeBlasts[i] = (blast, left);
                var life = left / BlastTime;
                _blasts.Next(blast.Position, blast.Radius * 2f * Mathf.Lerp(1f, 0.3f, life), new Color(1f, 0.7f, 0.3f, 0.7f * life));
            }
            _blasts.End();
        }

        private void PlaceShot(Shot shot, Color color, float stretch)
        {
            var item = _shots.Next(shot.Position, shot.Radius * 2f, color);
            var direction = new Vector3(shot.Velocity.X, 0f, shot.Velocity.Z);
            if (direction.sqrMagnitude > 0.001f) item.localRotation = Quaternion.LookRotation(direction);
            item.localScale = new Vector3(shot.Radius * 2f, shot.Radius * 2f, shot.Radius * 2f * stretch);
        }
    }
}
