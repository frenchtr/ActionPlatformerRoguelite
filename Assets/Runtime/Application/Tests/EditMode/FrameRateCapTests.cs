using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Application
{
    public class FrameRateCapTests
    {
        private int previousTargetFrameRate;
        private int previousVSyncCount;

        [SetUp]
        public void SetUp()
        {
            this.previousTargetFrameRate = UnityEngine.Application.targetFrameRate;
            this.previousVSyncCount = QualitySettings.vSyncCount;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Application.targetFrameRate = this.previousTargetFrameRate;
            QualitySettings.vSyncCount = this.previousVSyncCount;
        }

        [Test]
        public void Apply_CapsTargetFrameRateAtSixtyAndLeavesVSyncOff()
        {
            UnityEngine.Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1;

            FrameRateCap.Apply();

            Assert.That(UnityEngine.Application.targetFrameRate, Is.EqualTo(FrameRateCap.TargetFrameRate));
            Assert.That(QualitySettings.vSyncCount, Is.EqualTo(0));
        }

        [Test]
        public void ProjectFixedTimestep_IsSixtyHertz()
        {
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(1f / 60f).Within(0.0001f));
        }
    }
}
