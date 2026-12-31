using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Hub.MetaShop
{
    public sealed class MetaShopChoiceChromeTests
    {
        [Test]
        public void Select_ShowsEmberStrokeAccentAndChip()
        {
            var option = new GameObject("option", typeof(Button));
            var accent = CreateImage(option.transform, "Accent");
            var stroke = CreateImage(option.transform, "Stroke");
            stroke.gameObject.SetActive(false);
            var chip = CreateImage(option.transform, "Chip");
            var title = CreateText(option.transform, "Title");
            var chrome = option.AddComponent<MetaShopChoiceChrome>();
            Set(chrome, "accent", accent);
            Set(chrome, "stroke", stroke);
            Set(chrome, "chip", chip);
            Set(chrome, "title", title);

            chrome.OnSelect(null);

            Assert.That(stroke.gameObject.activeSelf, Is.True);
            Assert.That(stroke.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(accent.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(chip.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(title.color, Is.EqualTo(DialogChromePalette.Ink));

            chrome.OnDeselect(null);

            Assert.That(stroke.gameObject.activeSelf, Is.False);
            Assert.That(accent.color, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(chip.color, Is.EqualTo(DialogChromePalette.EmberDeep));
            Assert.That(title.color, Is.EqualTo(DialogChromePalette.InkDim));
            Object.DestroyImmediate(option);
        }

        [Test]
        public void Hover_ShowsHairlineWithoutEmberAccent()
        {
            var option = new GameObject("option", typeof(Button));
            var accent = CreateImage(option.transform, "Accent");
            var stroke = CreateImage(option.transform, "Stroke");
            stroke.gameObject.SetActive(false);
            var chip = CreateImage(option.transform, "Chip");
            var chrome = option.AddComponent<MetaShopChoiceChrome>();
            Set(chrome, "accent", accent);
            Set(chrome, "stroke", stroke);
            Set(chrome, "chip", chip);

            chrome.OnPointerEnter(null);

            Assert.That(stroke.gameObject.activeSelf, Is.True);
            Assert.That(stroke.color, Is.EqualTo(DialogChromePalette.Hairline));
            Assert.That(accent.color, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(chip.color, Is.EqualTo(DialogChromePalette.EmberDeep));
            Object.DestroyImmediate(option);
        }

        [Test]
        public void Refresh_DisabledButton_HidesStrokeAndDimsTheChip()
        {
            var option = new GameObject("option", typeof(Button));
            option.GetComponent<Button>().interactable = false;
            var accent = CreateImage(option.transform, "Accent");
            var stroke = CreateImage(option.transform, "Stroke");
            var chip = CreateImage(option.transform, "Chip");
            var chipLabel = CreateText(option.transform, "ChipLabel");
            var chrome = option.AddComponent<MetaShopChoiceChrome>();
            Set(chrome, "accent", accent);
            Set(chrome, "stroke", stroke);
            Set(chrome, "chip", chip);
            Set(chrome, "chipLabel", chipLabel);

            chrome.SetSelected(true);
            chrome.Refresh();

            Assert.That(stroke.gameObject.activeSelf, Is.False);
            Assert.That(chip.color, Is.EqualTo(DialogChromePalette.Hairline));
            Assert.That(chipLabel.color, Is.EqualTo(DialogChromePalette.InkDim));
            Object.DestroyImmediate(option);
        }

        private static Image CreateImage(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.AddComponent<Image>();
        }

        private static TMP_Text CreateText(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.AddComponent<TextMeshProUGUI>();
        }

        private static void Set(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(target, value);
        }
    }
}
