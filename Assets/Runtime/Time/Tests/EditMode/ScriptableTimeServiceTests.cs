using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing.Tests.EditMode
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
            Time.timeScale = 1f;
        }

        [Test]
        public void Initialize_ForwardsToALiveClock_AndDisposeRestoresTimeScale()
        {
            this.service.Initialize();

            Assert.IsNotNull(this.service.Gameplay);
            var scope = this.service.Gameplay.CreateScope(0.5f);
            Assert.AreEqual(0.5f, this.service.Gameplay.Scale);
            Assert.AreEqual(0.5f, Time.timeScale);

            this.service.Dispose();

            Assert.IsNull(this.service.Gameplay);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.DoesNotThrow(() => scope.Dispose());
        }
    }
}
