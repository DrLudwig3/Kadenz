using Kadenz.Content;
using Kadenz.Core.Pilot;
using Kadenz.Core.Sequences;
using UnityEditor;
using UnityEngine;

namespace Kadenz.Editor
{
    /// <summary>
    /// Creates the ability library and mission tuning with their starting values if they are missing.
    /// Existing assets are never touched: they are where the balancing happens.
    /// </summary>
    public static class MissionAssets
    {
        public const string LibraryPath = ProjectAssets.Root + "/Settings/AbilityLibrary.asset";
        public const string TuningPath = ProjectAssets.Root + "/Settings/MissionTuning.asset";

        public static MissionTuning EnsureTuning()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<MissionTuning>(TuningPath);
            if (tuning != null) return tuning;
            tuning = ScriptableObject.CreateInstance<MissionTuning>();
            tuning.Library = EnsureLibrary();
            tuning.Pilot = StartingPilotConfig();
            AssetDatabase.CreateAsset(tuning, TuningPath);
            return tuning;
        }

        public static AbilityLibrary EnsureLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<AbilityLibrary>(LibraryPath);
            if (library != null) return library;
            library = ScriptableObject.CreateInstance<AbilityLibrary>();
            library.Tokens = new[]
            {
                new TokenDefinition('L', TokenType.Neutral), new TokenDefinition('R', TokenType.Neutral),
                new TokenDefinition('H', TokenType.Neutral), new TokenDefinition('A', TokenType.Attack),
                new TokenDefinition('S', TokenType.Shield), new TokenDefinition('G', TokenType.Energy),
                new TokenDefinition('X', TokenType.Attack, 1), new TokenDefinition('U', TokenType.Upgrade),
            };
            library.TokenColors = new[]
            {
                new Color(0.93f, 0.89f, 0.78f), new Color(0.70f, 0.72f, 0.74f), new Color(0.72f, 0.56f, 0.38f), new Color(0.95f, 0.42f, 0.32f),
                new Color(0.40f, 0.70f, 0.98f), new Color(0.98f, 0.82f, 0.28f), new Color(0.90f, 0.38f, 0.75f), new Color(0.48f, 0.85f, 0.45f),
            };
            library.Abilities = new[]
            {
                Shots("Basic shot", "LAL", 10f, 22f, 0.16f),
                Shots("Strong shot", "RAL", 25f, 16f, 0.28f),
                Broadside("Broadside left", "RHALL", -60f),
                Broadside("Broadside right", "LLAHR", 60f),
                new AbilityDefinition { Name = "Shield", Sequence = "LSR", Type = TokenType.Shield, Effect = AbilityEffect.Shield, Amount = 3f },
                new AbilityDefinition { Name = "Energy", Sequence = "RGL", Type = TokenType.Energy, Effect = AbilityEffect.Energy, Amount = 1f },
                Bomb(),
                new AbilityDefinition
                {
                    Name = "Attack +25%", Sequence = "ALU", Type = TokenType.Upgrade, Effect = AbilityEffect.Boost, Boosts = TokenType.Attack, Amount = 1.25f,
                },
                new AbilityDefinition
                {
                    Name = "Long shield", Sequence = "LSRU", Type = TokenType.Upgrade, Effect = AbilityEffect.Boost, Boosts = TokenType.Shield, Amount = 2f,
                    MayContainOthers = true,
                },
            };
            AssetDatabase.CreateAsset(library, LibraryPath);
            return library;
        }

        private static AbilityDefinition Shots(string name, string sequence, float damage, float speed, float radius) => new AbilityDefinition
        {
            Name = name, Sequence = sequence, Type = TokenType.Attack, Effect = AbilityEffect.Shots, Damage = damage, Speed = speed, Radius = radius,
        };

        private static AbilityDefinition Broadside(string name, string sequence, float angle)
        {
            var ability = Shots(name, sequence, 10f, 20f, 0.16f);
            ability.Count = 3;
            ability.Angle = angle;
            ability.Spread = 18f;
            return ability;
        }

        private static AbilityDefinition Bomb()
        {
            var ability = Shots("Bomb", "RHXAHL", 80f, 9f, 0.4f);
            ability.BlastRadius = 2.6f;
            return ability;
        }

        private static PilotConfig StartingPilotConfig() => new PilotConfig
        {
            Triggers = new[]
            {
                Trigger(TriggerKind.Primary, "Left click / RT", 0.1f, 0.06f),
                Trigger(TriggerKind.Secondary, "Right click / LT", 0.4f, 0.15f),
                Trigger(TriggerKind.Special, "Space / A", 0.8f, 0.2f),
                Trigger(TriggerKind.EnemyDestroyed, "On every kill", 0.5f, 0.1f),
                Trigger(TriggerKind.DamageDealt, "Per 100 damage", 0.3f, 0.1f),
            },
            StartLoadout = new[]
            {
                new SlotConfig { Trigger = TriggerKind.Primary, Tokens = "LAL" },
                new SlotConfig { Trigger = TriggerKind.Secondary, Tokens = "RHXAHL" },
                new SlotConfig { Trigger = TriggerKind.DamageDealt, Tokens = "RGL" },
            },
            Enemies = new[]
            {
                new EnemyConfig { Kind = EnemyKind.Drifter, Health = 20f, Radius = 0.5f, Speed = 3f, Weight = 5f },
                new EnemyConfig { Kind = EnemyKind.Shooter, Health = 40f, Radius = 0.6f, Speed = 3.5f, Weight = 3f, AppearsAfter = 15f },
                new EnemyConfig { Kind = EnemyKind.Rammer, Health = 30f, Radius = 0.45f, Speed = 5f, Weight = 3f, AppearsAfter = 40f, CrashDamage = 2 },
            },
        };

        private static TriggerConfig Trigger(TriggerKind kind, string name, float baseCooldown, float perToken) =>
            new TriggerConfig { Kind = kind, Name = name, BaseCooldown = baseCooldown, CooldownPerToken = perToken };
    }
}
