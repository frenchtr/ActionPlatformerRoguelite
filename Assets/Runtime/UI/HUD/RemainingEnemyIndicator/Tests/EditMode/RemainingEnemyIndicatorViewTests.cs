using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RemainingEnemyIndicator;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class RemainingEnemyIndicatorViewTests
    {
        [Test]
        public void Show_CounterRotatesTheBadge_SoTheCountStaysUpright()
        {
            var fixture = Fixture.Create();

            fixture.View.Show(new Vector2(12f, -4f), 137f, 4);

            Assert.AreEqual("4", fixture.CountLabel.text);
            Assert.That(
                Quaternion.Angle(fixture.Marker.localRotation, Quaternion.Euler(0f, 0f, 137f)),
                Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(fixture.Badge.rotation, Quaternion.identity), Is.LessThan(0.01f));

            fixture.Destroy();
        }

        private sealed class Fixture
        {
            public RemainingEnemyIndicatorView View { get; private set; }

            public RectTransform Marker { get; private set; }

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

                var badgeGo = new GameObject("Badge", typeof(RectTransform));
                badgeGo.transform.SetParent(markerGo.transform, false);
                fixture.Badge = badgeGo.GetComponent<RectTransform>();

                var countGo = new GameObject("Count", typeof(RectTransform), typeof(TextMeshProUGUI));
                countGo.transform.SetParent(badgeGo.transform, false);
                fixture.CountLabel = countGo.GetComponent<TextMeshProUGUI>();

                fixture.View = fixture.root.AddComponent<RemainingEnemyIndicatorView>();
                SetField(fixture.View, "canvasGroup", fixture.root.GetComponent<CanvasGroup>());
                SetField(fixture.View, "marker", fixture.Marker);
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
