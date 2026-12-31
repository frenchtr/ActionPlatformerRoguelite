using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingEnemyIndicator;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class RemainingEnemyIndicatorViewTests
    {
        [Test]
        public void Show_RotatesOnlyTheArrow_AndKeepsTheCountUpright()
        {
            var fixture = Fixture.Create();

            fixture.View.Show(new Vector2(-76f, 0f), 90f, 1);

            Assert.AreEqual("1", fixture.CountLabel.text);
            Assert.That(Quaternion.Angle(fixture.Marker.localRotation, Quaternion.identity), Is.LessThan(0.01f));
            Assert.That(
                Quaternion.Angle(fixture.Arrow.localRotation, Quaternion.Euler(0f, 0f, 90f)),
                Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(fixture.Badge.localRotation, Quaternion.identity), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(fixture.CountLabel.rectTransform.localRotation, Quaternion.identity), Is.LessThan(0.01f));
            Assert.AreEqual(52f, fixture.Badge.anchoredPosition.x, 0.001f);
            Assert.AreEqual(4f, fixture.Badge.anchoredPosition.y, 0.001f);

            fixture.Destroy();
        }

        [Test]
        public void Show_PointingDown_KeepsTheBadgeUprightAndInward()
        {
            var fixture = Fixture.Create();

            fixture.View.Show(new Vector2(0f, -26f), 180f, 3);

            Assert.That(Quaternion.Angle(fixture.Badge.localRotation, Quaternion.identity), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(fixture.CountLabel.rectTransform.localRotation, Quaternion.identity), Is.LessThan(0.01f));
            Assert.AreEqual(0f, fixture.Badge.anchoredPosition.x, 0.001f);
            Assert.AreEqual(56f, fixture.Badge.anchoredPosition.y, 0.001f);

            fixture.Destroy();
        }

        private sealed class Fixture
        {
            public RemainingEnemyIndicatorView View { get; private set; }

            public RectTransform Marker { get; private set; }

            public RectTransform Arrow { get; private set; }

            public RectTransform Badge { get; private set; }

            public TextMeshProUGUI CountLabel { get; private set; }

            private GameObject root;

            public static Fixture Create()
            {
                var fixture = new Fixture();
                fixture.root = new GameObject("RemainingEnemyIndicator", typeof(RectTransform), typeof(CanvasGroup));
                fixture.root.SetActive(false);

                var markerGo = new GameObject("Marker", typeof(RectTransform));
                markerGo.transform.SetParent(fixture.root.transform, false);
                fixture.Marker = markerGo.GetComponent<RectTransform>();

                var arrowGo = new GameObject("Arrow", typeof(RectTransform));
                arrowGo.transform.SetParent(markerGo.transform, false);
                fixture.Arrow = arrowGo.GetComponent<RectTransform>();
                fixture.Arrow.pivot = new Vector2(0.5f, 1f);
                fixture.Arrow.sizeDelta = new Vector2(32f, 32f);
                fixture.Arrow.anchoredPosition = new Vector2(0f, 4f);

                var badgeGo = new GameObject("Badge", typeof(RectTransform));
                badgeGo.transform.SetParent(markerGo.transform, false);
                fixture.Badge = badgeGo.GetComponent<RectTransform>();
                fixture.Badge.anchoredPosition = new Vector2(0f, -48f);

                var countGo = new GameObject("Count", typeof(RectTransform), typeof(TextMeshProUGUI));
                countGo.transform.SetParent(badgeGo.transform, false);
                fixture.CountLabel = countGo.GetComponent<TextMeshProUGUI>();

                fixture.View = fixture.root.AddComponent<RemainingEnemyIndicatorView>();
                SetField(fixture.View, "canvasGroup", fixture.root.GetComponent<CanvasGroup>());
                SetField(fixture.View, "marker", fixture.Marker);
                SetField(fixture.View, "arrow", fixture.Arrow);
                SetField(fixture.View, "badge", fixture.Badge);
                SetField(fixture.View, "countLabel", fixture.CountLabel);

                fixture.root.SetActive(true);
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
