using Kadenz.Core;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    public class ThrowCatchTests
    {
        private const ulong Can = 50;
        private const ulong Thrower = 1;
        private const ulong Target = 2;

        private ThrowCatch _throws;

        [SetUp]
        public void SetUp() =>
            _throws = new ThrowCatch(new ThrowConfig(catchWindow: 0.4f, catchCooldown: 0.7f, flightTimeout: 1.5f, throwerGrace: 0.3f));

        [Test]
        public void FlyingCan_WithoutCatch_HitsAndLands()
        {
            _throws.Launch(Can, Thrower, 10.0);
            Assert.That(_throws.Resolve(Can, Target, handsEmpty: true, playerIsStaggered: false, now: 10.2), Is.EqualTo(ThrowContact.Hit));
            Assert.That(_throws.IsInFlight(Can), Is.False);
            Assert.That(_throws.Resolve(Can, Target, true, false, 10.25), Is.EqualTo(ThrowContact.None), "a landed can hits nobody");
        }

        [Test]
        public void Lob_DoesNotLandForBeingSlow_UntilItsPlannedEnd()
        {
            _throws.Launch(Can, Thrower, 10.0, lobTime: 0.9);
            Assert.That(_throws.IsLob(Can), Is.True);
            Assert.That(_throws.MayLandWhenSlow(Can, 10.5), Is.False);
            Assert.That(_throws.MayLandWhenSlow(Can, 10.9), Is.True);
            _throws.Launch(Can, Thrower, 20.0);
            Assert.That(_throws.IsLob(Can), Is.False);
            Assert.That(_throws.MayLandWhenSlow(Can, 20.0), Is.True, "a normal throw may land when slow at once");
        }

        [Test]
        public void CatchPressedInTime_WithEmptyHands_Catches()
        {
            _throws.Launch(Can, Thrower, 10.0);
            Assert.That(_throws.OpenCatch(Target, 10.1), Is.True);
            Assert.That(_throws.Resolve(Can, Target, true, false, 10.45), Is.EqualTo(ThrowContact.Catch));
            Assert.That(_throws.IsInFlight(Can), Is.False);
        }

        [Test]
        public void CatchPressedTooEarly_Hits()
        {
            _throws.Launch(Can, Thrower, 10.0);
            _throws.OpenCatch(Target, 10.0);
            Assert.That(_throws.Resolve(Can, Target, true, false, 10.5), Is.EqualTo(ThrowContact.Hit));
        }

        [Test]
        public void FullHands_CannotCatch_AndGetHit()
        {
            _throws.Launch(Can, Thrower, 10.0);
            _throws.OpenCatch(Target, 10.1);
            Assert.That(_throws.Resolve(Can, Target, handsEmpty: false, playerIsStaggered: false, now: 10.2), Is.EqualTo(ThrowContact.Hit));
        }

        [Test]
        public void StaggeredPlayer_IsNotHitAgain_CanFliesOn()
        {
            _throws.Launch(Can, Thrower, 10.0);
            Assert.That(_throws.Resolve(Can, Target, true, playerIsStaggered: true, now: 10.2), Is.EqualTo(ThrowContact.None));
            Assert.That(_throws.IsInFlight(Can), Is.True);
        }

        [Test]
        public void Thrower_IsNotHitRightAfterThrowing_ButLater()
        {
            _throws.Launch(Can, Thrower, 10.0);
            Assert.That(_throws.Resolve(Can, Thrower, true, false, 10.1), Is.EqualTo(ThrowContact.None));
            Assert.That(_throws.Resolve(Can, Thrower, true, false, 10.4), Is.EqualTo(ThrowContact.Hit), "a can bouncing back hits its thrower");
        }

        [Test]
        public void MissedCatch_CannotBeRetriedDuringCooldown()
        {
            Assert.That(_throws.OpenCatch(Target, 10.0), Is.True);
            Assert.That(_throws.OpenCatch(Target, 10.5), Is.False, "mashing the button does not keep the catch open");
            Assert.That(_throws.IsCatching(Target, 10.5), Is.False);
            Assert.That(_throws.OpenCatch(Target, 10.7), Is.True);
            Assert.That(_throws.IsCatching(Target, 10.8), Is.True);
        }

        [Test]
        public void SuccessfulCatch_AllowsTheNextCatchRightAway()
        {
            _throws.Launch(Can, Thrower, 10.0);
            _throws.OpenCatch(Target, 10.1);
            _throws.Resolve(Can, Target, true, false, 10.2);
            Assert.That(_throws.IsCatching(Target, 10.25), Is.False, "one press catches one can");
            Assert.That(_throws.OpenCatch(Target, 10.3), Is.True);
        }

        [Test]
        public void Flight_TimesOut()
        {
            _throws.Launch(Can, Thrower, 10.0);
            Assert.That(_throws.HasTimedOut(Can, 11.4), Is.False);
            Assert.That(_throws.HasTimedOut(Can, 11.5), Is.True);
        }
    }

    public class ThrowArcTests
    {
        [Test]
        public void WithoutDamping_MatchesTheClosedForm()
        {
            Assert.That(ThrowArc.Displacement(7f, 0f, 0f, 0.5f), Is.EqualTo(3.5f).Within(1e-4f));
            Assert.That(ThrowArc.Displacement(2f, -9.81f, 0f, 0.5f), Is.EqualTo(1f - 0.5f * 9.81f * 0.25f).Within(1e-4f));
        }

        [Test]
        public void TinyDamping_IsCloseToNoDamping()
        {
            Assert.That(ThrowArc.Displacement(7f, -9.81f, 0.001f, 0.6f), Is.EqualTo(ThrowArc.Displacement(7f, -9.81f, 0f, 0.6f)).Within(0.01f));
        }

        [Test]
        public void Damping_ShortensTheThrow()
        {
            Assert.That(ThrowArc.Displacement(7f, 0f, 0.3f, 0.6f), Is.LessThan(4.2f).And.GreaterThan(3.5f));
        }

        [Test]
        public void LandingTime_WithoutDamping_SolvesTheQuadratic()
        {
            // 0.55 + 2t - 4.905t^2 = 0
            var expected = (2f + System.MathF.Sqrt(4f + 4f * 4.905f * 0.55f)) / (2f * 4.905f);
            Assert.That(ThrowArc.LandingTime(2f, 0.55f, 9.81f, 0f), Is.EqualTo(expected).Within(1e-3f));
        }

        [TestCase(1.6f, 0f, 0f, 0.9f)]
        [TestCase(1.6f, 0f, 0.4f, 0.9f)]
        [TestCase(0.7f, -9.81f, 0.4f, 0.9f)]
        [TestCase(-0.3f, -9.81f, 0f, 0.5f)]
        public void StartSpeed_CoversTheDistanceInTheGivenTime(float distance, float acceleration, float damping, float time)
        {
            var speed = ThrowArc.StartSpeed(distance, acceleration, damping, time);
            Assert.That(ThrowArc.Displacement(speed, acceleration, damping, time), Is.EqualTo(distance).Within(1e-3f));
        }

        [Test]
        public void LandingTime_FromTheFloorWithoutLift_IsImmediate()
        {
            Assert.That(ThrowArc.LandingTime(0f, 0f, 9.81f, 0f), Is.LessThan(0.03f));
        }
    }
}
