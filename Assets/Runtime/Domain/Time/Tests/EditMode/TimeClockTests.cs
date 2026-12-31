using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Timing.Tests.EditMode
{
    public class TimeClockTests
    {
        private TimeClock clock;

        [SetUp]
        public void SetUp()
        {
            this.clock = new TimeClock();
        }

        [TearDown]
        public void TearDown()
        {
            this.clock.Dispose();
            UnityEngine.Time.timeScale = 1f;
        }

        [Test]
        public void EmptyClock_ScaleIsOne()
        {
            Assert.AreEqual(1f, this.clock.Scale);
        }

        [Test]
        public void ComposedScopes_Multiply_AndMatchTimeScale()
        {
            var slow = this.clock.CreateScope(0.5f);
            var fast = this.clock.CreateScope(0.5f);

            Assert.AreEqual(0.25f, this.clock.Scale);
            Assert.AreEqual(0.25f, UnityEngine.Time.timeScale);

            fast.SetScale(2f);
            Assert.AreEqual(1f, this.clock.Scale);
            Assert.AreEqual(1f, UnityEngine.Time.timeScale);

            slow.Dispose();
            Assert.AreEqual(2f, this.clock.Scale);
            Assert.AreEqual(2f, UnityEngine.Time.timeScale);
        }

        [Test]
        public void SetScale_RejectsNegative_AndLeavesPreviousScale()
        {
            var scope = this.clock.CreateScope(0.5f);

            scope.SetScale(-1f);

            Assert.AreEqual(0.5f, scope.Scale);
            Assert.AreEqual(0.5f, this.clock.Scale);
            Assert.AreEqual(0.5f, UnityEngine.Time.timeScale);
        }

        [Test]
        public void Dispose_IsIdempotent_AndClockDisposeRestoresOne()
        {
            var scope = this.clock.CreateScope(0f);
            scope.Dispose();
            scope.Dispose();

            Assert.AreEqual(1f, this.clock.Scale);
            Assert.AreEqual(1f, UnityEngine.Time.timeScale);

            this.clock.CreateScope(0f);
            this.clock.Dispose();
            this.clock.Dispose();

            Assert.AreEqual(1f, UnityEngine.Time.timeScale);
        }

        [Test]
        public void ScaleWithout_OmitsTheExcludedScope()
        {
            var pause = this.clock.CreateScope(0f);
            this.clock.CreateScope(4f);
            this.clock.CreateScope(0.5f);

            Assert.AreEqual(0f, this.clock.Scale);
            Assert.AreEqual(2f, this.clock.ScaleWithout(pause));
        }
    }
}
