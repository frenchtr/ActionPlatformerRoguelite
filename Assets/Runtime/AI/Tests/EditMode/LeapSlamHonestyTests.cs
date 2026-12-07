using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class LeapSlamHonestyTests
    {
        [Test]
        public void ArcDuration_StaysInsideTheTelegraph()
        {
            Assert.That(LeapSlamTiming.ArcDuration(0.55f, 0.9f), Is.EqualTo(0.55f).Within(0.0001f));
            Assert.That(LeapSlamTiming.ArcDuration(0.55f, 0.4f), Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(LeapSlamTiming.ArcDuration(0.55f, 0.585f), Is.EqualTo(0.55f).Within(0.0001f));
        }

        [Test]
        public void ShouldLaunch_OnlyWhenRemainingReachesTheArc()
        {
            Assert.That(LeapSlamTiming.ShouldLaunch(false, 0.56f, 0.55f), Is.False);
            Assert.That(LeapSlamTiming.ShouldLaunch(false, 0.55f, 0.55f), Is.True);
            Assert.That(LeapSlamTiming.ShouldLaunch(true, 0.2f, 0.55f), Is.False);
            Assert.That(LeapSlamTiming.ShouldLaunch(false, 0.2f, 0f), Is.False);
        }

        [Test]
        public void ShouldTrackLanding_StopsOnceTheArcHasLaunched()
        {
            Assert.That(LeapSlamTiming.ShouldTrackLanding(false, true), Is.True);
            Assert.That(LeapSlamTiming.ShouldTrackLanding(false, false), Is.False);
            Assert.That(LeapSlamTiming.ShouldTrackLanding(true, true), Is.False);
        }

        [Test]
        public void Telegraph_EndsOnTheLanding_AndKeepsTheDefenseWindowInsideIt()
        {
            var leap = CreateLeap();
            try
            {
                Assert.That(leap.Begin(), Is.True);
                Assert.That(leap.ScheduledTelegraphDuration, Is.EqualTo(0.9f).Within(0.0001f));
                Assert.That(leap.ScheduledArcDuration, Is.EqualTo(0.55f).Within(0.0001f));
                Assert.That(leap.ArcLaunched, Is.False);
                Assert.That(leap.IsInPreImpactDefenseWindow, Is.False);

                var guard = 0;
                while (!leap.ArcLaunched && guard++ < 200)
                {
                    leap.Tick(0.01f);
                }

                Assert.That(leap.ArcLaunched, Is.True);
                Assert.That(leap.LaunchedArcDuration, Is.EqualTo(leap.ScheduledArcDuration).Within(0.02f));
                Assert.That(leap.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
                Assert.That(leap.IsInPreImpactDefenseWindow, Is.False);
                Assert.That(leap.LandingHits, Is.EqualTo(0));

                var launchedDuration = leap.LaunchedArcDuration;
                guard = 0;
                while (!leap.IsInPreImpactDefenseWindow && guard++ < 200)
                {
                    leap.Tick(0.01f);
                }

                Assert.That(leap.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
                Assert.That(leap.ArcLaunched, Is.True);
                Assert.That(leap.LaunchedArcDuration, Is.EqualTo(launchedDuration).Within(0.0001f));
                Assert.That(leap.LandingHits, Is.EqualTo(0));

                var sawLandingOnActive = false;
                guard = 0;
                while (leap.Phase != AttackExecutionPhase.Recovery && guard++ < 200)
                {
                    leap.Tick(0.01f);
                    if (leap.Phase == AttackExecutionPhase.Active)
                    {
                        sawLandingOnActive = leap.LandingHits == 1;
                    }
                }

                Assert.That(sawLandingOnActive, Is.True);
                Assert.That(leap.LandingHits, Is.EqualTo(1));
                Assert.That(leap.IsInPreImpactDefenseWindow, Is.False);

                guard = 0;
                while (leap.IsRunning && guard++ < 200)
                {
                    leap.Tick(0.05f);
                }

                Assert.That(leap.LandingHits, Is.EqualTo(1));
                Assert.That(leap.Phase, Is.EqualTo(AttackExecutionPhase.Idle));
            }
            finally
            {
                DestroyLeap(leap);
            }
        }

        [Test]
        public void LandingMarker_StaysWhereTheBodyWillLand()
        {
            var leap = CreateLeap();
            var marker = new RecordingIndicator();
            try
            {
                Assert.That(leap.Begin(), Is.True);
                leap.AssignIndicator(marker);

                var guard = 0;
                while (!leap.ArcLaunched && guard++ < 200)
                {
                    leap.Tick(0.01f);
                }

                var landing = leap.LandingCenter;
                Assert.That(marker.LastMove, Is.EqualTo(landing));

                leap.transform.position += new Vector3(4f, 3f, 0f);
                leap.Tick(0.01f);
                leap.PinLandingMarker();

                Assert.That(leap.LandingCenter, Is.EqualTo(landing));
                Assert.That(marker.LastMove, Is.EqualTo(landing));
                Assert.That(marker.MoveCount, Is.GreaterThan(1));
            }
            finally
            {
                DestroyLeap(leap);
            }
        }

        [Test]
        public void DeflectDuringTheTelegraphTail_SkipsTheLandingHit()
        {
            var leap = CreateLeap();
            try
            {
                Assert.That(leap.Begin(), Is.True);

                var guard = 0;
                while (!leap.IsInPreImpactDefenseWindow && guard++ < 200)
                {
                    leap.Tick(0.01f);
                }

                Assert.That(leap.ArcLaunched, Is.True);
                Assert.That(leap.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
                Assert.That(leap.LandingHits, Is.EqualTo(0));
                Assert.That(leap.TryDeflect(leap), Is.True);
                Assert.That(leap.IsRunning, Is.False);
                Assert.That(leap.ArcLaunched, Is.False);

                leap.Tick(2f);
                Assert.That(leap.LandingHits, Is.EqualTo(0));
                Assert.That(leap.Phase, Is.EqualTo(AttackExecutionPhase.Idle));
            }
            finally
            {
                DestroyLeap(leap);
            }
        }

        private static LeapSlamBehaviour CreateLeap()
        {
            var go = new GameObject("LeapSlamHonesty");
            go.SetActive(false);
            var leap = go.AddComponent<LeapSlamBehaviour>();
            go.SetActive(true);
            return leap;
        }

        private static void DestroyLeap(LeapSlamBehaviour leap)
        {
            if (leap != null)
            {
                Object.DestroyImmediate(leap.gameObject);
            }
        }

        private sealed class RecordingIndicator : IAttackIndicator
        {
            public Vector3 LastMove;

            public int MoveCount;

            public bool IsShowing => true;

            public float Progress => 0f;

            public void Show(
                Vector3 worldCenter,
                Vector3 size,
                float telegraphDuration,
                AttackIndicatorOrigin origin = AttackIndicatorOrigin.Center,
                float defenseWindowDuration = 0f)
            {
            }

            public void SetDefenseWindowOpen(bool open)
            {
            }

            public void UpdateLayout(Vector3 worldCenter, Vector3 size)
            {
            }

            public void MoveTo(Vector3 worldCenter)
            {
                this.LastMove = worldCenter;
                this.MoveCount++;
            }

            public void HoldAtFullSize()
            {
            }

            public void PlayImpactAndHide()
            {
            }

            public void Hide()
            {
            }
        }
    }
}
