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
        [Min(0f)] public float Acceleration = 80f;
        [Min(0f)] public float TurnSpeedDegrees = 900f;
        [Tooltip("Downward acceleration (m/s²) when there is no floor below.")]
        [Min(0f)] public float Gravity = 25f;

        [Header("Dash")]
        [Min(1f)] public float DashSpeedMultiplier = 3f;
        [Min(0f)] public float DashDuration = 0.2f;
        [Min(0f)] public float DashCooldown = 0.9f;

        [Header("Bump")]
        [Tooltip("Knockback speed (m/s) given to a bumped player.")]
        [Min(0f)] public float BumpImpulse = 9f;
        [Min(0f)] public float StaggerDuration = 0.5f;
        [Tooltip("Centre distance at which a dashing player hits another.")]
        [Min(0f)] public float BumpRadius = 0.85f;
        [Tooltip("Push-apart speed per metre of overlap when walking into someone.")]
        [Min(0f)] public float SoftPushStrength = 6f;

        [Header("Props (stools)")]
        [Tooltip("Centre distance between a dashing player and a prop at which the prop is hit.")]
        [Min(0f)] public float PropHitRadius = 0.75f;
        [Tooltip("Horizontal speed (m/s) a prop gets when dashed into.")]
        [Min(0f)] public float PropDashSpeed = 6.5f;
        [Tooltip("Upward speed (m/s) a prop gets when dashed into.")]
        [Min(0f)] public float PropDashLift = 2.5f;
        [Tooltip("Spin (rad/s) a prop gets when dashed into.")]
        [Min(0f)] public float PropDashSpin = 9f;
        [Tooltip("Acceleration (m/s²) on a prop while someone walks into it.")]
        [Min(0f)] public float PropWalkPush = 14f;
        [Tooltip("Seconds until a lost prop set to respawn at its origin (stools) is back at its start.")]
        [Min(0f)] public float PropRespawnDelay = 5f;

        [Header("Vending machine")]
        [Tooltip("Minimum time (s) between two cans.")]
        [Min(0f)] public float VendingCooldown = 0.6f;
        [Tooltip("Most cans in the room at once; the oldest disappears when a new one comes out.")]
        [Min(1)] public int MaxCans = 12;
        [Tooltip("Speed (m/s) a can is pushed out of the machine with.")]
        [Min(0f)] public float CanEjectSpeed = 2.5f;
        [Tooltip("Seconds a can flies in an arc from the machine to the player who used it (catch it with Throw, " +
                 "or it hits). 0 = the can just drops out of the slot. Keep it below ThrowFlightTimeout.")]
        [Min(0f)] public float VendingLobTime = 0.9f;
        [Tooltip("Height (m) above the user's feet the lobbed can arrives at (about head height: it is caught or hits there).")]
        [Min(0f)] public float VendingLobTargetHeight = 1.3f;

        [Header("Carrying cans")]
        [Tooltip("How close (m) a can must be to be picked up.")]
        [Min(0f)] public float PickupRange = 1.1f;
        [Tooltip("Forward speed (m/s) a dropped can gets.")]
        [Min(0f)] public float DropSpeed = 1.2f;
        [Tooltip("Forward speed (m/s) of a thrown can.")]
        [Min(0f)] public float ThrowSpeed = 10.5f;
        [Tooltip("Upward speed (m/s) of a thrown can, for a flat arc.")]
        [Min(0f)] public float ThrowLift = 2f;
        [Tooltip("Tumble (rad/s) of a thrown can.")]
        [Min(0f)] public float ThrowSpin = 10f;
        [Tooltip("Move speed factor while the throw button is held (aiming): turn on the spot, creep along.")]
        [Range(0f, 1f)] public float AimMoveFactor = 0.35f;

        [Header("Thrown cans: hits and catches")]
        [Tooltip("Knockback speed (m/s) for a player hit by a thrown can (lasts StaggerDuration).")]
        [Min(0f)] public float ThrowHitImpulse = 6f;
        [Tooltip("How close (m, on the floor) a flying can must pass a player's centre to hit them.")]
        [Min(0f)] public float ThrowHitRadius = 0.5f;
        [Tooltip("How close (m) a flying can must pass to be caught; a bit more than the hit radius.")]
        [Min(0f)] public float CatchRadius = 0.75f;
        [Tooltip("Seconds a catch stays open after pressing Throw with empty hands.")]
        [Min(0f)] public float CatchWindow = 0.4f;
        [Tooltip("Seconds before a missed catch can be tried again (no button mashing).")]
        [Min(0f)] public float CatchCooldown = 0.7f;
        [Tooltip("A thrown can slower than this (m/s) has landed and no longer hits anyone.")]
        [Min(0f)] public float ThrowMinFlightSpeed = 2f;
        [Tooltip("Seconds after which a thrown can counts as landed anyway.")]
        [Min(0.1f)] public float ThrowFlightTimeout = 1.5f;
        [Tooltip("Seconds after throwing during which the thrower is not hit by their own can.")]
        [Min(0f)] public float ThrowerGrace = 0.3f;

        [Header("Drinking")]
        [Tooltip("Speed (m/s) the crushed can is tossed away with after drinking.")]
        [Min(0f)] public float TrashTossSpeed = 2.5f;
        [Tooltip("Seconds until the crushed can disappears.")]
        [Min(0.1f)] public float TrashLifetime = 2.5f;
        [Tooltip("Seconds of shrinking at the end of the crushed can's life.")]
        [Min(0f)] public float TrashShrinkTime = 0.4f;

        [Header("Falling out (respawn at the elevator)")]
        [Tooltip("Height (m) below the floor at which a player counts as fallen out.")]
        [Min(0f)] public float FallDepth = 0.6f;
        [Min(0f)] public float FallShrinkTime = 0.7f;
        [Tooltip("Fade to black and back in, for the falling player only. 0 = no fade.")]
        [Min(0f)] public float FallFadeTime = 0.25f;
        [Min(0f)] public float FallBlackHold = 0.15f;
        [Min(0f)] public float RespawnAppearTime = 0.3f;

        [Header("Character")]
        [Min(0.1f)] public float PlayerRadius = 0.35f;
        [Min(0.5f)] public float PlayerHeight = 1.3f;

        [Header("Flow")]
        [Min(0f)] public float CountdownSeconds = 2f;
        [Tooltip("Edge length of a square role zone (m).")]
        [Min(0.5f)] public float ZoneSize = 2f;

        [Header("Session")]
        [Range(2, 4)] public int MaxPlayers = 4;
        [Tooltip("Slack (s) the host allows on dash cooldown checks to absorb network jitter.")]
        [Min(0f)] public float DashValidationTolerance = 0.15f;
        [Tooltip("How close (m) a player must be to an interaction anchor.")]
        [Min(0f)] public float InteractRange = 1.6f;

        // A flying can touches a player between their ankles and just above the head.
        private const float ContactMinHeight = 0.05f;
        private const float ContactHeadroom = 0.2f;

        public ContactZone ToHitZone() => new ContactZone(ThrowHitRadius, ContactMinHeight, PlayerHeight + ContactHeadroom);

        public ContactZone ToCatchZone() => new ContactZone(CatchRadius, ContactMinHeight, PlayerHeight + ContactHeadroom);

        public BumpConfig ToPropHitConfig() => new BumpConfig(PropDashSpeed, 0f, PropHitRadius);

        public DispenserConfig ToDispenserConfig() => new DispenserConfig(VendingCooldown, MaxCans);

        public FallConfig ToFallConfig() => new FallConfig(FallShrinkTime, FallFadeTime, FallBlackHold, RespawnAppearTime);

        public ThrowConfig ToThrowConfig() => new ThrowConfig(CatchWindow, CatchCooldown, ThrowFlightTimeout, ThrowerGrace);

        public DashConfig ToDashConfig() => new DashConfig(DashDuration, DashCooldown);

        public BumpConfig ToBumpConfig() => new BumpConfig(BumpImpulse, StaggerDuration, BumpRadius);

        // No time limit: the pilot's machine reports when a mission is over.
        public HubFlowConfig ToFlowConfig() => new HubFlowConfig(CountdownSeconds, 0f);
    }
}
