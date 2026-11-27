using Kadenz.Core;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    /// <summary>The rules together: a bump that carries someone out of a zone frees it and cancels the countdown.</summary>
    public class BumpOutOfZoneTests
    {
        private const ulong Pilot = 1;
        private const ulong Engineer = 2;
        private const ulong Bully = 3;

        private static readonly BumpConfig Bump = new BumpConfig(impulse: 9f, staggerDuration: 0.5f, radius: 0.85f);

        [Test]
        public void ZoneArea_ContainsItsSquare()
        {
            var zone = new ZoneArea(new Vec2(4f, 0f), 2f);

            Assert.That(zone.Contains(new Vec2(4f, 0f)), Is.True);
            Assert.That(zone.Contains(new Vec2(4.99f, 0.99f)), Is.True);
            Assert.That(zone.Contains(new Vec2(5.01f, 0f)), Is.False);
            Assert.That(zone.Contains(new Vec2(4f, -1.01f)), Is.False);
        }

        [Test]
        public void BumpFromZoneCentre_CarriesTargetOut()
        {
            var zone = new ZoneArea(new Vec2(4f, 0f), 2f);
            var target = zone.Center;

            BumpResolver.TryResolve(target - new Vec2(0.6f, 0f), new Vec2(1f, 0f), target, false, Bump, out var result);
            var landing = target + result.ToKnockback().TotalDisplacement;

            Assert.That(zone.Contains(landing), Is.False);
        }

        [Test]
        public void BumpOutOfZone_FreesZoneAndCancelsCountdown()
        {
            var slots = new RoleSlots();
            var flow = new HubFlow(slots, new HubFlowConfig(2f, 6f));
            var pilotZone = new ZoneArea(new Vec2(4f, 0f), 2f);
            var pilotPosition = pilotZone.Center;

            slots.Enter(Pilot, Role.Pilot);
            slots.Enter(Engineer, Role.Engineer);
            flow.Tick(0f);
            flow.Tick(1f);
            Assert.That(flow.State, Is.EqualTo(FlowState.Counting));

            BumpResolver.TryResolve(pilotPosition - new Vec2(0.6f, 0f), new Vec2(1f, 0f), pilotPosition, false, Bump, out var bump);
            pilotPosition += bump.ToKnockback().TotalDisplacement;
            if (!pilotZone.Contains(pilotPosition)) slots.Exit(Pilot, Role.Pilot);

            Assert.That(slots.OccupantOf(Role.Pilot), Is.Null);
            Assert.That(flow.State, Is.EqualTo(FlowState.Idle));
        }

        [Test]
        public void BullyEnteringFreedZone_TakesRole()
        {
            var slots = new RoleSlots();
            slots.Enter(Pilot, Role.Pilot);

            slots.Exit(Pilot, Role.Pilot);
            slots.Enter(Bully, Role.Pilot);

            Assert.That(slots.OccupantOf(Role.Pilot), Is.EqualTo(Bully));
        }
    }
}
