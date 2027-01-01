using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class AbilityCooldownIndicatorViewTests
    {
        [Test]
        public void SetTo_WipesClockUntilReady()
        {
            var view = CreateView(out var fill, out _);

            view.SetTo(0f);
            Assert.That(fill.fillAmount, Is.EqualTo(1f).Within(0.0001f));

            view.SetTo(0.4f);
            Assert.That(fill.fillAmount, Is.EqualTo(0.6f).Within(0.0001f));

            view.SetTo(1f);
            Assert.That(fill.fillAmount, Is.EqualTo(0f).Within(0.0001f));

            Object.DestroyImmediate(view.gameObject);
        }

        [Test]
        public void SetClockDim_SlightIsLighterThanCooldown()
        {
            var view = CreateView(out var fill, out _);

            view.SetClockDim(AbilityClockDim.Cooldown);
            var cooldownAlpha = fill.color.a;
            view.SetClockDim(AbilityClockDim.Slight);
            var slightAlpha = fill.color.a;

            Assert.That(slightAlpha, Is.GreaterThan(0f));
            Assert.That(slightAlpha, Is.LessThan(cooldownAlpha));

            Object.DestroyImmediate(view.gameObject);
        }

        [Test]
        public void SetChargeCount_ShowsRemainingChargesOnTheIcon()
        {
            var view = CreateView(out _, out var label);

            view.SetChargeCountVisible(true);
            view.SetChargeCount(2);

            Assert.That(label.gameObject.activeSelf, Is.True);
            Assert.That(label.text, Is.EqualTo("2"));

            view.SetChargeCountVisible(false);
            Assert.That(label.gameObject.activeSelf, Is.False);

            Object.DestroyImmediate(view.gameObject);
        }

        [Test]
        public void SetStageIcon_SwapsBetweenStageOneAndStageTwoIcons()
        {
            var view = CreateView(out _, out _);
            var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(view.transform, false);
            var icon = iconObject.GetComponent<Image>();
            var stageOne = Sprite.Create(new Texture2D(4, 4), new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            var stageTwo = Sprite.Create(new Texture2D(4, 4), new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            SetField(view, "iconImage", icon);
            SetField(view, "stageOneIcon", stageOne);
            SetField(view, "stageTwoIcon", stageTwo);

            view.SetStageIcon(1);
            Assert.That(icon.sprite, Is.SameAs(stageOne));

            view.SetStageIcon(2);
            Assert.That(icon.sprite, Is.SameAs(stageTwo));

            view.SetAbilityIcons(stageOne, stageTwo);
            view.SetStageIcon(1);
            Assert.That(icon.sprite, Is.SameAs(stageOne));

            Object.DestroyImmediate(stageOne);
            Object.DestroyImmediate(stageTwo);
            Object.DestroyImmediate(view.gameObject);
        }

        private static AbilityCooldownIndicatorView CreateView(out Image fill, out TMP_Text label)
        {
            var root = new GameObject("AbilityCooldown", typeof(RectTransform));
            var view = root.AddComponent<AbilityCooldownIndicatorView>();
            var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(root.transform, false);
            fill = fillObject.GetComponent<Image>();
            fill.color = new Color(0f, 0f, 0f, 0.9f);

            var labelObject = new GameObject("ChargeCount", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(root.transform, false);
            label = labelObject.GetComponent<TextMeshProUGUI>();

            SetField(view, "fillImage", fill);
            SetField(view, "chargeCountLabel", label);
            SetField(view, "cooldownDimAlpha", 0.9f);
            SetField(view, "slightDimAlpha", 0.35f);
            return view;
        }

        private static void SetField(object target, string field, object value)
        {
            var member = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            member.SetValue(target, value);
        }
    }
}
