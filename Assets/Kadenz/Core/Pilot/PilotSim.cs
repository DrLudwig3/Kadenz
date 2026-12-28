using System;
using System.Collections.Generic;
using Kadenz.Core.Sequences;

namespace Kadenz.Core.Pilot
{
    public struct PilotInput
    {
        public Vec2 Move;
        public bool Primary;
        public bool Secondary;
        public bool Special;
    }

    public enum MissionOutcome : byte
    {
        Flying = 0,
        Arrived = 1,
        ShipLost = 2,
    }

    public struct Shot
    {
        public Vec2 Position;
        public Vec2 Velocity;
        public float Radius;
        public float Damage;
        public float BlastRadius;
        /// <summary>Which ability fired it; -1 for enemy shots.</summary>
        public int Ability;
    }

    public struct Enemy
    {
        public EnemyConfig Config;
        public Vec2 Position;
        public float Health;
        public float FireTimer;
        /// <summary>Counts down after a hit, for a flash.</summary>
        public float HitFlash;
        /// <summary>Shooters: how far up the field it stops.</summary>
        public float HoldZ;
    }

    /// <summary>A slot went off. Bit i of <see cref="FizzledMask"/>: match i could not be paid with energy.</summary>
    public readonly struct SlotFired
    {
        public readonly int Slot;
        public readonly string Tokens;
        public readonly uint FizzledMask;

        public SlotFired(int slot, string tokens, uint fizzledMask)
        {
            Slot = slot;
            Tokens = tokens;
            FizzledMask = fizzledMask;
        }
    }

    public readonly struct ShipHit
    {
        public readonly int Damage;
        public readonly bool Absorbed;

        public ShipHit(int damage, bool absorbed)
        {
            Damage = damage;
            Absorbed = absorbed;
        }
    }

    public readonly struct Blast
    {
        public readonly Vec2 Position;
        public readonly float Radius;

        public Blast(Vec2 position, float radius)
        {
            Position = position;
            Radius = radius;
        }
    }

    /// <summary>
    /// The pilot's field: ship, shots, enemies, energy and triggers. Runs on the pilot's machine only; the
    /// loadout comes in from outside, and what happened in a tick is in the event lists afterwards.
    /// </summary>
    public sealed class PilotSim
    {
        private const float HitFlashTime = 0.1f;

        private readonly PilotConfig _config;
        private readonly SequenceLibrary _library;
        private readonly List<Activation> _matches = new List<Activation>();
        private readonly List<float> _strengths = new List<float>();
        private readonly string[] _tokens = new string[Loadout.MaxSlots];
        private readonly TriggerKind[] _triggers = new TriggerKind[Loadout.MaxSlots];
        private readonly float[] _cooldowns = new float[Loadout.MaxSlots];
        private readonly float[] _cooldownLengths = new float[Loadout.MaxSlots];
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly List<Shot> _enemyShots = new List<Shot>();
        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly List<SlotFired> _fired = new List<SlotFired>();
        private readonly List<ShipHit> _hits = new List<ShipHit>();
        private readonly List<Blast> _blasts = new List<Blast>();
        private readonly List<Vec2> _cargo = new List<Vec2>();
        private readonly string[] _propellerTokens = new string[Loadout.Propellers];
        private readonly PropellerBonus[] _propellers = new PropellerBonus[Loadout.Propellers];

        private Rng _random;
        // Its own sequence, so cargo does not change the waves of a seed.
        private Rng _cargoRandom;
        private float _cargoTimer;
        private float _propellerShield;
        private float _propellerEnergy;
        private Vec2 _shipVelocity;
        private float _invulnerable;
        private float _spawnTimer;
        private float _damageSinceTrigger;
        private bool _enemyDestroyedPending;
        private bool _damageDealtPending;

        public PilotSim(PilotConfig config, SequenceLibrary library, int seed)
        {
            _config = config;
            _library = library;
            _random = new Rng(seed);
            _spawnTimer = config.FirstSpawnAfter;
            _cargoRandom = new Rng(unchecked(seed * 31 + 17));
            _cargoTimer = config.Cargo.FirstAfter;
            Hull = config.Hull;
            Energy = config.StartEnergy;
            ShipPosition = new Vec2(0f, -config.FieldHalfDepth * 0.6f);
            for (var slot = 0; slot < Loadout.MaxSlots; slot++)
            {
                // A slot that is out of order has no tokens: it never fires.
                if (slot < config.StartLoadout.Length) SetSlot(slot, config.StartLoadout[slot].Trigger, config.StartLoadout[slot].Tokens);
                else SetSlot(slot, default, "");
            }
            for (var i = 0; i < Loadout.Propellers; i++)
                SetPropeller(i, i < config.StartPropellers.Length ? config.StartPropellers[i].Tokens : "");
        }

