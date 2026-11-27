using Kadenz.Core;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    public class ZoneTrackerTests
    {
        private static readonly ZoneArea[] Zones =
        {
            new ZoneArea(new Vec2(-4f, 0f), 2f), // Engineer
            new ZoneArea(new Vec2(4f, 0f), 2f),  // Pilot
        };

        private RoleSlots _slots;
        private ZoneTracker _tracker;

        [SetUp]
        public void SetUp()
        {
            _slots = new RoleSlots();
            _tracker = new ZoneTracker(_slots);
        }

        private static PlayerPosition At(ulong id, float x, float z) => new PlayerPosition(id, new Vec2(x, z));

        [Test]
        public void WalkingIn_OccupiesZone_WalkingOut_FreesIt()
        {
            _tracker.Update(Zones, new[] { At(1, 0f, 0f) });
            Assert.That(_slots.OccupantOf(Role.Pilot), Is.Null);

            _tracker.Update(Zones, new[] { At(1, 4.5f, 0.5f) });
            Assert.That(_slots.OccupantOf(Role.Pilot), Is.EqualTo(1UL));

            _tracker.Update(Zones, new[] { At(1, 5.5f, 0f) });
            Assert.That(_slots.OccupantOf(Role.Pilot), Is.Null);
        }

        [Test]
        public void FirstToArrive_KeepsZone()
        {
            _tracker.Update(Zones, new[] { At(1, 4f, 0f), At(2, 0f, 0f) });
            _tracker.Update(Zones, new[] { At(1, 4f, 0f), At(2, 4.2f, 0.2f) });

            Assert.That(_slots.OccupantOf(Role.Pilot), Is.EqualTo(1UL));
        }

        [Test]
        public void PlayerMissingFromUpdate_LeavesZone()
        {
            _tracker.Update(Zones, new[] { At(1, -4f, 0f) });
            _tracker.Update(Zones, new PlayerPosition[0]);

            Assert.That(_slots.OccupantOf(Role.Engineer), Is.Null);
        }

        [Test]
        public void BothZonesFilledByTwoPlayers()
        {
            _tracker.Update(Zones, new[] { At(1, -4f, 0f), At(2, 4f, 0f) });

            Assert.That(_slots.BothOccupied, Is.True);
            Assert.That(_slots.OccupantOf(Role.Engineer), Is.EqualTo(1UL));
            Assert.That(_slots.OccupantOf(Role.Pilot), Is.EqualTo(2UL));
        }
    }
}
