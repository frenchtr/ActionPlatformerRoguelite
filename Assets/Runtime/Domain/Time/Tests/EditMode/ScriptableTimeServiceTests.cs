using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Timing.Tests.EditMode
{
    public class ScriptableTimeServiceTests
    {
        private ScriptableTimeService service;

        [SetUp]
        public void SetUp()
        {
            this.service = ScriptableObject.CreateInstance<ScriptableTimeService>();
        }

        [TearDown]
        public void TearDown()
        {
            this.service.Dispose();
            Object.DestroyImmediate(this.service);
            UnityEngine.Time.timeScale = 1f;
        }

        [Test]
        public void Initialize_ForwardsToALiveClock_AndDisposeRestoresTimeScale()
        {
            this.service.Initialize();

            Assert.IsNotNull(this.service.Gameplay);
            var scope = this.service.Gameplay.CreateScope(0.5f);
            Assert.AreEqual(0.5f, this.service.Gameplay.Scale);
            Assert.AreEqual(0.5f, UnityEngine.Time.timeScale);

            this.service.Dispose();

            Assert.IsNull(this.service.Gameplay);
            Assert.AreEqual(1f, UnityEngine.Time.timeScale);
            Assert.DoesNotThrow(() => scope.Dispose());
        }
    }
}
