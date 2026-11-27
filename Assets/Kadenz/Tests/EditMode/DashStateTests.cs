using Kadenz.Core;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    public class DashStateTests
    {
        private const float Duration = 0.2f;
        private const float Cooldown = 1.5f;

        private DashState _dash;

        [SetUp]
        public void SetUp() => _dash = new DashState(new DashConfig(Duration, Cooldown));

        [Test]
        public void FreshDash_CanStart()
        {
            Assert.That(_dash.TryStart(10.0), Is.True);
            Assert.That(_dash.IsActive(10.0), Is.True);
        }

        [Test]
        public void Dash_IsActiveForItsDuration()
        {
            _dash.TryStart(10.0);

            Assert.That(_dash.IsActive(10.0 + Duration - 0.01), Is.True);
            Assert.That(_dash.IsActive(10.0 + Duration + 0.01), Is.False);
        }

        [Test]
        public void SecondDash_DuringCooldown_IsRefused()
        {
            _dash.TryStart(10.0);

            Assert.That(_dash.TryStart(10.0 + Cooldown - 0.1), Is.False);
        }

        [Test]
        public void SecondDash_AfterCooldown_IsAllowed()
        {
            _dash.TryStart(10.0);

            Assert.That(_dash.TryStart(10.0 + Cooldown), Is.True);
        }

        [Test]
        public void Tolerance_AcceptsSlightlyEarlyRequest()
        {
            _dash.TryStart(10.0);

            Assert.That(_dash.TryStart(10.0 + Cooldown - 0.05, tolerance: 0.1f), Is.True);
        }

        [Test]
        public void Readiness_GoesFromZeroToOne()
        {
            _dash.TryStart(10.0);

            Assert.That(_dash.Readiness(10.0), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(_dash.Readiness(10.0 + Cooldown * 0.5), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(_dash.Readiness(10.0 + Cooldown * 2), Is.EqualTo(1f));
            Assert.That(_dash.CooldownRemaining(10.0 + 0.5), Is.EqualTo(Cooldown - 0.5f).Within(1e-4f));
        }

        [Test]
        public void Cancel_EndsDashButKeepsCooldown()
        {
            _dash.TryStart(10.0);
            _dash.Cancel(10.05);

            Assert.That(_dash.IsActive(10.06), Is.False);
            Assert.That(_dash.CanDash(10.5), Is.False);
        }

        [Test]
        public void Revert_ForgetsTheDash()
        {
            _dash.TryStart(10.0);
            _dash.Revert();

            Assert.That(_dash.IsActive(10.01), Is.False);
            Assert.That(_dash.CanDash(10.01), Is.True);
        }
    }
}
