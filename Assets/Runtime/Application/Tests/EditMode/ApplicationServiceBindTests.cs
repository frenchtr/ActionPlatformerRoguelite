using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Application
{
    public class ApplicationServiceBindTests
    {
        private ApplicationService service;

        [SetUp]
        public void SetUp()
        {
            this.service = ScriptableObject.CreateInstance<ApplicationService>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(this.service);
            Time.timeScale = 1f;
        }

        [Test]
        public void NestedPorts_AreNullUntilAssignedInAsset()
        {
            Assert.IsNull(this.service.SignalBus);
            Assert.IsNull(this.service.Audio);
            Assert.IsNull(this.service.Time);
            Assert.IsNull(this.service.RunSession);
            Assert.IsNull(this.service.MetaProgression);
        }

        [Test]
        public void InitializeAndDispose_DoNotThrow_WhenNestedPortsNull()
        {
            Assert.DoesNotThrow(() => this.service.Initialize());
            Assert.DoesNotThrow(() => this.service.Dispose());
        }
    }
}