        public Vec2 ShipPosition { get; private set; }
        public Vec2 ShipVelocity => _shipVelocity;
        public int Hull { get; private set; }
        public int Energy { get; private set; }
        public float ShieldTime { get; private set; }
        public bool IsInvulnerable => _invulnerable > 0f;
        public float Elapsed { get; private set; }
        public float ScrollDistance => Elapsed * _config.ScrollSpeed;
        public int Kills { get; private set; }
        public MissionOutcome Outcome { get; private set; }

        public IReadOnlyList<Shot> Shots => _shots;
        public IReadOnlyList<Shot> EnemyShots => _enemyShots;
        public IReadOnlyList<Enemy> Enemies => _enemies;
        /// <summary>Where the crates are that can be caught.</summary>
        public IReadOnlyList<Vec2> Cargo => _cargo;

        // What happened in the last tick.
        public IReadOnlyList<SlotFired> Fired => _fired;
        public IReadOnlyList<ShipHit> Hits => _hits;
        public IReadOnlyList<Blast> Blasts => _blasts;
        public int CargoCaught { get; private set; }

        // Debug switches.
        public bool EndlessEnergy { get; set; }
        public bool Invincible { get; set; }

        /// <summary>1 right after firing, 0 when the slot is ready.</summary>
        public float CooldownFraction(int slot) =>
            _cooldownLengths[slot] > 0f ? Math.Max(0f, _cooldowns[slot]) / _cooldownLengths[slot] : 0f;

        public string TokensOf(int slot) => _tokens[slot];
        public TriggerKind TriggerOf(int slot) => _triggers[slot];

        /// <summary>Takes effect with the slot's next activation. A running cooldown is not shortened.</summary>
        public void SetSlot(int slot, TriggerKind trigger, string tokens)
        {
            _triggers[slot] = trigger;
            _tokens[slot] = tokens;
        }

        /// <summary>Takes effect at once.</summary>
        public void SetPropeller(int index, string tokens)
        {
            if (_propellerTokens[index] == tokens) return;
            _propellerTokens[index] = tokens;
            _propellers[index] = PropellerBonus.Of(_config.Propellers, _library, tokens);
        }

        internal void AddCargo(Vec2 position) => _cargo.Add(position);

        internal void AddEnemy(EnemyConfig config, Vec2 position) => _enemies.Add(new Enemy
        {
            Config = config,
            Position = position,
            Health = config.Health,
            FireTimer = config.FireInterval,
            HoldZ = position.Z - config.Speed,
        });

        internal void AddEnemyShot(Vec2 position, Vec2 velocity, int damage) => _enemyShots.Add(new Shot
        {
            Position = position, Velocity = velocity, Damage = damage, Radius = _config.EnemyShotRadius, Ability = -1,
        });

        public void Tick(float deltaTime, PilotInput input)
        {
            _fired.Clear();
            _hits.Clear();
            _blasts.Clear();
            CargoCaught = 0;
            if (Outcome != MissionOutcome.Flying) return;

            Elapsed += deltaTime;
            _invulnerable -= deltaTime;
            ShieldTime = Math.Max(0f, ShieldTime - deltaTime);
            RunPropellers(deltaTime);
            MoveShip(deltaTime, input.Move);
            MoveCargo(deltaTime);
            UpdateTriggers(deltaTime, input);
            MoveShots(deltaTime);
            MoveEnemies(deltaTime);
            MoveEnemyShots(deltaTime);
            SpawnEnemies(deltaTime);

            if (Hull <= 0) Outcome = MissionOutcome.ShipLost;
            else if (Elapsed >= _config.MissionSeconds) Outcome = MissionOutcome.Arrived;
        }

        private void RunPropellers(float deltaTime)
        {
            float shields = 0f, energy = 0f;
            foreach (var propeller in _propellers)
            {
                shields += propeller.ShieldsPerSecond;
                energy += propeller.EnergyPerSecond;
            }
            _propellerShield += shields * deltaTime;
            if (_propellerShield >= 1f)
            {
                _propellerShield -= 1f;
                ShieldTime = Math.Max(ShieldTime, _config.Propellers.ShieldDuration);
            }
            _propellerEnergy += energy * deltaTime;
            if (_propellerEnergy < 1f) return;
            _propellerEnergy -= 1f;
            Energy = Math.Min(_config.MaxEnergy, Energy + 1);
        }

