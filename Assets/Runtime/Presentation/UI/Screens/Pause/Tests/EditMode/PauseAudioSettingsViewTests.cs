using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Pause
{
    public sealed class PauseAudioSettingsViewTests
    {
        [Test]
        public void Show_SetsLevelsReadoutsAndVerticalNavigation()
        {
            var screen = new GameObject("Pause", typeof(RectTransform));
            var root = new GameObject("Settings", typeof(RectTransform));
            root.transform.SetParent(screen.transform, false);
            root.SetActive(false);
            var card = new GameObject("Card", typeof(RectTransform));
            var titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.AddComponent<TextMeshProUGUI>();

            var master = CreateSlider("Master");
            var music = CreateSlider("Music");
            var ambience = CreateSlider("Ambience");
            var sfx = CreateSlider("Sfx");
            var back = new GameObject("Back", typeof(RectTransform), typeof(Image), typeof(Button));
            foreach (var row in new[] { master, music, ambience, sfx })
            {
                row.Root.transform.SetParent(root.transform, false);
            }

            back.transform.SetParent(root.transform, false);

            var view = screen.AddComponent<PauseAudioSettingsView>();
            view.enabled = false;
            Set(view, "root", root);
            Set(view, "title", titleGo.GetComponent<TMP_Text>());
            Set(view, "card", card.GetComponent<RectTransform>());
            Set(view, "masterSlider", master.Slider);
            Set(view, "musicSlider", music.Slider);
            Set(view, "ambienceSlider", ambience.Slider);
            Set(view, "sfxSlider", sfx.Slider);
            Set(view, "masterReadout", master.Readout);
            Set(view, "musicReadout", music.Readout);
            Set(view, "ambienceReadout", ambience.Readout);
            Set(view, "sfxReadout", sfx.Readout);
            Set(view, "backButton", back.GetComponent<Button>());
            view.enabled = true;

            view.Show(0.5f, 0f, 1f, 0.333f);

            Assert.That(root.activeSelf, Is.True);
            Assert.That(titleGo.GetComponent<TMP_Text>().text, Is.EqualTo("Settings"));
            Assert.That(card.GetComponent<RectTransform>().sizeDelta, Is.EqualTo(new Vector2(560f, 440f)));
            Assert.That(master.Slider.value, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(master.Readout.text, Is.EqualTo("50%"));
            Assert.That(music.Readout.text, Is.EqualTo("0%"));
            Assert.That(sfx.Readout.text, Is.EqualTo("33%"));
            Assert.That(master.Slider.navigation.selectOnDown, Is.SameAs(music.Slider));
            Assert.That(music.Slider.navigation.selectOnUp, Is.SameAs(master.Slider));
            Assert.That(sfx.Slider.navigation.selectOnDown, Is.SameAs(back.GetComponent<Button>()));
            Assert.That(back.GetComponent<Button>().navigation.selectOnUp, Is.SameAs(sfx.Slider));
            Assert.That(master.Slider.navigation.selectOnLeft, Is.Null);

            var changed = -1f;
            view.MasterChanged += value => changed = value;
            master.Slider.value = 0.8f;
            Assert.That(changed, Is.EqualTo(0.8f).Within(0.0001f));
            Assert.That(master.Readout.text, Is.EqualTo("80%"));

            view.Hide();
            Assert.That(root.activeSelf, Is.False);

            Object.DestroyImmediate(titleGo);
            Object.DestroyImmediate(card);
            Object.DestroyImmediate(screen);
        }

        private static SliderRow CreateSlider(string name)
        {
            var row = new GameObject(name, typeof(RectTransform));
            var slider = row.AddComponent<Slider>();
            var readoutGo = new GameObject("Percent", typeof(RectTransform));
            readoutGo.transform.SetParent(row.transform, false);
            var readout = readoutGo.AddComponent<TextMeshProUGUI>();
            return new SliderRow(row, slider, readout);
        }

        private static void Set(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }

        private readonly struct SliderRow
        {
            public SliderRow(GameObject root, Slider slider, TMP_Text readout)
            {
                this.Root = root;
                this.Slider = slider;
                this.Readout = readout;
            }

            public GameObject Root { get; }

            public Slider Slider { get; }

            public TMP_Text Readout { get; }
        }
    }
}
