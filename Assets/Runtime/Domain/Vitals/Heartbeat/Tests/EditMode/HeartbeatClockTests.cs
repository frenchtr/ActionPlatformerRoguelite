using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Heartbeat;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class HeartbeatClockTests
    {
        private const float Gap = 0.25f;

        private const float Rest = 0.5f;

        private HeartbeatClock clock;

        private List<HeartbeatPulse> beats;

        private AnimationCurve audible;

        private AnimationCurve silent;

        private AnimationCurve gap;

        private AnimationCurve rest;

        [SetUp]
        public void SetUp()
        {
            this.clock = new HeartbeatClock();
            this.beats = new List<HeartbeatPulse>();
            this.audible = AnimationCurve.Constant(0f, 1f, 0.6f);
            this.silent = AnimationCurve.Constant(0f, 1f, 0f);
            this.gap = AnimationCurve.Constant(0f, 1f, Gap);
            this.rest = AnimationCurve.Constant(0f, 1f, Rest);
        }

        [Test]
        public void Tick_WhileSilent_EmitsNothing()
        {
            this.Tick(5f, this.silent);

            Assert.That(this.beats, Is.Empty);
        }

        [Test]
        public void Tick_WhenAudible_StartsWithInImmediately()
        {
            this.Tick(0f, this.audible);

            Assert.That(this.beats, Has.Count.EqualTo(1));
            Assert.That(this.beats[0].Beat, Is.EqualTo(HeartbeatBeat.In));
            Assert.That(this.beats[0].Volume, Is.EqualTo(0.6f).Within(0.0001f));
        }

        [Test]
        public void Tick_AfterIn_WaitsForTheGapThenEmitsOut()
        {
            this.Tick(0f, this.audible);
            this.beats.Clear();

            this.Tick(Gap * 0.5f, this.audible);
            Assert.That(this.beats, Is.Empty);

            this.Tick(Gap * 0.5f, this.audible);
            Assert.That(this.beats, Has.Count.EqualTo(1));
            Assert.That(this.beats[0].Beat, Is.EqualTo(HeartbeatBeat.Out));
            Assert.That(this.beats[0].Volume, Is.EqualTo(0.6f).Within(0.0001f));
        }

        [Test]
        public void Tick_AfterOut_WaitsOutTheRestThenEmitsIn()
        {
            this.Tick(0f, this.audible);
            this.Tick(Gap, this.audible);
            this.beats.Clear();

            this.Tick(Rest * 0.5f, this.audible);
            Assert.That(this.beats, Is.Empty);

            this.Tick(Rest * 0.5f, this.audible);
            Assert.That(this.beats, Has.Count.EqualTo(1));
            Assert.That(this.beats[0].Beat, Is.EqualTo(HeartbeatBeat.In));
        }

        [Test]
        public void Tick_AcrossGapAndRest_EmitsOutThenIn()
        {
            this.Tick(0f, this.audible);
            this.beats.Clear();

            this.Tick(Gap + Rest, this.audible);

            Assert.That(this.beats, Has.Count.EqualTo(2));
            Assert.That(this.beats[0].Beat, Is.EqualTo(HeartbeatBeat.Out));
            Assert.That(this.beats[1].Beat, Is.EqualTo(HeartbeatBeat.In));
        }

        [Test]
        public void Tick_HealDuringTheGap_StillClosesWithOutThenIdles()
        {
            this.Tick(0f, this.audible);
            this.beats.Clear();

            this.Tick(Gap, this.silent);

            Assert.That(this.beats, Has.Count.EqualTo(1));
            Assert.That(this.beats[0].Beat, Is.EqualTo(HeartbeatBeat.Out));
            Assert.That(this.beats[0].Volume, Is.EqualTo(0f).Within(0.0001f));

            this.beats.Clear();
            this.Tick(2f, this.silent);
            Assert.That(this.beats, Is.Empty);
        }

        [Test]
        public void Tick_HealDuringRest_DropsTheNextInUntilAudibleAgain()
        {
            this.Tick(0f, this.audible);
            this.Tick(Gap, this.audible);
            this.beats.Clear();

            this.Tick(0f, this.silent);
            this.Tick(0f, this.audible);

            Assert.That(this.beats, Has.Count.EqualTo(1));
            Assert.That(this.beats[0].Beat, Is.EqualTo(HeartbeatBeat.In));
        }

        [Test]
        public void Tick_NegativeDeltaDuringTheGap_DoesNotSkipToOut()
        {
            this.Tick(0f, this.audible);
            this.beats.Clear();

            this.Tick(-1f, this.audible);

            Assert.That(this.beats, Is.Empty);
        }

        [Test]
        public void Tick_ZeroLengthPhase_UsesTheMinimumDuration()
        {
            var zero = AnimationCurve.Constant(0f, 1f, 0f);
            this.Tick(0f, this.audible);
            this.beats.Clear();

            this.Tick(HeartbeatClock.MinimumPhaseSeconds, this.audible, zero, zero);

            Assert.That(this.beats, Has.Count.EqualTo(1));
            Assert.That(this.beats[0].Beat, Is.EqualTo(HeartbeatBeat.Out));
        }

        [Test]
        public void DefaultCurves_AreSilentAtHalfHealthAndFullAtEmpty()
        {
            var volume = HeartbeatCurves.VolumeByHealth();
            Assert.That(HeartbeatCurves.EvaluateVolume(volume, 0f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(HeartbeatCurves.EvaluateVolume(volume, 0.5f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(HeartbeatCurves.EvaluateVolume(volume, 1f), Is.EqualTo(0f).Within(0.0001f));

            var gapCurve = HeartbeatCurves.InToOutByHealth();
            Assert.That(gapCurve.Evaluate(0f), Is.InRange(0f, 1f));
            Assert.That(gapCurve.Evaluate(1f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(
                HeartbeatCurves.EvaluateSeconds(gapCurve, 0f, HeartbeatCurves.DefaultInToOutSeconds, 1f),
                Is.EqualTo(0.08f).Within(0.0001f));
            Assert.That(
                HeartbeatCurves.EvaluateSeconds(gapCurve, 1f, HeartbeatCurves.DefaultInToOutSeconds, 1f),
                Is.EqualTo(0.3f).Within(0.0001f));

            var restCurve = HeartbeatCurves.RestByHealth();
            Assert.That(restCurve.Evaluate(0f), Is.InRange(0f, 1f));
            Assert.That(restCurve.Evaluate(1f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(
                HeartbeatCurves.EvaluateSeconds(restCurve, 0f, HeartbeatCurves.DefaultRestSeconds, 1f),
                Is.EqualTo(0.24f).Within(0.0001f));
            Assert.That(
                HeartbeatCurves.EvaluateSeconds(restCurve, 1f, HeartbeatCurves.DefaultRestSeconds, 1f),
                Is.EqualTo(1.5f).Within(0.0001f));
        }

        [Test]
        public void EvaluateSeconds_ScalesTheNormalizedCurve()
        {
            var partial = AnimationCurve.Constant(0f, 1f, 0.16f);

            Assert.That(HeartbeatCurves.EvaluateSeconds(partial, 0f, 1.5f, 9f), Is.EqualTo(0.24f).Within(0.0001f));
        }

        [Test]
        public void EvaluateSeconds_ClampsTheCurveAtOne()
        {
            var over = AnimationCurve.Constant(0f, 1f, 4f);

            Assert.That(HeartbeatCurves.EvaluateSeconds(over, 0f, 1.5f, 9f), Is.EqualTo(1.5f).Within(0.0001f));
        }

        [Test]
        public void EvaluateSeconds_MissingCurve_UsesTheFallbackSeconds()
        {
            Assert.That(HeartbeatCurves.EvaluateSeconds(null, 0f, 1.5f, 0.75f), Is.EqualTo(0.75f).Within(0.0001f));
        }

        [Test]
        public void Tick_NullBeatList_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => this.clock.Tick(1f, 0f, this.audible, this.gap, 1f, this.rest, 1f, null));
        }

        private void Tick(float deltaTime, AnimationCurve volume)
        {
            this.Tick(deltaTime, volume, this.gap, this.rest);
        }

        private void Tick(float deltaTime, AnimationCurve volume, AnimationCurve inToOut, AnimationCurve restDuration)
        {
            this.clock.Tick(deltaTime, healthPercentage: 0.2f, volume, inToOut, 1f, restDuration, 1f, this.beats);
        }
    }
}