        private void MoveCargo(float deltaTime)
        {
            var cargo = _config.Cargo;
            if (cargo.Interval > 0f)
            {
                _cargoTimer -= deltaTime;
                if (_cargoTimer <= 0f)
                {
                    _cargoTimer += cargo.Interval;
                    var width = _config.FieldHalfWidth - cargo.Radius;
                    AddCargo(new Vec2(_cargoRandom.Range(-width, width), _config.FieldHalfDepth + _config.SpawnMargin));
                }
            }
            for (var i = _cargo.Count - 1; i >= 0; i--)
            {
                _cargo[i] += new Vec2(0f, -cargo.Speed * deltaTime);
                var caught = (_cargo[i] - ShipPosition).Length <= cargo.Radius + _config.ShipRadius;
                if (caught) CargoCaught++;
                if (caught || _cargo[i].Z < -_config.FieldHalfDepth - _config.SpawnMargin) _cargo.RemoveAt(i);
            }
        }

        private void MoveShip(float deltaTime, Vec2 move)
        {
            var speed = _config.ShipSpeed;
            foreach (var propeller in _propellers) speed += _config.ShipSpeed * propeller.Speed;
            if (move.Length > 1f) move = move.Normalized;
            var change = move * speed - _shipVelocity;
            var step = _config.ShipAcceleration * deltaTime;
            _shipVelocity += change.Length > step ? change.Normalized * step : change;
            var next = ShipPosition + _shipVelocity * deltaTime;
            ShipPosition = new Vec2(
                Clamp(next.X, _config.FieldHalfWidth - _config.ShipRadius),
                Clamp(next.Z, _config.FieldHalfDepth - _config.ShipRadius));
        }

        private static float Clamp(float value, float limit) => Math.Max(-limit, Math.Min(limit, value));

        // ---------- triggers and abilities ----------

        private void UpdateTriggers(float deltaTime, PilotInput input)
        {
            for (var slot = 0; slot < Loadout.MaxSlots; slot++)
            {
                _cooldowns[slot] -= deltaTime;
                if (_cooldowns[slot] > 0f || !IsSetOff(_triggers[slot], input)) continue;
                Fire(slot);
            }
            // Events are not saved up: whatever happened during a cooldown is lost. Together with the
            // cooldown this keeps a passive slot from feeding itself without limit.
            _enemyDestroyedPending = false;
            _damageDealtPending = false;
        }

        private bool IsSetOff(TriggerKind trigger, PilotInput input)
        {
            switch (trigger)
            {
                case TriggerKind.Primary: return input.Primary;
                case TriggerKind.Secondary: return input.Secondary;
                case TriggerKind.Special: return input.Special;
                case TriggerKind.EnemyDestroyed: return _enemyDestroyedPending;
                case TriggerKind.DamageDealt: return _damageDealtPending;
                default: return false;
            }
        }

        private void Fire(int slot)
        {
            var tokens = _tokens[slot];
            SequenceMatcher.FindAll(_library, tokens, _matches);
            if (_matches.Count == 0) return;

            _cooldownLengths[slot] = _cooldowns[slot] = _config.TriggerFor(_triggers[slot]).CooldownFor(tokens);

            // Pay in firing order, so energy generated early can pay for something later in the same sequence.
            var fizzled = 0u;
            _strengths.Clear();
            for (var i = 0; i < _matches.Count; i++)
            {
                var ability = _library.Abilities[_matches[i].Ability];
                _strengths.Add(1f);
                var cost = EndlessEnergy ? 0 : _library.EnergyCost(ability);
                if (cost > Energy)
                {
                    fizzled |= 1u << i;
                    _strengths[i] = 0f;
                    continue;
                }
                Energy -= cost;
                if (ability.Effect == AbilityEffect.Energy)
                    Energy = Math.Min(_config.MaxEnergy, Energy + (int)ability.Amount);
            }

            // Upgrades have to be known before the shots leave.
            for (var i = 0; i < _matches.Count; i++)
            {
                var upgrade = _library.Abilities[_matches[i].Ability];
                if (upgrade.Effect != AbilityEffect.Boost || _strengths[i] <= 0f) continue;
                for (var j = 0; j < _matches.Count; j++)
                {
                    if (_library.Abilities[_matches[j].Ability].Type == upgrade.Boosts && _matches[j].End == _matches[i].End - 1)
                        _strengths[j] *= upgrade.Amount;
                }
            }

            var shotActivations = 0;
            for (var i = 0; i < _matches.Count; i++)
            {
                if (_strengths[i] > 0f && _library.Abilities[_matches[i].Ability].Effect == AbilityEffect.Shots) shotActivations++;
            }
            var lane = -(shotActivations - 1) * 0.5f;
            for (var i = 0; i < _matches.Count; i++)
            {
                if (_strengths[i] <= 0f) continue;
                var ability = _library.Abilities[_matches[i].Ability];
                if (ability.Effect == AbilityEffect.Shield)
                {
                    ShieldTime = Math.Max(ShieldTime, ability.Amount * _strengths[i]);
                }
                else if (ability.Effect == AbilityEffect.Shots)
                {
                    FireShots(_matches[i].Ability, ability, _strengths[i], lane * _config.ShotLaneWidth);
                    lane += 1f;
                }
            }
            _fired.Add(new SlotFired(slot, tokens, fizzled));
        }

