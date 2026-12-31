using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Style
{
    public sealed class DialogOptionChromeTests
    {
        [Test]
        public void Select_ShowsEmberStrokeAndAccent()
        {
            var option = new GameObject("option", typeof(Button));
            var stroke = CreateImage(option.transform, "Stroke");
            stroke.gameObject.SetActive(false);
            var accent = CreateImage(option.transform, "Accent");
            var title = CreateText(option.transform, "Title");
            var chrome = option.AddComponent<DialogOptionChrome>();
            Set(chrome, "stroke", stroke);
            Set(chrome, "accent", accent);
            Set(chrome, "title", title);

            chrome.SetSelected(true);

            Assert.That(stroke.gameObject.activeSelf, Is.True);
            Assert.That(stroke.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(accent.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(title.color, Is.EqualTo(DialogChromePalette.Ink));

            chrome.SetSelected(false);

            Assert.That(stroke.gameObject.activeSelf, Is.False);
            Assert.That(accent.color, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(title.color, Is.EqualTo(DialogChromePalette.InkDim));
            UnityEngine.Object.DestroyImmediate(option);
        }

        [Test]
        public void Hover_ShowsHairlineUntilSelected()
        {
            var option = new GameObject("option", typeof(Button));
            var stroke = CreateImage(option.transform, "Stroke");
            stroke.gameObject.SetActive(false);
            var chrome = option.AddComponent<DialogOptionChrome>();
            Set(chrome, "stroke", stroke);

            chrome.OnPointerEnter(null);

            Assert.That(stroke.gameObject.activeSelf, Is.True);
            Assert.That(stroke.color, Is.EqualTo(DialogChromePalette.Hairline));
            UnityEngine.Object.DestroyImmediate(option);
        }

        [Test]
        public void Attention_HoldsTheSelectedLookWithoutSelect()
        {
            var option = new GameObject("option", typeof(Button));
            var stroke = CreateImage(option.transform, "Stroke");
            stroke.gameObject.SetActive(false);
            var accent = CreateImage(option.transform, "Accent");
            var chip = CreateImage(option.transform, "Chip");
            var title = CreateText(option.transform, "Title");
            var chrome = option.AddComponent<DialogOptionChrome>();
            Set(chrome, "stroke", stroke);
            Set(chrome, "accent", accent);
            Set(chrome, "chip", chip);
            Set(chrome, "title", title);

            chrome.SetAttention(true);
            chrome.SetSelected(true);
            chrome.SetSelected(false);
            chrome.OnPointerEnter(null);

            Assert.That(stroke.gameObject.activeSelf, Is.True);
            Assert.That(stroke.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(accent.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(chip.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(title.color, Is.EqualTo(DialogChromePalette.Ink));

            chrome.OnPointerExit(null);
            chrome.SetAttention(false);

            Assert.That(stroke.gameObject.activeSelf, Is.False);
            Assert.That(accent.color, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(chip.color, Is.EqualTo(DialogChromePalette.EmberDeep));
            Assert.That(title.color, Is.EqualTo(DialogChromePalette.InkDim));
            UnityEngine.Object.DestroyImmediate(option);
        }

        private static Image CreateImage(Transform parent, string name)
        {
            var imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            return imageObject.GetComponent<Image>();
        }

        private static TMP_Text CreateText(Transform parent, string name)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            return textObject.GetComponent<TMP_Text>();
        }

        private static void Set(object target, string field, object value)
        {
            var member = target.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            member.SetValue(target, value);
        }
    }
}
