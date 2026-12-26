namespace Kadenz.Core
{
    public readonly struct DashConfig
    {
        public readonly float Duration;

        /// <summary>Measured from the start of a dash.</summary>
        public readonly float Cooldown;

        public DashConfig(float duration, float cooldown)
        {
            Duration = duration;
            Cooldown = cooldown;
        }
    }

    public readonly struct BumpConfig
    {
        public readonly float Impulse;
        public readonly float StaggerDuration;
        public readonly float Radius;

        public BumpConfig(float impulse, float staggerDuration, float radius)
        {
            Impulse = impulse;
            StaggerDuration = staggerDuration;
            Radius = radius;
        }
    }

    public readonly struct HubFlowConfig
    {
        public readonly float CountdownSeconds;
        /// <summary>Time limit of a mission; 0 = none.</summary>
        public readonly float MissionSeconds;

        public HubFlowConfig(float countdownSeconds, float missionSeconds)
        {
            CountdownSeconds = countdownSeconds;
            MissionSeconds = missionSeconds;
        }
    }
}