        private void FireShots(int index, AbilityDefinition ability, float strength, float sideways)
        {
            var origin = ShipPosition + new Vec2(sideways, _config.ShipRadius);
            var bonus = 1f;
            foreach (var propeller in _propellers) bonus += propeller.Damage;
            for (var i = 0; i < ability.Count; i++)
            {
                var angle = ability.Angle + (i - (ability.Count - 1) * 0.5f) * ability.Spread;
                var radians = angle * Math.PI / 180.0;
                _shots.Add(new Shot
                {
                    Position = origin,
                    Velocity = new Vec2((float)Math.Sin(radians), (float)Math.Cos(radians)) * ability.Speed,
                    Radius = ability.Radius,
                    Damage = ability.Damage * strength * bonus,
                    BlastRadius = ability.BlastRadius,
                    Ability = index,
                });
            }
        }

        // ---------- shots and enemies ----------

        private void MoveShots(float deltaTime)
        {
            for (var i = _shots.Count - 1; i >= 0; i--)
            {
                var shot = _shots[i];
                var from = shot.Position;
                shot.Position += shot.Velocity * deltaTime;
                _shots[i] = shot;

                var target = FirstEnemyOnPath(from, shot.Position, shot.Radius);
                if (target >= 0)
                {
                    if (shot.BlastRadius > 0f) Explode(_enemies[target].Position, shot);
                    else DamageEnemy(target, shot.Damage);
                    _shots.RemoveAt(i);
                }
                else if (IsOutside(shot.Position)) _shots.RemoveAt(i);
            }
            RemoveDestroyedEnemies();
        }

        private int FirstEnemyOnPath(Vec2 from, Vec2 to, float radius)
        {
            var best = -1;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < _enemies.Count; i++)
            {
                // Destroyed earlier in this tick: the next shot goes on to the enemy behind it.
                if (_enemies[i].Health <= 0f) continue;
                if (DistanceToSegment(_enemies[i].Position, from, to) > radius + _enemies[i].Config.Radius) continue;
                var distance = (_enemies[i].Position - from).Length;
                if (distance >= bestDistance) continue;
                best = i;
                bestDistance = distance;
            }
            return best;
        }

        private static float DistanceToSegment(Vec2 point, Vec2 from, Vec2 to)
        {
            var path = to - from;
            var lengthSquared = Vec2.Dot(path, path);
            var t = lengthSquared > 0f ? Vec2.Dot(point - from, path) / lengthSquared : 0f;
            t = Math.Max(0f, Math.Min(1f, t));
            return (point - (from + path * t)).Length;
        }

        private void Explode(Vec2 center, Shot shot)
        {
            _blasts.Add(new Blast(center, shot.BlastRadius));
            for (var i = 0; i < _enemies.Count; i++)
            {
                if ((_enemies[i].Position - center).Length <= shot.BlastRadius + _enemies[i].Config.Radius) DamageEnemy(i, shot.Damage);
            }
        }

        private void DamageEnemy(int index, float damage)
        {
            var enemy = _enemies[index];
            if (enemy.Health <= 0f) return;
            // Overkill does not count, or big hits on small enemies would generate free energy.
            _damageSinceTrigger += Math.Min(damage, enemy.Health);
            enemy.Health -= damage;
            enemy.HitFlash = HitFlashTime;
            _enemies[index] = enemy;
            if (_damageSinceTrigger < _config.DamagePerTrigger) return;
            _damageSinceTrigger -= _config.DamagePerTrigger;
            _damageDealtPending = true;
        }

