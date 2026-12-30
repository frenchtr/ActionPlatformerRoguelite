using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Pause
{
    public sealed class VolumeRowChromeTests
    {
        [Test]
        public void Select_LightsTheRowAndHandle()
        {
            var row = Build();

            row.Chrome.OnSelect(null);

            Assert.That(row.Plate.gameObject.activeSelf, Is.True);
            Assert.That(row.Plate.color, Is.EqualTo(DialogChromePalette.OptionSelected));
            Assert.That(row.Accent.gameObject.activeSelf, Is.True);
            Assert.That(row.Accent.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(row.Handle.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(row.Label.color, Is.EqualTo(DialogChromePalette.Ink));
            Assert.That(row.Readout.color, Is.EqualTo(DialogChromePalette.Ember));

            row.Chrome.OnDeselect(null);

            Assert.That(row.Plate.gameObject.activeSelf, Is.False);
            Assert.That(row.Accent.gameObject.activeSelf, Is.False);
            Assert.That(row.Handle.color, Is.EqualTo(DialogChromePalette.Ink));
            Assert.That(row.Label.color, Is.EqualTo(DialogChromePalette.InkDim));
            Assert.That(row.Readout.color, Is.EqualTo(DialogChromePalette.Ink));
            Object.DestroyImmediate(row.Root);
        }

        [Test]
        public void Hover_ShowsThePlateWithoutTheFocusColors()
        {
            var row = Build();

            row.Chrome.OnPointerEnter(null);

            Assert.That(row.Plate.gameObject.activeSelf, Is.True);
            Assert.That(row.Plate.color, Is.EqualTo(DialogChromePalette.OptionHover));
            Assert.That(row.Accent.color, Is.EqualTo(DialogChromePalette.Hairline));
            Assert.That(row.Handle.color, Is.EqualTo(DialogChromePalette.Ink));
            Assert.That(row.Label.color, Is.EqualTo(DialogChromePalette.InkDim));
            Object.DestroyImmediate(row.Root);
        }

        [Test]
        public void Select_WhenTheSliderIsLocked_StaysDim()
        {
            var row = Build();
            row.Slider.interactable = false;

            row.Chrome.OnSelect(null);

            Assert.That(row.Plate.gameObject.activeSelf, Is.False);
            Assert.That(row.Handle.color, Is.EqualTo(DialogChromePalette.Ink));
            Assert.That(row.Label.color, Is.EqualTo(DialogChromePalette.InkDim));
            Object.DestroyImmediate(row.Root);
        }

        private static Row Build()
        {
            var root = new GameObject("Row", typeof(RectTransform), typeof(Slider));
            var plate = CreateImage(root.transform, "Plate");
            plate.gameObject.SetActive(false);
            var accent = CreateImage(root.transform, "Accent");
            accent.gameObject.SetActive(false);
            var handle = CreateImage(root.transform, "Handle");
            var label = CreateText(root.transform, "Label");
            var readout = CreateText(root.transform, "Percent");
            var chrome = root.AddComponent<VolumeRowChrome>();
            Set(chrome, "plate", plate);
            Set(chrome, "accent", accent);
            Set(chrome, "handle", handle);
            Set(chrome, "label", label);
            Set(chrome, "readout", readout);
            return new Row(root, root.GetComponent<Slider>(), chrome, plate, accent, handle, label, readout);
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
            var member = target.GetType().GetField(
                field,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(member, Is.Not.Null, field);
            member.SetValue(target, value);
        }

        private readonly struct Row
        {
            public Row(
                GameObject root,
                Slider slider,
                VolumeRowChrome chrome,
                Image plate,
                Image accent,
                Image handle,
                TMP_Text label,
                TMP_Text readout)
            {
                this.Root = root;
                this.Slider = slider;
                this.Chrome = chrome;
                this.Plate = plate;
                this.Accent = accent;
                this.Handle = handle;
                this.Label = label;
                this.Readout = readout;
            }

            public GameObject Root { get; }

            public Slider Slider { get; }

            public VolumeRowChrome Chrome { get; }

            public Image Plate { get; }

            public Image Accent { get; }

            public Image Handle { get; }

            public TMP_Text Label { get; }

            public TMP_Text Readout { get; }
        }
    }
}
