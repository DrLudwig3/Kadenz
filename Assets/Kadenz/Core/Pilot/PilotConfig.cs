using System;
using Kadenz.Core.Sequences;

namespace Kadenz.Core.Pilot
{
    public enum EnemyKind
    {
        /// <summary>Flies straight down the field.</summary>
        Drifter = 0,
        /// <summary>Stops at a distance and fires slow shots at the ship.</summary>
        Shooter = 1,
        /// <summary>Heads for the ship.</summary>
        Rammer = 2,
    }

    [Serializable]
    public sealed class EnemyConfig
    {
        public EnemyKind Kind;
        public float Health = 20f;
        public float Radius = 0.5f;
        public float Speed = 3f;
        /// <summary>Hull points lost when it crashes into the ship.</summary>
        public int CrashDamage = 1;
        /// <summary>Seconds into the mission before this kind shows up.</summary>
        public float AppearsAfter;
        /// <summary>How often it is picked compared with the others.</summary>
        public float Weight = 1f;
        // Shooters only.
        public float FireInterval = 2.2f;
        public float ShotSpeed = 5f;
        public int ShotDamage = 1;
    }

    /// <summary>Crates that drift down the field; flying over one sends a battery to the engineers.</summary>
    [Serializable]
    public sealed class CargoConfig
    {
        public float FirstAfter = 12f;
        /// <summary>Seconds between two crates. 0 = none.</summary>
        public float Interval = 20f;
        public float Speed = 2f;
        public float Radius = 0.6f;
    }

    /// <summary>All numbers of the pilot's field. X is right, Z is forward (up on the screen).</summary>
    [Serializable]
    public sealed class PilotConfig
    {
        // Field: the ship stays within the half size; enemies come in beyond the front edge.
        public float FieldHalfWidth = 9.5f;
        public float FieldHalfDepth = 5.6f;
        public float SpawnMargin = 1.5f;

        // Ship.
        public float ShipSpeed = 9f;
        public float ShipAcceleration = 60f;
        public float ShipRadius = 0.45f;
        public int Hull = 10;
        public float InvulnerableTime = 1f;

        // Energy.
        public int StartEnergy = 3;
        public int MaxEnergy = 10;

        // Triggers.
        /// <summary>Damage that sets off the "damage dealt" trigger once.</summary>
        public float DamagePerTrigger = 100f;
        /// <summary>Sideways distance between shots of the same activation, so a dense sequence is visible.</summary>
        public float ShotLaneWidth = 0.4f;
        public TriggerConfig[] Triggers = Array.Empty<TriggerConfig>();
        public SlotConfig[] StartLoadout = Array.Empty<SlotConfig>();

        // Propellers, left and right of the stern.
        public PropellerSlotConfig[] StartPropellers = { new PropellerSlotConfig(), new PropellerSlotConfig() };
        public PropellerConfig Propellers = new PropellerConfig();

        // Mission.
        public float MissionSeconds = 180f;
        public float ScrollSpeed = 5f;
        public float FirstSpawnAfter = 3f;
        public float SpawnIntervalStart = 2.2f;
        public float SpawnIntervalEnd = 0.7f;
        public float EnemyShotRadius = 0.18f;
        public EnemyConfig[] Enemies = Array.Empty<EnemyConfig>();
        public CargoConfig Cargo = new CargoConfig();

        public TriggerConfig TriggerFor(TriggerKind kind)
        {
            foreach (var trigger in Triggers)
            {
                if (trigger.Kind == kind) return trigger;
            }
            throw new ArgumentException($"No trigger config for {kind}.");
        }
    }
}
