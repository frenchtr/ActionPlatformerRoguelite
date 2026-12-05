using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.PendingOfferingBadge;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.PendingOfferingBadge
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

        private sealed class Fixture
        {
            public PendingOfferingBadgeView View { get; private set; }
            public CanvasGroup Group { get; private set; }
            public Button Button { get; private set; }
            public TextMeshProUGUI CountLabel { get; private set; }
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

                fixture.root.SetActive(true);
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
