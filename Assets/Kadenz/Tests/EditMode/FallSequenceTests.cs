using Kadenz.Core;
using NUnit.Framework;

namespace Kadenz.Tests.EditMode
{
    public class FallSequenceTests
    {
        private const float Step = 1f / 60f;
        private static readonly FallConfig Config = new FallConfig(0.7f, 0.25f, 0.15f, 0.3f);

        private FallSequence _fall;

        [SetUp]
        public void SetUp()
        {
            _fall = new FallSequence(Config);
            _fall.Start();
        }

        [Test]
        public void WholeSequence_TakesLessThanTwoSeconds()
        {
            Assert.That(Config.TotalTime, Is.LessThan(2f));
            var time = 0f;
            while (_fall.IsActive && time < 5f)
            {
                _fall.Tick(Step);
                time += Step;
            }
            Assert.That(time, Is.LessThan(2f));
        }

        [Test]
        public void Teleport_HappensExactlyOnce_WhileInvisibleAndBlack()
        {
            var teleports = 0;
            while (_fall.IsActive)
            {
                var frame = _fall.Tick(Step);
                if (!frame.TeleportNow) continue;
                teleports++;
                Assert.That(frame.BodyScale, Is.EqualTo(0f));
                Assert.That(frame.FadeAlpha, Is.EqualTo(1f).Within(1e-4f));
            }
            Assert.That(teleports, Is.EqualTo(1));
        }

        [Test]
        public void Body_ShrinksBeforeTeleport()
        {
            var early = _fall.Tick(0.1f);
            var later = _fall.Tick(0.4f);
            Assert.That(early.BodyScale, Is.LessThan(1f));
            Assert.That(later.BodyScale, Is.LessThan(early.BodyScale));
            Assert.That(early.FadeAlpha, Is.EqualTo(0f));
        }

        [Test]
        public void Finished_RestoresScaleAndClearScreen()
        {
            var frame = _fall.Tick(Config.TotalTime + 0.01f);
            Assert.That(frame.Finished, Is.True);
            Assert.That(frame.BodyScale, Is.EqualTo(1f));
            Assert.That(frame.FadeAlpha, Is.EqualTo(0f));
            Assert.That(_fall.IsActive, Is.False);
        }

        [Test]
        public void LargeFrame_StillTeleports()
        {
            var frame = _fall.Tick(Config.TotalTime + 1f);
            Assert.That(frame.TeleportNow, Is.True);
            Assert.That(frame.Finished, Is.True);
        }
    }
}
