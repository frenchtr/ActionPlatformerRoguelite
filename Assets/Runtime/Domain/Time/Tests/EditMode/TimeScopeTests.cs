using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Timing.Tests.EditMode
{
    public class TimeScopeTests
    {
        private TimeClock clock;

        [SetUp]
        public void SetUp()
        {
            this.clock = new TimeClock();
            UnityEngine.Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            this.clock.Dispose();
            UnityEngine.Time.timeScale = 1f;
        }

        [Test]
        public void Adopt_OnComposedScope_Throws()
        {
            var composed = this.clock.CreateScope(1f);
            var value = 0f;
            var tween = Tween.Custom(0f, 1f, duration: 1f, onValueChange: next => value = next);

            Assert.Throws<System.InvalidOperationException>(() => composed.Adopt(tween));
            Assert.AreEqual(1f, UnityEngine.Time.timeScale);

            tween.Stop();
        }

        [Test]
        public void LocalScope_DoesNotChangeTimeScale()
        {
            var local = this.clock.CreateLocalScope(0f);

            Assert.AreEqual(0f, local.Scale);
            Assert.AreEqual(1f, this.clock.Scale);
            Assert.AreEqual(1f, UnityEngine.Time.timeScale);
        }

        [Test]
        public void LocalScope_SetsTweenSpeed_AndRestoresIt()
        {
            var value = 0f;
            var tween = Tween.Custom(0f, 1f, duration: 1f, onValueChange: next => value = next);
            tween.timeScale = 3f;
            var local = this.clock.CreateLocalScope(0.25f);

            local.Adopt(tween);
            Assert.AreEqual(0.25f, tween.timeScale);

            local.SetScale(2f);
            Assert.AreEqual(2f, tween.timeScale);
            Assert.AreEqual(1f, UnityEngine.Time.timeScale);

            local.Dispose();
            Assert.AreEqual(3f, tween.timeScale);
            tween.Stop();
        }

        [Test]
        public void LocalScope_SetsDirectorSpeed_AndRestoresIt()
        {
            var root = new GameObject("director-host");
            var director = root.AddComponent<PlayableDirector>();
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            director.playableAsset = timeline;
            director.Play();

            Assert.IsTrue(director.playableGraph.IsValid());
            Assert.Greater(director.playableGraph.GetRootPlayableCount(), 0);
            director.playableGraph.GetRootPlayable(0).SetSpeed(4d);

            var local = this.clock.CreateLocalScope(0.5f);
            local.Adopt(director);
            Assert.AreEqual(0.5d, director.playableGraph.GetRootPlayable(0).GetSpeed());
            Assert.AreEqual(1f, UnityEngine.Time.timeScale);

            local.Dispose();
            Assert.AreEqual(4d, director.playableGraph.GetRootPlayable(0).GetSpeed());

            director.Stop();
            Object.DestroyImmediate(timeline);
            Object.DestroyImmediate(root);
        }
    }
}
