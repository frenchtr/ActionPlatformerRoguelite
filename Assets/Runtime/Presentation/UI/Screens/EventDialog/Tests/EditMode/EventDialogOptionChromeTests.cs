using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.EventDialog
{
    public sealed class EventDialogOptionChromeTests
    {
        [Test]
        public void Select_ShowsConfirmChipAndEmberAccent_DeselectHidesThem()
        {
            var option = new GameObject("option");
            var accent = CreateImage(option.transform, "Accent");
            var stroke = CreateImage(option.transform, "Stroke");
            stroke.gameObject.SetActive(false);
            var confirm = new GameObject("Confirm");
            confirm.transform.SetParent(option.transform, false);
            confirm.SetActive(false);
            var chrome = option.AddComponent<EventDialogOptionChrome>();
            Set(chrome, "accent", accent);
            Set(chrome, "stroke", stroke);
            Set(chrome, "confirm", confirm);

            chrome.OnSelect(null);

            Assert.That(confirm.activeSelf, Is.True);
            Assert.That(stroke.gameObject.activeSelf, Is.True);
            Assert.That(stroke.color, Is.EqualTo(EventDialogPalette.Ember));
            Assert.That(accent.color, Is.EqualTo(EventDialogPalette.Ember));

            chrome.OnDeselect(null);

            Assert.That(confirm.activeSelf, Is.False);
            Assert.That(stroke.gameObject.activeSelf, Is.False);
            Assert.That(accent.color, Is.EqualTo(EventDialogPalette.Option));
            Object.DestroyImmediate(option);
        }

        [Test]
        public void Hover_ShowsHairlineWithoutTheConfirmChip()
        {
            var option = new GameObject("option");
            var accent = CreateImage(option.transform, "Accent");
            var stroke = CreateImage(option.transform, "Stroke");
            stroke.gameObject.SetActive(false);
            var confirm = new GameObject("Confirm");
            confirm.transform.SetParent(option.transform, false);
            confirm.SetActive(false);
            var chrome = option.AddComponent<EventDialogOptionChrome>();
            Set(chrome, "accent", accent);
            Set(chrome, "stroke", stroke);
            Set(chrome, "confirm", confirm);

            chrome.OnPointerEnter(null);

            Assert.That(confirm.activeSelf, Is.False);
            Assert.That(stroke.gameObject.activeSelf, Is.True);
            Assert.That(stroke.color, Is.EqualTo(EventDialogPalette.Hairline));
            Assert.That(accent.color, Is.EqualTo(EventDialogPalette.Option));
            Object.DestroyImmediate(option);
        }

        private static Image CreateImage(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.AddComponent<Image>();
        }

        private static void Set(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(target, value);
        }
    }
}
