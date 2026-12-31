using System.Collections;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode.Application
{
    public class FrameRateCapPlayModeTests
    {
        [UnityTest]
        public IEnumerator Boot_CapsTargetFrameRateAtSixtyAndKeepsSixtyHertzPhysics()
        {
            yield return null;

            Assert.That(UnityEngine.Application.targetFrameRate, Is.EqualTo(FrameRateCap.TargetFrameRate));
            Assert.That(QualitySettings.vSyncCount, Is.EqualTo(0));
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(1f / 60f).Within(0.0001f));
        }
    }
}
