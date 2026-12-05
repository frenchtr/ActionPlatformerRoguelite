using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.ExperienceBar
{
    public class ExperienceBarPendingOfferingTests
    {
        [Test]
        public void SetPendingOfferingCount_ShowsBadgeAndCount_WhenPositive()
        {
            var fixture = Fixture.Create();

            fixture.View.SetPendingOfferingCount(2);

            Assert.IsTrue(fixture.Badge.activeSelf);
            Assert.AreEqual(1f, fixture.Group.alpha);
            Assert.AreEqual("2", fixture.CountLabel.text);
            Assert.IsTrue(fixture.Button.interactable);

            fixture.Destroy();
        }

        [Test]
        public void SetPendingOfferingCount_HidesBadge_WhenZero()
        {
            var fixture = Fixture.Create();
            fixture.View.SetPendingOfferingCount(3);

            fixture.View.SetPendingOfferingCount(0);

            Assert.IsTrue(fixture.Badge.activeSelf);
            Assert.AreEqual(0f, fixture.Group.alpha);
            Assert.IsFalse(fixture.Button.interactable);

            fixture.Destroy();
        }

        [Test]
        public void PendingOfferingButton_RaisesClickedEvent()
        {
            var fixture = Fixture.Create();
            fixture.View.SetPendingOfferingCount(1);
            var clicked = 0;
            fixture.View.PendingOfferingsClicked += () => clicked++;

            fixture.Button.onClick.Invoke();

            Assert.AreEqual(1, clicked);
            fixture.Destroy();
        }

        private sealed class Fixture
        {
            public ExperienceBarView View { get; private set; }
            public GameObject Badge { get; private set; }
            public CanvasGroup Group { get; private set; }
            public Button Button { get; private set; }
            public TextMeshProUGUI CountLabel { get; private set; }
            private GameObject root;

            public static Fixture Create()
            {
                var fixture = new Fixture();
                fixture.root = new GameObject("ExperienceBar");
                fixture.root.SetActive(false);

                fixture.Badge = new GameObject(
                    "PendingOfferingBadge",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Button),
                    typeof(CanvasGroup));
                fixture.Badge.transform.SetParent(fixture.root.transform, false);
                fixture.Button = fixture.Badge.GetComponent<Button>();
                fixture.Group = fixture.Badge.GetComponent<CanvasGroup>();

                var countGo = new GameObject("Count", typeof(RectTransform), typeof(TextMeshProUGUI));
                countGo.transform.SetParent(fixture.Badge.transform, false);
                fixture.CountLabel = countGo.GetComponent<TextMeshProUGUI>();

                fixture.View = fixture.root.AddComponent<ExperienceBarView>();
                SetField(fixture.View, "pendingOfferingBadge", fixture.Badge);
                SetField(fixture.View, "pendingOfferingBadgeGroup", fixture.Group);
                SetField(fixture.View, "pendingOfferingButton", fixture.Button);
                SetField(fixture.View, "pendingOfferingCountLabel", fixture.CountLabel);

                fixture.root.SetActive(true);
                fixture.View.SetPendingOfferingCount(0);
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
