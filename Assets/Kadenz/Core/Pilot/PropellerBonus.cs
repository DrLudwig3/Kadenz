using System;
using Kadenz.Core.Sequences;

namespace Kadenz.Core.Pilot
{
    /// <summary>What one token in a propeller does, by token type. Upgrade tokens do nothing there yet.</summary>
    [Serializable]
    public sealed class PropellerConfig
    {
        /// <summary>Neutral tokens: share of the ship's speed added per token.</summary>
        public float SpeedPerToken = 0.05f;
        /// <summary>Attack tokens: share of all damage added per token.</summary>
        public float DamagePerToken = 0.05f;
        /// <summary>Shield tokens: one raises a shield every so many seconds, two twice as often. 0 = off.</summary>
        public float ShieldSeconds = 20f;
        /// <summary>How long that shield lasts.</summary>
        public float ShieldDuration = 3f;
        /// <summary>Energy tokens: one makes 1 energy every so many seconds, two twice as often. 0 = off.</summary>
        public float EnergySeconds = 15f;
    }

    /// <summary>The constant bonus of the tokens in the propellers. Order does not matter; there is no trigger.</summary>
    public readonly struct PropellerBonus
    {
        /// <summary>Added share: 0.1 = 10 % faster.</summary>
        public readonly float Speed;
        public readonly float Damage;
        public readonly float ShieldsPerSecond;
        public readonly float EnergyPerSecond;

        private PropellerBonus(float speed, float damage, float shieldsPerSecond, float energyPerSecond)
        {
            Speed = speed;
            Damage = damage;
            ShieldsPerSecond = shieldsPerSecond;
            EnergyPerSecond = energyPerSecond;
        }

        public static PropellerBonus Of(PropellerConfig config, SequenceLibrary library, string tokens)
        {
            int neutral = 0, attack = 0, shield = 0, energy = 0;
            foreach (var symbol in tokens)
            {
                if (!library.TryGetToken(symbol, out var token)) continue;
                switch (token.Type)
                {
                    case TokenType.Neutral: neutral++; break;
                    case TokenType.Attack: attack++; break;
                    case TokenType.Shield: shield++; break;
                    case TokenType.Energy: energy++; break;
                }
            }
            return new PropellerBonus(neutral * config.SpeedPerToken, attack * config.DamagePerToken,
                config.ShieldSeconds > 0f ? shield / config.ShieldSeconds : 0f,
                config.EnergySeconds > 0f ? energy / config.EnergySeconds : 0f);
        }
    }
}
