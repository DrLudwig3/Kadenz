using Kadenz.Core;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    public class DispenserTests
    {
        private const float Cooldown = 0.6f;
        private const int Max = 3;

        private Dispenser _dispenser;

        [SetUp]
        public void SetUp() => _dispenser = new Dispenser(new DispenserConfig(Cooldown, Max));

        [Test]
        public void FirstUse_Dispenses()
        {
            Assert.That(_dispenser.TryDispense(10.0, out var evict), Is.True);
            Assert.That(evict, Is.False);
            Assert.That(_dispenser.LiveItems, Is.EqualTo(1));
        }

        [Test]
        public void UseDuringCooldown_IsRefused_AfterwardsAllowed()
        {
            _dispenser.TryDispense(10.0, out _);
            Assert.That(_dispenser.TryDispense(10.0 + Cooldown - 0.05, out _), Is.False);
            Assert.That(_dispenser.TryDispense(10.0 + Cooldown + 0.05, out _), Is.True);
            Assert.That(_dispenser.LiveItems, Is.EqualTo(2));
        }

        [Test]
        public void AtCap_EvictsOldest_CountStaysAtCap()
        {
            var now = 0.0;
            for (var i = 0; i < Max; i++, now += 1.0) _dispenser.TryDispense(now, out _);

            Assert.That(_dispenser.TryDispense(now, out var evict), Is.True);
            Assert.That(evict, Is.True);
            Assert.That(_dispenser.LiveItems, Is.EqualTo(Max));
        }

        [Test]
        public void RemovedItem_FreesSlot()
        {
            var now = 0.0;
            for (var i = 0; i < Max; i++, now += 1.0) _dispenser.TryDispense(now, out _);
            _dispenser.OnItemRemoved();

            Assert.That(_dispenser.TryDispense(now, out var evict), Is.True);
            Assert.That(evict, Is.False);
        }

        [Test]
        public void Remove_NeverGoesNegative()
        {
            _dispenser.OnItemRemoved();
            Assert.That(_dispenser.LiveItems, Is.EqualTo(0));
        }
    }
}
