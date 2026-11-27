using Kadenz.Core;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>All gameplay numbers for the crew room. Starting values from the slice 0 spec.</summary>
    [CreateAssetMenu(menuName = "Kadenz/Hub Tuning", fileName = "HubTuning")]
    public sealed class HubTuning : ScriptableObject
    {
        [Header("Movement")]
        [Min(0f)] public float MoveSpeed = 4.5f;
        [Min(0f)] public float Acceleration = 40f;
        [Min(0f)] public float TurnSpeedDegrees = 900f;

        [Header("Dash")]
        [Min(1f)] public float DashSpeedMultiplier = 3f;
        [Min(0f)] public float DashDuration = 0.2f;
        [Min(0f)] public float DashCooldown = 1.5f;

        [Header("Bump")]
        [Tooltip("Knockback speed (m/s) given to a bumped player.")]
        [Min(0f)] public float BumpImpulse = 9f;
        [Min(0f)] public float StaggerDuration = 0.5f;
        [Tooltip("Centre distance at which a dashing player hits another.")]
        [Min(0f)] public float BumpRadius = 0.85f;
        [Tooltip("Push-apart speed per metre of overlap when walking into someone.")]
        [Min(0f)] public float SoftPushStrength = 6f;

        [Header("Character")]
        [Min(0.1f)] public float PlayerRadius = 0.35f;
        [Min(0.5f)] public float PlayerHeight = 1.3f;

        [Header("Flow")]
        [Min(0f)] public float CountdownSeconds = 2f;
        [Min(0f)] public float MissionStubSeconds = 6f;
        [Tooltip("Edge length of a square role zone (m).")]
        [Min(0.5f)] public float ZoneSize = 2f;

        [Header("Session")]
        [Range(2, 4)] public int MaxPlayers = 4;
        [Tooltip("Slack (s) the host allows on dash cooldown checks to absorb network jitter.")]
        [Min(0f)] public float DashValidationTolerance = 0.15f;
        [Tooltip("How close (m) a player must be to an interaction anchor.")]
        [Min(0f)] public float InteractRange = 1.6f;

        public DashConfig ToDashConfig() => new DashConfig(DashDuration, DashCooldown);

        public BumpConfig ToBumpConfig() => new BumpConfig(BumpImpulse, StaggerDuration, BumpRadius);

        public HubFlowConfig ToFlowConfig() => new HubFlowConfig(CountdownSeconds, MissionStubSeconds);
    }
}
