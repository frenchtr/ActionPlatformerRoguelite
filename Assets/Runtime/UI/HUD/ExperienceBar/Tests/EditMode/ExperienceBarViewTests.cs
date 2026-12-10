using System.Reflection;
using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.ExperienceBar
{
    public class ExperienceBarViewTests
    {
        private GameObject root;
        private ExperienceBarView view;
        private Image fill;
        private Image gain;
        private Image drop;

        [SetUp]
        public void SetUp()
        {
            this.root = new GameObject("ExperienceBar", typeof(RectTransform), typeof(ExperienceBarView));
            this.view = this.root.GetComponent<ExperienceBarView>();
            this.fill = this.CreateImage("Fill");
            this.gain = this.CreateImage("Gain");
            this.drop = this.CreateImage("Drop");
            SetField(this.view, "fillImage", this.fill);
            SetField(this.view, "gainTrailImage", this.gain);
            SetField(this.view, "dropTrailImage", this.drop);
        }

        [TearDown]
        public void TearDown()
        {
            Tween.StopAll(this.view);
            Tween.StopAll(this.fill);
            Tween.StopAll(this.gain);
            Tween.StopAll(this.drop);
            Object.DestroyImmediate(this.root);
        }

        [Test]
        public void ReserveGain_SnapsTheTrailForwardAndLeavesTheFill()
        {
            this.view.ReserveGain(0.4f);
            this.view.ReserveGain(0.2f);

            Assert.That(this.gain.fillAmount, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(this.fill.fillAmount, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void ReleaseFill_DuringCelebration_StoresTheSettleAndKeepsTheFullTrail()
        {
            this.view.AnimateLevelUp(0.2f);
            this.view.ReleaseFill(0.55f);

            Assert.That(this.view.IsCelebratingLevelUp, Is.True);
            Assert.That(this.gain.fillAmount, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(GetField<float>(this.view, "pendingSettlePercentage"), Is.EqualTo(0.55f).Within(0.0001f));
        }

        private Image CreateImage(string name)
        {
            var imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(this.root.transform, false);
            var image = imageObject.GetComponent<Image>();
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillAmount = 0f;
            return image;
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType()
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(target, value);
        }

        private static T GetField<T>(object target, string name)
        {
            return (T)target.GetType()
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(target);
        }
    }
}
