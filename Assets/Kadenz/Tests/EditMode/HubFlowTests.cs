using System.Collections.Generic;
using Kadenz.Core;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    public class HubFlowTests
    {
        private const ulong A = 1;
        private const ulong B = 2;
        private const ulong C = 3;
        private const float Countdown = 2f;
        private const float Mission = 6f;

        private RoleSlots _slots;
        private HubFlow _flow;
        private List<FlowState> _transitions;

        [SetUp]
        public void SetUp()
        {
            _slots = new RoleSlots();
            _flow = new HubFlow(_slots, new HubFlowConfig(Countdown, Mission));
            _transitions = new List<FlowState>();
            _flow.StateChanged += _transitions.Add;
        }

        private void OccupyBoth()
        {
            _slots.Enter(A, Role.Pilot);
            _slots.Enter(B, Role.Engineer);
        }

        private void TickFor(float seconds, float step = 0.1f)
        {
            for (var t = 0f; t < seconds - 1e-4f; t += step) _flow.Tick(step);
        }

        [Test]
        public void StartsIdle()
        {
            Assert.That(_flow.State, Is.EqualTo(FlowState.Idle));
        }

        [Test]
        public void OneZoneOccupied_StaysIdle()
        {
            _slots.Enter(A, Role.Pilot);
            TickFor(5f);

            Assert.That(_flow.State, Is.EqualTo(FlowState.Idle));
        }

        [Test]
        public void BothZonesOccupied_StartsCountdown()
        {
            OccupyBoth();
            _flow.Tick(0f);

            Assert.That(_flow.State, Is.EqualTo(FlowState.Counting));
            Assert.That(_flow.CountdownRemaining, Is.EqualTo(Countdown));
        }

        [Test]
        public void CountdownEnds_Launches_WithCorrectRoles()
        {
            OccupyBoth();
            _flow.Tick(0f);
            TickFor(Countdown);

            Assert.That(_flow.State, Is.EqualTo(FlowState.Launching));
            Assert.That(_flow.LaunchedPilot, Is.EqualTo(A));
            Assert.That(_flow.LaunchedEngineer, Is.EqualTo(B));
        }

        [Test]
        public void CountdownNotYetOver_DoesNotLaunch()
        {
            OccupyBoth();
            _flow.Tick(0f);
            TickFor(Countdown - 0.2f);

            Assert.That(_flow.State, Is.EqualTo(FlowState.Counting));
        }

        [Test]
        public void LeavingZoneDuringCountdown_CancelsImmediately()
        {
            OccupyBoth();
            _flow.Tick(0f);
            TickFor(1f);

            _slots.Exit(A, Role.Pilot);

            Assert.That(_flow.State, Is.EqualTo(FlowState.Idle));
        }

        [Test]
        public void ReenteringAfterCancel_RestartsFullCountdown()
        {
            OccupyBoth();
            _flow.Tick(0f);
            TickFor(1.5f);
            _slots.Exit(A, Role.Pilot);
            _slots.Enter(A, Role.Pilot);
            _flow.Tick(0f);

            Assert.That(_flow.State, Is.EqualTo(FlowState.Counting));
            Assert.That(_flow.CountdownRemaining, Is.EqualTo(Countdown));
        }

        [Test]
        public void DisconnectDuringCountdown_Cancels()
        {
            OccupyBoth();
            _flow.Tick(0f);

            _flow.OnPlayerRemoved(B);

            Assert.That(_flow.State, Is.EqualTo(FlowState.Idle));
            Assert.That(_slots.OccupantOf(Role.Engineer), Is.Null);
        }

        [Test]
        public void CrewSwapDuringCountdown_RestartsCountdownForNewCrew()
        {
            _slots.Enter(A, Role.Pilot);
            _slots.Enter(C, Role.Pilot);
            _slots.Enter(B, Role.Engineer);
            _flow.Tick(0f);
            TickFor(1f);

            _slots.Exit(A, Role.Pilot);

            Assert.That(_flow.State, Is.EqualTo(FlowState.Counting));
            Assert.That(_flow.CountdownRemaining, Is.EqualTo(Countdown));
            TickFor(Countdown);
            Assert.That(_flow.LaunchedPilot, Is.EqualTo(C));
        }

        [Test]
        public void FullCycle_ReturnsToIdleWithFreeZones()
        {
            OccupyBoth();
            _flow.Tick(0f);
            TickFor(Countdown);
            _flow.OnMissionLoaded();
            Assert.That(_flow.State, Is.EqualTo(FlowState.InMission));

            TickFor(Mission);
            Assert.That(_flow.State, Is.EqualTo(FlowState.Returning));

            _flow.OnHubLoaded();
            Assert.That(_flow.State, Is.EqualTo(FlowState.Idle));
            Assert.That(_slots.OccupantOf(Role.Pilot), Is.Null);
            Assert.That(_slots.OccupantOf(Role.Engineer), Is.Null);
            Assert.That(_transitions, Is.EqualTo(new[]
            {
                FlowState.Counting, FlowState.Launching, FlowState.InMission, FlowState.Returning, FlowState.Idle,
            }));
        }

        [Test]
        public void ReturnRequest_EndsMissionEarly()
        {
            OccupyBoth();
            _flow.Tick(0f);
            TickFor(Countdown);
            _flow.OnMissionLoaded();

            _flow.RequestReturn();

            Assert.That(_flow.State, Is.EqualTo(FlowState.Returning));
        }

        [Test]
        public void ReturnRequest_OutsideMission_IsIgnored()
        {
            _flow.RequestReturn();

            Assert.That(_flow.State, Is.EqualTo(FlowState.Idle));
        }

        [Test]
        public void CrewDisconnectInMission_Returns()
        {
            OccupyBoth();
            _flow.Tick(0f);
            TickFor(Countdown);
            _flow.OnMissionLoaded();

            _flow.OnPlayerRemoved(A);

            Assert.That(_flow.State, Is.EqualTo(FlowState.Returning));
        }

        [Test]
        public void NonCrewDisconnectInMission_KeepsMission()
        {
            OccupyBoth();
            _flow.Tick(0f);
            TickFor(Countdown);
            _flow.OnMissionLoaded();

            _flow.OnPlayerRemoved(C);

            Assert.That(_flow.State, Is.EqualTo(FlowState.InMission));
        }

        [Test]
        public void SlotChangesDuringMission_DoNotRestartFlow()
        {
            OccupyBoth();
            _flow.Tick(0f);
            TickFor(Countdown);
            _flow.OnMissionLoaded();

            _slots.Exit(A, Role.Pilot);
            _flow.Tick(0.1f);

            Assert.That(_flow.State, Is.EqualTo(FlowState.InMission));
        }

        [Test]
        public void HubLoadedReport_OutsideReturning_IsIgnored()
        {
            OccupyBoth();
            _flow.Tick(0f);

            _flow.OnHubLoaded();

            Assert.That(_flow.State, Is.EqualTo(FlowState.Counting));
        }

        [Test]
        public void LaunchSolo_GivesOnePlayerBothRoles_AndTheMissionHasNoTimeLimit()
        {
            var flow = new HubFlow(new RoleSlots(), new HubFlowConfig(Countdown, 0f));
            flow.LaunchSolo(7);
            Assert.That(flow.State, Is.EqualTo(FlowState.Launching));
            Assert.That(flow.LaunchedPilot, Is.EqualTo(7));
            Assert.That(flow.LaunchedEngineer, Is.EqualTo(7));
            flow.OnMissionLoaded();
            flow.Tick(10000f);
            Assert.That(flow.State, Is.EqualTo(FlowState.InMission));
            flow.RequestReturn();
            Assert.That(flow.State, Is.EqualTo(FlowState.Returning));
        }
    }
}
