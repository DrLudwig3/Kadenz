using Kadenz.Core;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    public class BumpResolverTests
    {
        private static readonly BumpConfig Config = new BumpConfig(impulse: 9f, staggerDuration: 0.5f, radius: 0.85f);

        [Test]
        public void TargetAheadWithinRadius_IsBumped()
        {
            var hit = BumpResolver.TryResolve(
                new Vec2(0f, 0f), new Vec2(1f, 0f), new Vec2(0.7f, 0f), false, Config, out var result);

            Assert.That(hit, Is.True);
            Assert.That(result.Speed, Is.EqualTo(9f));
            Assert.That(result.StaggerDuration, Is.EqualTo(0.5f));
        }

        [Test]
        public void HeadOnBump_PushesAlongDashDirection()
        {
            BumpResolver.TryResolve(new Vec2(0f, 0f), new Vec2(1f, 0f), new Vec2(0.7f, 0f), false, Config, out var result);

            Assert.That(result.Direction.X, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(result.Direction.Z, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void GlancingBump_PushesBetweenDashAndContactDirection()
        {
            BumpResolver.TryResolve(new Vec2(0f, 0f), new Vec2(1f, 0f), new Vec2(0.5f, 0.5f), false, Config, out var result);

            Assert.That(result.Direction.X, Is.GreaterThan(0.8f));
            Assert.That(result.Direction.Z, Is.GreaterThan(0.2f));
            Assert.That(result.Direction.Length, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void TargetOutOfRadius_IsNotBumped()
        {
            var hit = BumpResolver.TryResolve(new Vec2(0f, 0f), new Vec2(1f, 0f), new Vec2(1f, 0f), false, Config, out _);

            Assert.That(hit, Is.False);
        }

        [Test]
        public void TargetBehindDasher_IsNotBumped()
        {
            var hit = BumpResolver.TryResolve(new Vec2(0f, 0f), new Vec2(1f, 0f), new Vec2(-0.5f, 0f), false, Config, out _);

            Assert.That(hit, Is.False);
        }

        [Test]
        public void StaggeredTarget_IsNotBumpedAgain()
        {
            var hit = BumpResolver.TryResolve(new Vec2(0f, 0f), new Vec2(1f, 0f), new Vec2(0.5f, 0f), true, Config, out _);

            Assert.That(hit, Is.False);
        }

        [Test]
        public void SamePosition_FallsBackToDashDirection()
        {
            var hit = BumpResolver.TryResolve(new Vec2(1f, 1f), new Vec2(0f, -2f), new Vec2(1f, 1f), false, Config, out var result);

            Assert.That(hit, Is.True);
            Assert.That(result.Direction.Z, Is.EqualTo(-1f).Within(1e-4f));
        }

        [Test]
        public void SweptDash_HitsTargetItPassedBetweenChecks()
        {
            // At a low frame rate the dasher jumps from x=0 to x=2 in one step, past a target at x=1.
            var hit = BumpResolver.TryResolveSwept(
                new Vec2(0f, 0f), new Vec2(2f, 0f), new Vec2(1f, 0f), new Vec2(1f, 0.3f), false, Config, out var result);

            Assert.That(hit, Is.True);
            Assert.That(result.Direction.X, Is.GreaterThan(0.5f));
            Assert.That(result.Direction.Z, Is.GreaterThan(0f));
        }

        [Test]
        public void SweptDash_MissesTargetFarFromPath()
        {
            var hit = BumpResolver.TryResolveSwept(
                new Vec2(0f, 0f), new Vec2(2f, 0f), new Vec2(1f, 0f), new Vec2(1f, 1.2f), false, Config, out _);

            Assert.That(hit, Is.False);
        }

        [Test]
        public void SweptDash_IgnoresTargetBehindStart()
        {
            var hit = BumpResolver.TryResolveSwept(
                new Vec2(0f, 0f), new Vec2(2f, 0f), new Vec2(1f, 0f), new Vec2(-0.3f, 0f), false, Config, out _);

            Assert.That(hit, Is.False);
        }

        [Test]
        public void Knockback_DecaysToZeroOverStagger()
        {
            var knockback = new Knockback(new Vec2(9f, 0f), 0.5f);

            Assert.That(knockback.VelocityAt(0f).X, Is.EqualTo(9f));
            Assert.That(knockback.VelocityAt(0.25f).X, Is.EqualTo(4.5f).Within(1e-4f));
            Assert.That(knockback.VelocityAt(0.5f).X, Is.Zero);
            Assert.That(knockback.IsActive(0.49f), Is.True);
            Assert.That(knockback.IsActive(0.5f), Is.False);
            Assert.That(knockback.TotalDisplacement.X, Is.EqualTo(2.25f).Within(1e-4f));
        }
    }
}
