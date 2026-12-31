using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingWaves;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class RemainingWavesViewPlayModeTests
    {
        [UnityTest]
        public IEnumerator ShowFadesIn_ClearHoldsThenFadesOut_LeaveFadesWithoutTheHold()
        {
            var root = new GameObject("RemainingWaves", typeof(RectTransform), typeof(CanvasGroup));
            var group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            var view = root.AddComponent<RemainingWavesView>();
            SetField(view, "canvasGroup", group);
            SetField(view, "showTweenSettings", new TweenSettings(0.1f, Ease.Linear));
            SetField(view, "hideTweenSettings", new TweenSettings(0.1f, Ease.Linear));
            SetField(view, "clearFadeTweenSettings", new TweenSettings(0.15f, Ease.Linear));
            SetField(view, "clearHoldDuration", 0.25f);

            view.Show(0, 4, 0f, true);
            Assert.That(group.alpha, Is.LessThan(1f));

            yield return new WaitForSeconds(0.2f);
            Assert.That(group.alpha, Is.EqualTo(1f).Within(0.05f));

            view.Show(4, 4, 1f, false);
            view.Dismiss();
            view.Dismiss();
            yield return new WaitForSeconds(0.12f);
            Assert.That(group.alpha, Is.EqualTo(1f).Within(0.05f));

            yield return new WaitForSeconds(0.4f);
            Assert.That(group.alpha, Is.EqualTo(0f).Within(0.05f));

            view.Show(0, 2, 0f, true);
            yield return new WaitForSeconds(0.2f);
            Assert.That(group.alpha, Is.EqualTo(1f).Within(0.05f));

            view.Dismiss();
            yield return new WaitForSeconds(0.05f);
            view.Hide();
            yield return new WaitForSeconds(0.05f);
            Assert.That(group.alpha, Is.LessThan(0.95f));
            yield return new WaitForSeconds(0.15f);
            Assert.That(group.alpha, Is.EqualTo(0f).Within(0.05f));

            Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator Show_DuringClearFade_ReversesTowardVisible()
        {
            var root = new GameObject("RemainingWaves", typeof(RectTransform), typeof(CanvasGroup));
            var group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            var view = root.AddComponent<RemainingWavesView>();
            SetField(view, "canvasGroup", group);
            SetField(view, "showTweenSettings", new TweenSettings(0.15f, Ease.Linear));
            SetField(view, "hideTweenSettings", new TweenSettings(0.15f, Ease.Linear));
            SetField(view, "clearFadeTweenSettings", new TweenSettings(0.4f, Ease.Linear));
            SetField(view, "clearHoldDuration", 0f);

            view.Show(0, 1, 0f, true);
            yield return new WaitForSeconds(0.2f);
            Assert.That(group.alpha, Is.EqualTo(1f).Within(0.05f));

            view.Show(1, 1, 1f, false);
            view.Dismiss();
            yield return new WaitForSeconds(0.12f);
            var mid = group.alpha;
            Assert.That(mid, Is.LessThan(0.9f));
            Assert.That(mid, Is.GreaterThan(0.05f));

            view.Show(0, 3, 0f, true);
            yield return null;
            Assert.That(group.alpha, Is.GreaterThan(mid - 0.08f));

            yield return new WaitForSeconds(0.25f);
            Assert.That(group.alpha, Is.EqualTo(1f).Within(0.05f));

            Object.Destroy(root);
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }
    }
}
