using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.HealthBar;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class HealthBarViewPlayModeTests
    {
        [UnityTest]
        public IEnumerator FlashDenied_EmptyUsesFloor_AndPartialUsesPercentage()
        {
            var root = new GameObject("HealthBar", typeof(RectTransform));
            var view = root.AddComponent<HealthBarView>();
            var fill = CreateFilledImage(root.transform, "Fill");
            var damage = CreateFilledImage(root.transform, "Damage");
            var healing = CreateFilledImage(root.transform, "Healing");
            var flash = CreateFilledImage(root.transform, "DeniedFlash");
            fill.fillAmount = 0.2f;
            damage.fillAmount = 0.2f;
            healing.fillAmount = 0.2f;

            SetField(view, "fillImage", fill);
            SetField(view, "damageTrailImage", damage);
            SetField(view, "healingTrailImage", healing);
            SetField(view, "deniedFlashImage", flash);
            SetField(view, "minDeniedFlashFill", 0.04f);

            yield return null;

            view.FlashDenied(0f);
            Assert.That(flash.fillAmount, Is.EqualTo(0.04f).Within(0.0001f));
            Assert.That(fill.fillAmount, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(damage.fillAmount, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(healing.fillAmount, Is.EqualTo(0.2f).Within(0.0001f));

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
