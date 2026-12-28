using Kadenz.Core.Pilot;
using UnityEngine;

namespace Kadenz.Content
{
    /// <summary>All gameplay numbers of a mission: the pilot's field and the engineers' deck.</summary>
    [CreateAssetMenu(menuName = "Kadenz/Mission Tuning", fileName = "MissionTuning")]
    public sealed class MissionTuning : ScriptableObject
    {
        public AbilityLibrary Library;
        public PilotConfig Pilot = new PilotConfig();

        [Header("Engineering deck")]
        [Tooltip("Tokens lying around at once; the oldest disappears when there are more.")]
        [Min(1)] public int MaxLooseTokens = 24;
        [Tooltip("Every how many hits on the hull a token is knocked out of its socket. 0 = never.")]
        [Min(0)] public int HitsPerLostToken = 2;
        [Tooltip("Speed (m/s) a knocked-out token is thrown back onto the deck with. Too fast and it goes over the edge of the bridge.")]
        [Min(0f)] public float KnockOutSpeed = 0.8f;
        [Min(0f)] public float KnockOutLift = 2.4f;

        [Tooltip("How far (m) from the middle of the stern deck a caught battery can land.")]
        [Min(0f)] public float BatteryScatter = 0.8f;

        [Header("Network")]
        [Tooltip("How often per second the pilot's machine sends hull, energy and distance flown.")]
        [Range(1, 30)] public int StatusRate = 10;

        [Header("End of a mission")]
        [Tooltip("Seconds the result stays on screen before everyone goes back to the crew room.")]
        [Min(0f)] public float ResultSeconds = 5f;
    }
}
