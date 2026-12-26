using System;

namespace Kadenz.Core
{
    public enum FlowState
    {
        Idle = 0,
        Counting = 1,
        Launching = 2,
        InMission = 3,
        Returning = 4,
    }

    /// <summary>
    /// Crew room launch flow: Idle → Counting → Launching → InMission → Returning → Idle.
    /// Time comes in through <see cref="Tick"/>; scene loading is reported back by the caller.
    /// </summary>
    public sealed class HubFlow
    {
        // Absorbs float rounding when many small deltas add up to the full duration.
        private const float TimerEpsilon = 1e-4f;

        private readonly RoleSlots _slots;
        private readonly HubFlowConfig _config;
        private ulong _countingEngineer;
        private ulong _countingPilot;

        public HubFlow(RoleSlots slots, HubFlowConfig config)
        {
            _slots = slots;
            _config = config;
            _slots.Changed += OnSlotsChanged;
        }

        public event Action<FlowState> StateChanged;

        public FlowState State { get; private set; } = FlowState.Idle;
        public float CountdownRemaining { get; private set; }
        public float MissionRemaining { get; private set; }

        /// <summary>The crew captured at launch; valid from Launching until back in Idle.</summary>
        public ulong LaunchedPilot { get; private set; }
        public ulong LaunchedEngineer { get; private set; }

        public bool IsLaunchedCrew(ulong player) =>
            State != FlowState.Idle && State != FlowState.Counting
            && (player == LaunchedPilot || player == LaunchedEngineer);

        public void Tick(float deltaTime)
        {
            switch (State)
            {
                case FlowState.Idle:
                    if (_slots.BothOccupied) StartCountdown();
                    break;

                case FlowState.Counting:
                    CountdownRemaining = Math.Max(0f, CountdownRemaining - deltaTime);
                    if (CountdownRemaining <= TimerEpsilon) Launch();
                    break;

                case FlowState.InMission:
                    // No time limit: the mission ends through RequestReturn.
                    if (_config.MissionSeconds <= 0f) break;
                    MissionRemaining = Math.Max(0f, MissionRemaining - deltaTime);
                    if (MissionRemaining <= TimerEpsilon) SetState(FlowState.Returning);
                    break;
            }
        }

        /// <summary>One player takes both roles, e.g. to try a mission alone.</summary>
        public void LaunchSolo(ulong player)
        {
            if (State != FlowState.Idle && State != FlowState.Counting) return;
            _countingEngineer = _countingPilot = player;
            Launch();
        }

        public void OnMissionLoaded()
        {
            if (State != FlowState.Launching) return;
            MissionRemaining = _config.MissionSeconds;
            SetState(FlowState.InMission);
        }

        public void RequestReturn()
        {
            if (State == FlowState.InMission) SetState(FlowState.Returning);
        }

        public void OnHubLoaded()
        {
            if (State != FlowState.Returning) return;
            _slots.Clear();
            SetState(FlowState.Idle);
        }

        /// <summary>A player left the session. Frees their zone; a launched crew member leaving aborts the mission.</summary>
        public void OnPlayerRemoved(ulong player)
        {
            var wasCrew = IsLaunchedCrew(player);
            _slots.RemovePlayer(player);
            if (wasCrew && (State == FlowState.Launching || State == FlowState.InMission)) SetState(FlowState.Returning);
        }

        private void OnSlotsChanged()
        {
            if (State != FlowState.Counting) return;
            if (!_slots.BothOccupied)
            {
                CountdownRemaining = 0f;
                SetState(FlowState.Idle);
            }
            else if (_slots.OccupantOf(Role.Engineer) != _countingEngineer || _slots.OccupantOf(Role.Pilot) != _countingPilot)
            {
                StartCountdown();
            }
        }

        private void StartCountdown()
        {
            _countingEngineer = _slots.OccupantOf(Role.Engineer).Value;
            _countingPilot = _slots.OccupantOf(Role.Pilot).Value;
            CountdownRemaining = _config.CountdownSeconds;
            SetState(FlowState.Counting);
        }

        private void Launch()
        {
            LaunchedEngineer = _countingEngineer;
            LaunchedPilot = _countingPilot;
            SetState(FlowState.Launching);
        }

        private void SetState(FlowState state)
        {
            if (State == state) return;
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
