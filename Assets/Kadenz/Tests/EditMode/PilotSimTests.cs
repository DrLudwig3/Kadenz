using System.Collections.Generic;
using System.Linq;
using Kadenz.Core;
using Kadenz.Core.Pilot;
using Kadenz.Core.Sequences;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    public class PilotSimTests
    {
        private const float Dt = 1f / 60f;

        private readonly SequenceLibrary _library = TestLibrary.Create();
        private PilotConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = new PilotConfig
            {
                FirstSpawnAfter = 1000f,
                StartEnergy = 1,
                Triggers = ((TriggerKind[])System.Enum.GetValues(typeof(TriggerKind)))
                    .Select(kind => new TriggerConfig { Kind = kind, Name = kind.ToString(), BaseCooldown = 0.1f, CooldownPerToken = 0.1f }).ToArray(),
                StartLoadout = new[]
                {
                    new SlotConfig { Trigger = TriggerKind.Primary, Tokens = "LAL" },
                    new SlotConfig { Trigger = TriggerKind.Secondary, Tokens = "" },
                    new SlotConfig { Trigger = TriggerKind.Special, Tokens = "" },
                },
            };
        }

        private PilotSim NewSim(string primary = "LAL")
        {
            var sim = new PilotSim(_config, _library, 1);
            sim.SetSlot(0, TriggerKind.Primary, primary);
            return sim;
        }

        private static readonly PilotInput Fire = new PilotInput { Primary = true };

        private static EnemyConfig Target(float health = 1000f) => new EnemyConfig { Health = health, Speed = 0f, Radius = 0.5f };

        private static void Run(PilotSim sim, float seconds, PilotInput input = default)
        {
            for (var t = 0f; t < seconds; t += Dt) sim.Tick(Dt, input);
        }

        [Test]
        public void Ship_AcceleratesToFullSpeed_AndStaysInTheField()
        {
            var sim = NewSim();
            Run(sim, 0.5f, new PilotInput { Move = new Vec2(0f, 1f) });
            Assert.That(sim.ShipVelocity.Length, Is.EqualTo(_config.ShipSpeed).Within(0.01f));
            Run(sim, 5f, new PilotInput { Move = new Vec2(1f, 1f) });
            Assert.That(sim.ShipPosition.X, Is.EqualTo(_config.FieldHalfWidth - _config.ShipRadius).Within(0.001f));
            Assert.That(sim.ShipPosition.Z, Is.EqualTo(_config.FieldHalfDepth - _config.ShipRadius).Within(0.001f));
        }

        [Test]
        public void Trigger_FiresEveryAbilityAtOnce_ThenWaitsForTheCooldown()
        {
            var sim = NewSim("LALAL");
            sim.Tick(Dt, Fire);
            Assert.That(sim.Shots.Count, Is.EqualTo(2));
            Assert.That(sim.Fired.Single().Tokens, Is.EqualTo("LALAL"));
            Assert.That(sim.Shots[0].Velocity.X, Is.EqualTo(0f).Within(1e-5f), "shots fly straight ahead");
            // Cooldown 0.1 + 5 * 0.1 = 0.6 s.
            var waited = 0f;
            do
            {
                sim.Tick(Dt, Fire);
                waited += Dt;
            } while (sim.Fired.Count == 0 && waited < 2f);
            Assert.That(waited, Is.EqualTo(0.6f).Within(2f * Dt));
        }

        [Test]
        public void EmptySequence_DoesNothing()
        {
            var sim = NewSim("LA.L....");
            sim.Tick(Dt, Fire);
            Assert.That(sim.Fired, Is.Empty);
            Assert.That(sim.CooldownFraction(0), Is.EqualTo(0f));
        }

        [Test]
        public void ChangedTokens_CountFromTheNextActivation()
        {
            var sim = NewSim("LAL");
            sim.Tick(Dt, Fire);
            sim.SetSlot(0, TriggerKind.Primary, "LSR");
            Run(sim, 1f, Fire);
            Assert.That(sim.ShieldTime, Is.GreaterThan(0f));
        }

        [Test]
        public void MissingEnergy_FizzlesOnlyWhatCannotBePaid()
        {
            _config.StartEnergy = 0;
            var sim = NewSim("RHXAHLAL");
            sim.Tick(Dt, Fire);
            Assert.That(sim.Fired.Single().FizzledMask, Is.EqualTo(1u), "the bomb is the first match");
            Assert.That(sim.Shots.Single().BlastRadius, Is.EqualTo(0f), "the basic shot still leaves");
        }

        [Test]
        public void EnergyGeneratedFirst_PaysForWhatFollows()
        {
            _config.StartEnergy = 0;
            var sim = NewSim("RGL.RHXAHL");
            sim.Tick(Dt, Fire);
            Assert.That(sim.Fired.Single().FizzledMask, Is.EqualTo(0u));
            Assert.That(sim.Energy, Is.EqualTo(0));
        }

        [Test]
        public void Upgrades_StrengthenOnlyTheAbilityTheyEndOn()
        {
            var sim = NewSim("RALALU");
            sim.Tick(Dt, Fire);
            Assert.That(sim.Shots.Select(s => s.Damage), Is.EquivalentTo(new[] { 25f, 12.5f }));

            sim = NewSim("LSRU");
            sim.Tick(Dt, Fire);
            Assert.That(sim.ShieldTime, Is.EqualTo(6f).Within(Dt));
        }

        [Test]
        public void Shot_DamagesAndDestroysAnEnemy_EvenWhenItWouldSkipPast()
        {
            var sim = NewSim();
            sim.AddEnemy(Target(10f), sim.ShipPosition + new Vec2(0f, 4f));
            sim.Tick(Dt, Fire);
            sim.Tick(0.5f, default); // one long frame: the shot moves 10 m
            Assert.That(sim.Kills, Is.EqualTo(1));
            Assert.That(sim.Shots, Is.Empty);
        }

        [Test]
        public void Bomb_HitsEveryoneInTheBlast()
        {
            var sim = NewSim("RHXAHL");
            sim.AddEnemy(Target(50f), sim.ShipPosition + new Vec2(0f, 4f));
            sim.AddEnemy(Target(50f), sim.ShipPosition + new Vec2(2f, 4f));
            sim.AddEnemy(Target(50f), sim.ShipPosition + new Vec2(6f, 4f));
            Run(sim, 0.4f, Fire);
            Assert.That(sim.Kills, Is.EqualTo(2));
        }

        [Test]
        public void EnemyShot_CostsHull_ThenTheShipIsBrieflySafe_AndAShieldAbsorbs()
        {
            var sim = NewSim("LSR");
            sim.AddEnemyShot(sim.ShipPosition, default, 1);
            sim.Tick(Dt, default);
            Assert.That(sim.Hull, Is.EqualTo(_config.Hull - 1));
            Assert.That(sim.Hits.Single().Absorbed, Is.False);
            sim.AddEnemyShot(sim.ShipPosition, default, 1);
            sim.Tick(Dt, default);
            Assert.That(sim.Hull, Is.EqualTo(_config.Hull - 1));

            Run(sim, _config.InvulnerableTime);
            sim.Tick(Dt, Fire);
            sim.AddEnemyShot(sim.ShipPosition, default, 1);
            sim.Tick(Dt, default);
            Assert.That(sim.Hits.Single().Absorbed, Is.True);
            Assert.That(sim.Hull, Is.EqualTo(_config.Hull - 1));
            Assert.That(sim.ShieldTime, Is.EqualTo(0f), "the shield is used up");
        }

        [Test]
        public void LosingAllHull_EndsTheRun()
        {
            var sim = NewSim();
            sim.AddEnemyShot(sim.ShipPosition, default, 99);
            sim.Tick(Dt, default);
            Assert.That(sim.Outcome, Is.EqualTo(MissionOutcome.ShipLost));
            Assert.That(sim.Hull, Is.EqualTo(0));
        }

        [Test]
        public void SurvivingTheMission_Arrives()
        {
            _config.MissionSeconds = 1f;
            var sim = NewSim();
            Run(sim, 1.1f);
            Assert.That(sim.Outcome, Is.EqualTo(MissionOutcome.Arrived));
        }

        [Test]
        public void PassiveTrigger_FiresOnAKill()
        {
            var sim = NewSim();
            sim.SetSlot(1, TriggerKind.EnemyDestroyed, "RGL");
            sim.AddEnemy(Target(10f), sim.ShipPosition + new Vec2(0f, 3f));
            Run(sim, 0.4f, Fire);
            Assert.That(sim.Energy, Is.EqualTo(_config.StartEnergy + 1));
        }

        [Test]
        public void SelfFeedingPassiveSlot_IsLimitedByItsCooldown()
        {
            // Shots that set off the slot that fires them: must not run away.
            _config.DamagePerTrigger = 10f;
            var sim = NewSim("LAL");
            sim.SetSlot(1, TriggerKind.DamageDealt, "LALALAL");
            sim.AddEnemy(Target(100000f), sim.ShipPosition + new Vec2(0f, 1.5f));
            var fired = 0;
            for (var t = 0f; t < 4f; t += Dt)
            {
                sim.Tick(Dt, Fire);
                fired += sim.Fired.Count(f => f.Slot == 1);
            }
            // Cooldown 0.1 + 7 * 0.1 = 0.8 s: at most 5 times in 4 s.
            Assert.That(fired, Is.InRange(2, 5));
        }

        [Test]
        public void Cargo_IsCaughtByFlyingOverIt_AndLostOtherwise()
        {
            _config.Cargo = new CargoConfig { Interval = 0f, Speed = 2f };
            var sim = NewSim();
            sim.AddCargo(sim.ShipPosition + new Vec2(0f, 2f));
            sim.AddCargo(sim.ShipPosition + new Vec2(4f, 2f));
            var caught = 0;
            for (var t = 0f; t < 6f; t += Dt)
            {
                sim.Tick(Dt, default);
                caught += sim.CargoCaught;
            }
            Assert.That(caught, Is.EqualTo(1));
            Assert.That(sim.Cargo, Is.Empty);
            Assert.That(sim.Hull, Is.EqualTo(_config.Hull));
        }

        [Test]
        public void Cargo_ComesRegularly_AndDoesNotChangeTheWaves()
        {
            _config.FirstSpawnAfter = 0f;
            _config.Enemies = new[] { new EnemyConfig { Kind = EnemyKind.Drifter } };
            string Waves(float interval, out int crates)
            {
                _config.Cargo = new CargoConfig { FirstAfter = 1f, Interval = interval, Speed = 0f };
                var sim = new PilotSim(_config, _library, 5) { Invincible = true };
                Run(sim, 5.5f);
                crates = sim.Cargo.Count;
                return string.Join("|", sim.Enemies.Select(e => e.Position.ToString()));
            }
            var with = Waves(2f, out var some);
            var without = Waves(0f, out var none);
            Assert.That(some, Is.EqualTo(3), "after 1, 3 and 5 s");
            Assert.That(none, Is.EqualTo(0));
            Assert.That(with, Is.EqualTo(without));
        }

        [Test]
        public void Propellers_AddTheirTokensUp_InAnyOrderAndOnBothSides()
        {
            _config.Propellers = new PropellerConfig { SpeedPerToken = 0.1f, DamagePerToken = 0.1f, ShieldSeconds = 4f, EnergySeconds = 4f };
            var sim = NewSim();
            sim.SetPropeller(0, "LA.");
            sim.SetPropeller(1, "ARU");
            sim.Tick(Dt, Fire);
            Assert.That(sim.Shots.Single().Damage, Is.EqualTo(12f).Within(0.001f));
            Run(sim, 0.5f, new PilotInput { Move = new Vec2(0f, 1f) });
            Assert.That(sim.ShipVelocity.Length, Is.EqualTo(_config.ShipSpeed * 1.2f).Within(0.01f));

            sim = NewSim();
            sim.SetPropeller(0, "GG");
            sim.SetPropeller(1, "S");
            Run(sim, 4.1f);
            Assert.That(sim.Energy, Is.EqualTo(_config.StartEnergy + 2));
            Assert.That(sim.ShieldTime, Is.GreaterThan(0f));
        }

        [Test]
        public void SameSeed_GivesTheSameWaves()
        {
            _config.FirstSpawnAfter = 0f;
            _config.Enemies = new[]
            {
                new EnemyConfig { Kind = EnemyKind.Drifter }, new EnemyConfig { Kind = EnemyKind.Shooter }, new EnemyConfig { Kind = EnemyKind.Rammer },
            };
            var runs = new List<string>[2];
            for (var i = 0; i < 2; i++)
            {
                var sim = new PilotSim(_config, _library, 77) { Invincible = true };
                Run(sim, 10f);
                runs[i] = sim.Enemies.Select(e => $"{e.Config.Kind} {e.Position}").ToList();
            }
            Assert.That(runs[0], Is.Not.Empty);
            Assert.That(runs[0], Is.EqualTo(runs[1]));
        }

        [Test]
        public void Terrain_DependsOnlyOnSeedAndRow()
        {
            string Row(int seed, int row)
            {
                var features = new List<TerrainFeature>();
                TerrainRow.Generate(seed, row, 40f, features);
                return string.Join("|", features.Select(f => $"{f.Kind} {f.X} {f.Z} {f.Size}"));
            }
            Assert.That(Row(3, 10), Is.EqualTo(Row(3, 10)));
            Assert.That(Row(3, 10), Is.Not.EqualTo(Row(3, 11)));
            Assert.That(Row(3, 10), Is.Not.EqualTo(Row(4, 10)));
        }
    }
}