        private void RemoveDestroyedEnemies()
        {
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                if (_enemies[i].Health > 0f) continue;
                _blasts.Add(new Blast(_enemies[i].Position, _enemies[i].Config.Radius * 1.6f));
                _enemies.RemoveAt(i);
                Kills++;
                _enemyDestroyedPending = true;
            }
        }

        private void MoveEnemies(float deltaTime)
        {
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                var enemy = _enemies[i];
                enemy.HitFlash -= deltaTime;
                var step = enemy.Config.Speed * deltaTime;
                switch (enemy.Config.Kind)
                {
                    case EnemyKind.Shooter:
                        if (enemy.Position.Z > enemy.HoldZ) enemy.Position += new Vec2(0f, -step);
                        enemy.FireTimer -= deltaTime;
                        if (enemy.FireTimer <= 0f)
                        {
                            enemy.FireTimer = enemy.Config.FireInterval;
                            AddEnemyShot(enemy.Position, (ShipPosition - enemy.Position).Normalized * enemy.Config.ShotSpeed, enemy.Config.ShotDamage);
                        }
                        break;
                    case EnemyKind.Rammer:
                        // Never turns back: once it is past the ship it flies on.
                        var aim = ShipPosition - enemy.Position;
                        var direction = aim.Z < -0.5f ? aim.Normalized : new Vec2(0f, -1f);
                        enemy.Position += direction * step;
                        break;
                    default:
                        enemy.Position += new Vec2(0f, -step);
                        break;
                }
                _enemies[i] = enemy;

                if ((enemy.Position - ShipPosition).Length <= enemy.Config.Radius + _config.ShipRadius)
                {
                    HitShip(enemy.Config.CrashDamage);
                    _blasts.Add(new Blast(enemy.Position, enemy.Config.Radius * 1.6f));
                    _enemies.RemoveAt(i);
                }
                else if (enemy.Position.Z < -_config.FieldHalfDepth - _config.SpawnMargin) _enemies.RemoveAt(i);
            }
        }

        private void MoveEnemyShots(float deltaTime)
        {
            for (var i = _enemyShots.Count - 1; i >= 0; i--)
            {
                var shot = _enemyShots[i];
                var from = shot.Position;
                shot.Position += shot.Velocity * deltaTime;
                _enemyShots[i] = shot;
                if (DistanceToSegment(ShipPosition, from, shot.Position) <= shot.Radius + _config.ShipRadius)
                {
                    HitShip((int)shot.Damage);
                    _enemyShots.RemoveAt(i);
                }
                else if (IsOutside(shot.Position)) _enemyShots.RemoveAt(i);
            }
        }

        private void HitShip(int damage)
        {
            if (Invincible || _invulnerable > 0f) return;
            _invulnerable = _config.InvulnerableTime;
            var absorbed = ShieldTime > 0f;
            if (absorbed) ShieldTime = 0f;
            else Hull = Math.Max(0, Hull - damage);
            _hits.Add(new ShipHit(damage, absorbed));
        }

        private bool IsOutside(Vec2 position) =>
            Math.Abs(position.X) > _config.FieldHalfWidth + _config.SpawnMargin * 2f
            || Math.Abs(position.Z) > _config.FieldHalfDepth + _config.SpawnMargin * 2f;

        private void SpawnEnemies(float deltaTime)
        {
            _spawnTimer -= deltaTime;
            if (_spawnTimer > 0f) return;
            var progress = Math.Min(1f, Elapsed / _config.MissionSeconds);
            _spawnTimer += _config.SpawnIntervalStart + (_config.SpawnIntervalEnd - _config.SpawnIntervalStart) * progress;

            var total = 0f;
            foreach (var enemy in _config.Enemies)
            {
                if (Elapsed >= enemy.AppearsAfter) total += enemy.Weight;
            }
            var pick = _random.Range(0f, total);
            foreach (var enemy in _config.Enemies)
            {
                if (Elapsed < enemy.AppearsAfter) continue;
                pick -= enemy.Weight;
                if (pick >= 0f) continue;
                var width = _config.FieldHalfWidth - enemy.Radius;
                AddEnemy(enemy, new Vec2(_random.Range(-width, width), _config.FieldHalfDepth + _config.SpawnMargin));
                var last = _enemies[_enemies.Count - 1];
                last.HoldZ = _random.Range(0.35f, 0.85f) * _config.FieldHalfDepth;
                _enemies[_enemies.Count - 1] = last;
                return;
            }
        }
    }
}
