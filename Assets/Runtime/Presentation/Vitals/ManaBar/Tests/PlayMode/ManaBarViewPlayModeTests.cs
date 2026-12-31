using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.ManaBar;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class ManaBarViewPlayModeTests
    {
        [UnityTest]
        public IEnumerator FlashDenied_EmptyUsesFloor_AndPartialUsesPercentage()
        {
            var root = new GameObject("ManaBar", typeof(RectTransform));
            var view = root.AddComponent<ManaBarView>();
            var fill = CreateFilledImage(root.transform, "Fill");
            var spend = CreateFilledImage(root.transform, "Spend");
            var restore = CreateFilledImage(root.transform, "Restore");
            var flash = CreateFilledImage(root.transform, "DeniedFlash");
            fill.fillAmount = 0.2f;
            spend.fillAmount = 0.2f;
            restore.fillAmount = 0.2f;

            SetField(view, "fillImage", fill);
            SetField(view, "spendTrailImage", spend);
            SetField(view, "restoreTrailImage", restore);
            SetField(view, "deniedFlashImage", flash);
            SetField(view, "minDeniedFlashFill", 0.04f);

            yield return null;

            view.FlashDenied(0f);
            Assert.That(flash.fillAmount, Is.EqualTo(0.04f).Within(0.0001f));
            Assert.That(fill.fillAmount, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(spend.fillAmount, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(restore.fillAmount, Is.EqualTo(0.2f).Within(0.0001f));

            view.FlashDenied(0.5f);
            Assert.That(flash.fillAmount, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(fill.fillAmount, Is.EqualTo(0.2f).Within(0.0001f));

            view.SetTo(0.2f);
            Assert.That(flash.color.a, Is.EqualTo(0f).Within(0.0001f));

            Tween.StopAll(root);
            Object.Destroy(root);
        }

        private static Image CreateFilledImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            return image;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }
    }
}
