using System.Collections;
using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class UiTweenTimelineTests
    {
        private GameObject root;
        private CanvasGroup canvasGroup;
        private RectTransform rectTransform;
        private Image image;
        private PlayableDirector director;
        private TimelineAsset timeline;

        [SetUp]
        public void SetUp()
        {
            this.root = new GameObject("UiTimelineAnimationTestRoot", typeof(Canvas));
            this.director = this.root.AddComponent<PlayableDirector>();
            this.timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            this.director.playableAsset = this.timeline;
            this.director.timeUpdateMode = DirectorUpdateMode.Manual;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            panel.transform.SetParent(this.root.transform, false);
            this.rectTransform = panel.GetComponent<RectTransform>();
            this.canvasGroup = panel.GetComponent<CanvasGroup>();
            this.image = panel.GetComponent<Image>();
            this.canvasGroup.alpha = 0f;
            this.rectTransform.anchoredPosition = new Vector2(0f, -50f);
            this.image.color = Color.white;
            this.image.type = Image.Type.Filled;
            this.image.fillAmount = 0f;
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
        public IEnumerator CanvasGroupAlpha_EvaluatesDeterministically()
        {
            var track = this.timeline.CreateTrack<CanvasGroupTweenTrack>(null, "Alpha");
            this.director.SetGenericBinding(track, this.canvasGroup);

            var clip = track.CreateDefaultClip();
            clip.start = 0.0;
            clip.duration = 1.0;
            ((CanvasGroupTweenClip)clip.asset).ConfigureForTests(0f, 1f, Ease.Linear);

            this.director.RebuildGraph();
            this.director.time = 0.5;
            this.director.Evaluate();

            Assert.That(this.canvasGroup.alpha, Is.EqualTo(0.5f).Within(0.05f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator RectTransformAnchoredPosition_Evaluates()
        {
            var track = this.timeline.CreateTrack<RectTransformTweenTrack>(null, "Rect");
            this.director.SetGenericBinding(track, this.rectTransform);

            var clip = track.CreateDefaultClip();
            clip.start = 0.0;
            clip.duration = 1.0;
            ((RectTransformTweenClip)clip.asset).ConfigureForTests(
                RectTransformChannel.AnchoredPosition,
                new Vector2(0f, -50f),
                Vector2.zero,
                Ease.Linear);

            this.director.RebuildGraph();
            this.director.time = 1.0;
            this.director.Evaluate();

            Assert.That(this.rectTransform.anchoredPosition.y, Is.EqualTo(0f).Within(0.05f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator GraphicColorAndImageFill_EvaluateTogether()
        {
            var colorTrack = this.timeline.CreateTrack<GraphicColorTweenTrack>(null, "Color");
            var fillTrack = this.timeline.CreateTrack<ImageFillTweenTrack>(null, "Fill");
            this.director.SetGenericBinding(colorTrack, this.image);
            this.director.SetGenericBinding(fillTrack, this.image);

            var colorClip = colorTrack.CreateDefaultClip();
            colorClip.start = 0.0;
            colorClip.duration = 1.0;
            ((GraphicColorTweenClip)colorClip.asset).ConfigureForTests(Color.white, Color.red, Ease.Linear);

            var fillClip = fillTrack.CreateDefaultClip();
            fillClip.start = 0.0;
            fillClip.duration = 1.0;
            ((ImageFillTweenClip)fillClip.asset).ConfigureForTests(0f, 1f, Ease.Linear);

            this.director.RebuildGraph();
            this.director.time = 1.0;
            this.director.Evaluate();

            Assert.That(this.image.color.r, Is.EqualTo(1f).Within(0.05f));
            Assert.That(this.image.color.g, Is.EqualTo(0f).Within(0.05f));
            Assert.That(this.image.fillAmount, Is.EqualTo(1f).Within(0.05f));
            yield return null;
        }
    }
}
