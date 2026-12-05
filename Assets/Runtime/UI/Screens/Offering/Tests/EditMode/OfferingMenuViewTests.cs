using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Offering
{
    public class OfferingMenuViewTests
    {
        [Test]
        public void Show_WithoutEntranceTargets_EnablesChoicesImmediately()
        {
            var root = new GameObject("OfferingRoot");
            root.SetActive(false);

            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);

            var buttonGo = new GameObject("Card0", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(panel.transform, false);

            var view = root.AddComponent<OfferingMenuView>();
            SetField(view, "root", panel);
            SetField(view, "cards", new[]
            {
                CreateCard(buttonGo.GetComponent<Button>()),
            });

            root.SetActive(true);

            view.Show(new[]
            {
                new OfferingPresentation { Title = "A", Description = "Desc" },
            });

            Assert.IsTrue(view.IsVisible);
            Assert.IsTrue(view.AreChoicesInteractable);

            Object.DestroyImmediate(root);
        }

        private static OfferingCardView CreateCard(Button button)
        {
            var card = new OfferingCardView();
            SetField(card, "button", button);
            return card;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }
    }
}
