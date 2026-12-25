using Kadenz.Core;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    public class CatchTimingTests
    {
        private const float Gravity = 9.81f;
        private const float Window = 0.4f;
        private static readonly ContactZone Zone = new ContactZone(0.75f, 0.05f, 1.5f);

        private static FlightView ThrownFrom(float distance, float speed = 10f) =>
            new FlightView(new Vec2(-distance, 0f), 0.8f, new Vec2(speed, 0f), 2f, false);

        [Test]
        public void IncomingThrow_IsCatchable_OnlyOnceItArrivesWithinTheWindow()
        {
            Assert.That(CatchTiming.TryTimeToContact(ThrownFrom(5.75f), Zone, Gravity, 0f, 0f, Window, out _), Is.False, "0.5 s away");
            Assert.That(CatchTiming.TryTimeToContact(ThrownFrom(3.75f), Zone, Gravity, 0f, 0f, Window, out var time), Is.True, "0.3 s away");
            Assert.That(time, Is.EqualTo(0.3f).Within(0.03f));
        }

        [Test]
        public void ThrowPassingBy_OrFlyingAway_IsNotCatchable()
        {
            var passing = new FlightView(new Vec2(-2f, 1.5f), 0.8f, new Vec2(10f, 0f), 2f, false);
            Assert.That(CatchTiming.TryTimeToContact(passing, Zone, Gravity, 0f, 0f, Window, out _), Is.False);
            Assert.That(CatchTiming.TryTimeToContact(ThrownFrom(2f, speed: -10f), Zone, Gravity, 0f, 0f, Window, out _), Is.False);
        }

        [Test]
        public void Lob_IsNotCatchableWhileRising_ButOnItsWayDown()
        {
            var rising = new FlightView(new Vec2(0f, 0f), 0.5f, new Vec2(0f, 0f), 5f, true);
            Assert.That(CatchTiming.TryTimeToContact(rising, Zone, Gravity, 0f, 0f, Window, out _), Is.False);
            var falling = new FlightView(new Vec2(0f, 0f), 1.8f, new Vec2(0f, 0f), -1f, true);
            Assert.That(CatchTiming.TryTimeToContact(falling, Zone, Gravity, 0f, 0f, Window, out _), Is.True);
        }

        [Test]
        public void LaterInTheFlight_TheSameThrowBecomesCatchable()
        {
            // 0.15 s into the flight, the contact at 0.5 s is within the window.
            Assert.That(CatchTiming.TryTimeToContact(ThrownFrom(5.75f), Zone, Gravity, 0f, 0.15f, 0.15f + Window, out var time), Is.True);
            Assert.That(time, Is.EqualTo(0.5f).Within(0.03f));
        }

        [Test]
        public void RollingCan_StaysOnTheFloor_AndIsCatchable()
        {
            var rolling = new FlightView(new Vec2(-1.75f, 0f), 0.09f, new Vec2(5f, 0f), 0f, false);
            Assert.That(CatchTiming.TryTimeToContact(rolling, Zone, Gravity, 0f, 0f, Window, out var time), Is.True);
            Assert.That(time, Is.EqualTo(0.2f).Within(0.03f));
        }
    }
}
