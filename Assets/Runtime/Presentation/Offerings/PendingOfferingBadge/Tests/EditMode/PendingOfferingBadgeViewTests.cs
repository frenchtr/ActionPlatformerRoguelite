using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings.PendingOfferingBadge;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings.PendingOfferingBadge
{
    public class PendingOfferingBadgeViewTests
    {
        [Test]
        public void SetPendingCount_ShowsBadgeAndCount_WhenPositive()
        {
            var fixture = Fixture.Create();

            fixture.View.SetPendingCount(2);

            Assert.AreEqual(1f, fixture.Group.alpha);
            Assert.AreEqual("2", fixture.CountLabel.text);
            Assert.IsTrue(fixture.Button.interactable);

            fixture.Destroy();
        }

        [Test]
        public void SetPendingCount_HidesBadge_WhenZero()
        {
            var fixture = Fixture.Create();
            fixture.View.SetPendingCount(3);

            fixture.View.SetPendingCount(0);

            Assert.AreEqual(0f, fixture.Group.alpha);
            Assert.IsFalse(fixture.Button.interactable);

            fixture.Destroy();
        }

        [Test]
        public void Button_RaisesClickedEvent()
        {
            var fixture = Fixture.Create();
            fixture.View.SetPendingCount(1);
            var clicked = 0;
            fixture.View.Clicked += () => clicked++;

            fixture.Button.onClick.Invoke();

            Assert.AreEqual(1, clicked);
            fixture.Destroy();
        }

        [Test]
        public void SetBindingPrompt_ShowsPromptOnTheChip()
        {
            var fixture = Fixture.Create();

            fixture.View.SetBindingPrompt("[Tab]");

            Assert.AreEqual("[Tab]", fixture.BindingLabel.text);
            Assert.IsTrue(fixture.BindingRoot.activeSelf);

            fixture.Destroy();
        }

        [Test]
        public void SetBindingPrompt_HidesChip_WhenPromptIsEmpty()
        {
            var fixture = Fixture.Create();
            fixture.View.SetBindingPrompt("[Select]");

            fixture.View.SetBindingPrompt(string.Empty);

            Assert.IsFalse(fixture.BindingRoot.activeSelf);

            fixture.Destroy();
        }

        [Test]
        public void SetPendingCount_HoldsAttentionAndResetsPulse()
        {
            var fixture = Fixture.Create();
            var root = fixture.BindingRoot.transform.parent;
            var stroke = CreateImage(root, "Stroke");
            stroke.gameObject.SetActive(false);
            var accent = CreateImage(root, "Accent");
            var title = CreateText(root, "Title");
            var chrome = root.gameObject.AddComponent<DialogOptionChrome>();
            SetField(chrome, "stroke", stroke);
            SetField(chrome, "accent", accent);
            SetField(chrome, "title", title);

            try
            {
                fixture.View.SetPendingCount(1);

                Assert.That(stroke.gameObject.activeSelf, Is.True);
                Assert.That(stroke.color, Is.EqualTo(DialogChromePalette.Ember));
                Assert.That(accent.color, Is.EqualTo(DialogChromePalette.Ember));
                Assert.That(title.color, Is.EqualTo(DialogChromePalette.Ink));

                fixture.View.transform.localScale = new Vector3(1.06f, 1.06f, 1.06f);
                accent.color = Color.white;
                fixture.View.SetPendingCount(0);
                fixture.Button.interactable = true;
                chrome.Refresh();

                Assert.That(stroke.gameObject.activeSelf, Is.False);
                Assert.That(title.color, Is.EqualTo(DialogChromePalette.InkDim));
                Assert.That(accent.color, Is.EqualTo(DialogChromePalette.Option));
                Assert.That(fixture.View.transform.localScale, Is.EqualTo(Vector3.one));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void Pulse_ScalesFromTheCenterWithoutMovingTheRect()
        {
            var fixture = Fixture.Create();
            var rect = (RectTransform)fixture.View.transform;
            var bottomRight = new Vector2(1f, 0f);
            rect.anchorMin = bottomRight;
            rect.anchorMax = bottomRight;
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(300f, 52f);
            rect.anchoredPosition = new Vector2(-120f, 40f);

            try
            {
                fixture.View.SetPendingCount(1);

                Assert.That(rect.pivot, Is.EqualTo(new Vector2(0.5f, 0.5f)));
                Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(-270f, 66f)));
                Assert.That(rect.anchorMin, Is.EqualTo(bottomRight));
                Assert.That(rect.anchorMax, Is.EqualTo(bottomRight));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [Test]
        public void Disable_ResetsPulseScale()
        {
            var fixture = Fixture.Create();

            try
            {
                fixture.View.SetPendingCount(1);
                fixture.View.transform.localScale = new Vector3(1.06f, 1.06f, 1.06f);

                // Batch Edit Mode does not dispatch OnDisable when the behaviour is disabled.
                typeof(PendingOfferingBadgeView)
                    .GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(fixture.View, null);

                Assert.That(fixture.View.transform.localScale, Is.EqualTo(Vector3.one));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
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

        private sealed class Fixture
        {
            public PendingOfferingBadgeView View { get; private set; }
            public CanvasGroup Group { get; private set; }
            public Button Button { get; private set; }
            public TextMeshProUGUI CountLabel { get; private set; }
            public TextMeshProUGUI BindingLabel { get; private set; }
            public GameObject BindingRoot { get; private set; }
            private GameObject root;

            public static Fixture Create()
            {
                var fixture = new Fixture();
                fixture.root = new GameObject(
                    "PendingOfferingBadge",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Button),
                    typeof(CanvasGroup));
                fixture.root.SetActive(false);

                fixture.Button = fixture.root.GetComponent<Button>();
                fixture.Group = fixture.root.GetComponent<CanvasGroup>();

                var countGo = new GameObject("Count", typeof(RectTransform), typeof(TextMeshProUGUI));
                countGo.transform.SetParent(fixture.root.transform, false);
                fixture.CountLabel = countGo.GetComponent<TextMeshProUGUI>();

                fixture.View = fixture.root.AddComponent<PendingOfferingBadgeView>();
                SetField(fixture.View, "canvasGroup", fixture.Group);
                SetField(fixture.View, "button", fixture.Button);
                SetField(fixture.View, "countLabel", fixture.CountLabel);
                typeof(PendingOfferingBadgeView)
                    .GetMethod("HookClick", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(fixture.View, null);

                fixture.root.SetActive(true);

                fixture.BindingRoot = new GameObject("BindingChip", typeof(RectTransform));
                fixture.BindingRoot.transform.SetParent(fixture.root.transform, false);
                var bindingGo = new GameObject("BindingPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
                bindingGo.transform.SetParent(fixture.BindingRoot.transform, false);
                fixture.BindingLabel = bindingGo.GetComponent<TextMeshProUGUI>();
                SetField(fixture.View, "bindingLabel", fixture.BindingLabel);
                SetField(fixture.View, "bindingRoot", fixture.BindingRoot);

                fixture.View.SetPendingCount(0);
                return fixture;
            }

            public void Destroy()
            {
                Object.DestroyImmediate(this.root);
            }

            private static void SetField(object target, string fieldName, object value)
            {
                var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(field, Is.Not.Null, fieldName);
                field.SetValue(target, value);
            }
        }
    }
}
