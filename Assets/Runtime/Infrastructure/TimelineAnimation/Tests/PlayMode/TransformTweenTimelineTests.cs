using System.Collections;
using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class TransformTweenTimelineTests
    {
        private GameObject root;
        private Transform target;
        private PlayableDirector director;
        private TimelineAsset timeline;

        [SetUp]
        public void SetUp()
        {
            this.root = new GameObject("TimelineAnimationTestRoot");
            this.target = new GameObject("AnimatedTarget").transform;
            this.target.SetParent(this.root.transform, false);
            this.target.localPosition = Vector3.zero;
            this.target.localRotation = Quaternion.identity;
            this.target.localScale = Vector3.one;

            this.director = this.root.AddComponent<PlayableDirector>();
            this.timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            this.director.playableAsset = this.timeline;
            this.director.timeUpdateMode = DirectorUpdateMode.Manual;
        }

        [TearDown]
        public void TearDown()
        {
            if (this.timeline != null)
            {
                Object.DestroyImmediate(this.timeline);
            }

            if (this.root != null)
            {
                Object.DestroyImmediate(this.root);
            }
        }

        [UnityTest]
        public IEnumerator SequentialPosition_EvaluatesDeterministically()
        {
            var track = this.timeline.CreateTrack<TransformTweenTrack>(null, "Position");
            this.director.SetGenericBinding(track, this.target);

            var clip = track.CreateDefaultClip();
            clip.start = 0.0;
            clip.duration = 1.0;
            var asset = (TransformTweenClip)clip.asset;
            asset.ConfigureForTests(
                TransformChannel.Position,
                Vector3.zero,
                new Vector3(10f, 0f, 0f),
                Ease.Linear);

            this.director.RebuildGraph();

            this.director.time = 0.0;
            this.director.Evaluate();
            Assert.That(this.target.localPosition.x, Is.EqualTo(0f).Within(0.05f));

            this.director.time = 0.5;
            this.director.Evaluate();
            Assert.That(this.target.localPosition.x, Is.EqualTo(5f).Within(0.05f));

            this.director.time = 1.0;
            this.director.Evaluate();
            Assert.That(this.target.localPosition.x, Is.EqualTo(10f).Within(0.05f));

            this.director.time = 0.25;
            this.director.Evaluate();
            Assert.That(this.target.localPosition.x, Is.EqualTo(2.5f).Within(0.05f));

            yield return null;
        }

        [UnityTest]
        public IEnumerator OverlappingOverrides_BlendTowardAverage()
        {
            var track = this.timeline.CreateTrack<TransformTweenTrack>(null, "Position");
            this.director.SetGenericBinding(track, this.target);

            var clipA = track.CreateDefaultClip();
            clipA.start = 0.0;
            clipA.duration = 2.0;
            ((TransformTweenClip)clipA.asset).ConfigureForTests(
                TransformChannel.Position,
                Vector3.zero,
                new Vector3(0f, 0f, 0f),
                Ease.Linear);

            var clipB = track.CreateDefaultClip();
            clipB.start = 0.0;
            clipB.duration = 2.0;
            ((TransformTweenClip)clipB.asset).ConfigureForTests(
                TransformChannel.Position,
                new Vector3(10f, 0f, 0f),
                new Vector3(10f, 0f, 0f),
                Ease.Linear);

            this.director.RebuildGraph();
            this.director.time = 1.0;
            this.director.Evaluate();

            Assert.That(this.target.localPosition.x, Is.EqualTo(5f).Within(0.1f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator CrossTrack_SameProperty_CombinesContributions()
        {
            var trackA = this.timeline.CreateTrack<TransformTweenTrack>(null, "PosA");
            var trackB = this.timeline.CreateTrack<TransformTweenTrack>(null, "PosB");
            this.director.SetGenericBinding(trackA, this.target);
            this.director.SetGenericBinding(trackB, this.target);

            var clipA = trackA.CreateDefaultClip();
            clipA.start = 0.0;
            clipA.duration = 1.0;
            ((TransformTweenClip)clipA.asset).ConfigureForTests(
                TransformChannel.Position,
                Vector3.zero,
                new Vector3(4f, 0f, 0f),
                Ease.Linear,
                ValueMode.Absolute,
                BlendMode.Override);

            var clipB = trackB.CreateDefaultClip();
            clipB.start = 0.0;
            clipB.duration = 1.0;
            ((TransformTweenClip)clipB.asset).ConfigureForTests(
                TransformChannel.Position,
                new Vector3(2f, 0f, 0f),
                new Vector3(2f, 0f, 0f),
                Ease.Linear,
                ValueMode.Relative,
                BlendMode.Additive);

            this.director.RebuildGraph();
            this.director.time = 1.0;
            this.director.Evaluate();

            // Override reaches 4, additive relative +2 => 6
            Assert.That(this.target.localPosition.x, Is.EqualTo(6f).Within(0.1f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MultipleTracks_DifferentChannels_DoNotInterfere()
        {
            var posTrack = this.timeline.CreateTrack<TransformTweenTrack>(null, "Pos");
            var scaleTrack = this.timeline.CreateTrack<TransformTweenTrack>(null, "Scale");
            this.director.SetGenericBinding(posTrack, this.target);
            this.director.SetGenericBinding(scaleTrack, this.target);

            var posClip = posTrack.CreateDefaultClip();
            posClip.start = 0.0;
            posClip.duration = 1.0;
            ((TransformTweenClip)posClip.asset).ConfigureForTests(
                TransformChannel.Position,
                Vector3.zero,
                new Vector3(3f, 0f, 0f),
                Ease.Linear);

            var scaleClip = scaleTrack.CreateDefaultClip();
            scaleClip.start = 0.0;
            scaleClip.duration = 1.0;
            ((TransformTweenClip)scaleClip.asset).ConfigureForTests(
                TransformChannel.Scale,
                Vector3.one,
                new Vector3(2f, 2f, 2f),
                Ease.Linear);

            this.director.RebuildGraph();
            this.director.time = 1.0;
            this.director.Evaluate();

            Assert.That(this.target.localPosition.x, Is.EqualTo(3f).Within(0.05f));
            Assert.That(this.target.localScale.x, Is.EqualTo(2f).Within(0.05f));
            Assert.That(this.target.localRotation, Is.EqualTo(Quaternion.identity));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ScrubOutsideClip_RestoresRestPose()
        {
            this.target.localPosition = new Vector3(1f, 2f, 3f);

            var track = this.timeline.CreateTrack<TransformTweenTrack>(null, "Position");
            this.director.SetGenericBinding(track, this.target);

            var clip = track.CreateDefaultClip();
            clip.start = 1.0;
            clip.duration = 1.0;
            ((TransformTweenClip)clip.asset).ConfigureForTests(
                TransformChannel.Position,
                Vector3.zero,
                new Vector3(10f, 0f, 0f),
                Ease.Linear);

            this.director.RebuildGraph();

            this.director.time = 1.5;
            this.director.Evaluate();
            Assert.That(this.target.localPosition.x, Is.EqualTo(5f).Within(0.05f));

            this.director.time = 0.0;
            this.director.Evaluate();
            Assert.That(this.target.localPosition, Is.EqualTo(new Vector3(1f, 2f, 3f)).Using(
                new Vector3EqualityComparer(0.05f)));

            yield return null;
        }
    }
}
