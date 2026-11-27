using Kadenz.Core;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    public class RoleSlotsTests
    {
        private const ulong A = 1;
        private const ulong B = 2;
        private const ulong C = 3;

        private RoleSlots _slots;

        [SetUp]
        public void SetUp() => _slots = new RoleSlots();

        [Test]
        public void EnteringAFreeZone_OccupiesIt()
        {
            _slots.Enter(A, Role.Pilot);

            Assert.That(_slots.OccupantOf(Role.Pilot), Is.EqualTo(A));
            Assert.That(_slots.OccupantOf(Role.Engineer), Is.Null);
            Assert.That(_slots.TryGetRoleOf(A, out var role), Is.True);
            Assert.That(role, Is.EqualTo(Role.Pilot));
        }

        [Test]
        public void LeavingAZone_FreesItImmediately()
        {
            _slots.Enter(A, Role.Pilot);
            _slots.Exit(A, Role.Pilot);

            Assert.That(_slots.OccupantOf(Role.Pilot), Is.Null);
            Assert.That(_slots.TryGetRoleOf(A, out _), Is.False);
        }

        [Test]
        public void SecondPlayerInOccupiedZone_IsNotCounted()
        {
            _slots.Enter(A, Role.Pilot);
            _slots.Enter(B, Role.Pilot);

            Assert.That(_slots.OccupantOf(Role.Pilot), Is.EqualTo(A));
            Assert.That(_slots.TryGetRoleOf(B, out _), Is.False);
        }

        [Test]
        public void WaitingPlayer_TakesOverWhenOccupantLeaves()
        {
            _slots.Enter(A, Role.Pilot);
            _slots.Enter(B, Role.Pilot);
            _slots.Exit(A, Role.Pilot);

            Assert.That(_slots.OccupantOf(Role.Pilot), Is.EqualTo(B));
        }

        [Test]
        public void WaitingPlayers_TakeOverInEntryOrder()
        {
            _slots.Enter(A, Role.Pilot);
            _slots.Enter(C, Role.Pilot);
            _slots.Enter(B, Role.Pilot);
            _slots.Exit(A, Role.Pilot);

            Assert.That(_slots.OccupantOf(Role.Pilot), Is.EqualTo(C));
        }

        [Test]
        public void PlayerHoldsAtMostOneZone()
        {
            _slots.Enter(A, Role.Pilot);
            _slots.Enter(A, Role.Engineer);

            Assert.That(_slots.OccupantOf(Role.Pilot), Is.EqualTo(A));
            Assert.That(_slots.OccupantOf(Role.Engineer), Is.Null);
        }

        [Test]
        public void PlayerInsideTwoZones_GetsSecondWhenLeavingFirst()
        {
            _slots.Enter(A, Role.Pilot);
            _slots.Enter(A, Role.Engineer);
            _slots.Exit(A, Role.Pilot);

            Assert.That(_slots.OccupantOf(Role.Engineer), Is.EqualTo(A));
        }

        [Test]
        public void TwoPlayersInTwoZones_BothOccupied()
        {
            _slots.Enter(A, Role.Pilot);
            Assert.That(_slots.BothOccupied, Is.False);

            _slots.Enter(B, Role.Engineer);
            Assert.That(_slots.BothOccupied, Is.True);
        }

        [Test]
        public void RemovingPlayer_FreesTheirZone()
        {
            _slots.Enter(A, Role.Pilot);
            _slots.Enter(B, Role.Engineer);

            _slots.RemovePlayer(A);

            Assert.That(_slots.OccupantOf(Role.Pilot), Is.Null);
            Assert.That(_slots.OccupantOf(Role.Engineer), Is.EqualTo(B));
        }

        [Test]
        public void Changed_FiresOnlyWhenAnOccupantChanges()
        {
            var count = 0;
            _slots.Changed += () => count++;

            _slots.Enter(A, Role.Pilot);
            _slots.Enter(B, Role.Pilot);
            _slots.Enter(A, Role.Pilot);

            Assert.That(count, Is.EqualTo(1));
        }

        [Test]
        public void ExitWithoutEnter_IsIgnored()
        {
            var count = 0;
            _slots.Changed += () => count++;

            _slots.Exit(A, Role.Pilot);

            Assert.That(count, Is.Zero);
        }
    }
}
