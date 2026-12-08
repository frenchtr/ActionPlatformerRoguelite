using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using UnityEngine;
using UnityEngine.EventSystems;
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

        [Test]
        public void SetRerollAvailable_False_KeepsRerollInactive()
        {
            var root = new GameObject("OfferingRoot");
            root.SetActive(false);
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var buttonGo = new GameObject("Card0", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(panel.transform, false);
            var rerollGo = new GameObject("Reroll", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            rerollGo.transform.SetParent(buttonGo.transform, false);

            var view = root.AddComponent<OfferingMenuView>();
            SetField(view, "root", panel);
            SetField(view, "cards", new[]
            {
                CreateCard(buttonGo.GetComponent<Button>(), rerollGo.GetComponent<Button>()),
            });
            root.SetActive(true);

            view.Show(new[]
            {
                new OfferingPresentation { Title = "A", Description = "Desc" },
            });
            view.SetRerollAvailable(new[] { false });

            Assert.IsFalse(rerollGo.activeSelf);
            Assert.IsTrue(view.AreChoicesInteractable);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void SetRerollAvailable_True_WithoutEntrance_EnablesWithChoice()
        {
            var root = new GameObject("OfferingRoot");
            root.SetActive(false);
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var buttonGo = new GameObject("Card0", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(panel.transform, false);
            var rerollGo = new GameObject("Reroll", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            rerollGo.transform.SetParent(buttonGo.transform, false);
            var rerollButton = rerollGo.GetComponent<Button>();

            var view = root.AddComponent<OfferingMenuView>();
            SetField(view, "root", panel);
            SetField(view, "cards", new[]
            {
                CreateCard(buttonGo.GetComponent<Button>(), rerollButton),
            });
            root.SetActive(true);

            view.Show(new[]
            {
                new OfferingPresentation { Title = "A", Description = "Desc" },
            });
            view.SetRerollAvailable(new[] { true });

            Assert.IsTrue(view.AreChoicesInteractable);
            Assert.IsTrue(rerollGo.activeSelf);
            Assert.IsTrue(rerollButton.interactable);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void WireControllerNavigation_LinksCardDownToReroll()
        {
            var root = new GameObject("OfferingRoot");
            root.SetActive(false);
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var buttonGo = new GameObject("Card0", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(panel.transform, false);
            var rerollGo = new GameObject("Reroll", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            rerollGo.transform.SetParent(buttonGo.transform, false);
            var cardButton = buttonGo.GetComponent<Button>();
            var rerollButton = rerollGo.GetComponent<Button>();

            var view = root.AddComponent<OfferingMenuView>();
            SetField(view, "root", panel);
            SetField(view, "cards", new[]
            {
                CreateCard(cardButton, rerollButton),
            });
            root.SetActive(true);

            view.Show(new[]
            {
                new OfferingPresentation { Title = "A", Description = "Desc" },
            });
            view.SetRerollAvailable(new[] { true });

            Assert.That(cardButton.navigation.mode, Is.EqualTo(Navigation.Mode.Explicit));
            Assert.That(cardButton.navigation.selectOnDown, Is.SameAs(rerollButton));
            Assert.That(rerollButton.navigation.selectOnUp, Is.SameAs(cardButton));

            Object.DestroyImmediate(root);
        }

        [Test]
        public void SetBackAvailable_LinksGoBackUnderTheCard_AndClickRaisesBack()
        {
            var root = new GameObject("OfferingRoot");
            root.SetActive(false);
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var buttonGo = new GameObject("Card0", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(panel.transform, false);
            var backGo = new GameObject("BackButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            backGo.transform.SetParent(panel.transform, false);
            backGo.SetActive(false);
            var cardButton = buttonGo.GetComponent<Button>();
            var backButton = backGo.GetComponent<Button>();

            var view = root.AddComponent<OfferingMenuView>();
            SetField(view, "root", panel);
            SetField(view, "cards", new[] { CreateCard(cardButton) });
            SetField(view, "backButton", backButton);
            root.SetActive(true);

            var backs = 0;
            view.BackChosen += () => backs++;
            view.SetBackAvailable(true);
            view.Show(new[]
            {
                new OfferingPresentation { Title = "A", Description = "Desc" },
            });

            Assert.IsTrue(backGo.activeSelf);
            Assert.IsTrue(backButton.interactable);
            Assert.That(cardButton.navigation.selectOnDown, Is.SameAs(backButton));
            Assert.That(backButton.navigation.selectOnUp, Is.SameAs(cardButton));

            backButton.onClick.Invoke();
            Assert.AreEqual(1, backs);

            view.Hide();
            Assert.IsFalse(backGo.activeSelf);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void TryRerollFocusedCard_WhenCardSelectedAndRerollAvailable_RaisesRerollChosen()
        {
            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
            var eventSystem = eventSystemGo.GetComponent<EventSystem>();
            var root = new GameObject("OfferingRoot");
            root.SetActive(false);
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var buttonGo = new GameObject("Card0", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(panel.transform, false);
            var rerollGo = new GameObject("Reroll", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            rerollGo.transform.SetParent(buttonGo.transform, false);
            var cardButton = buttonGo.GetComponent<Button>();
            var rerollButton = rerollGo.GetComponent<Button>();

            var view = root.AddComponent<OfferingMenuView>();
            SetField(view, "root", panel);
            SetField(view, "cards", new[]
            {
                CreateCard(cardButton, rerollButton),
            });
            root.SetActive(true);

            var rerollIndex = -1;
            view.RerollChosen += index => rerollIndex = index;

            view.Show(new[]
            {
                new OfferingPresentation { Title = "A", Description = "Desc" },
            });
            view.SetRerollAvailable(new[] { true });
            eventSystem.SetSelectedGameObject(cardButton.gameObject);

            Assert.That(view.TryRerollFocusedCard(), Is.True);
            Assert.That(rerollIndex, Is.EqualTo(0));

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(eventSystemGo);
        }

        private static OfferingCardView CreateCard(Button button, Button rerollButton = null)
        {
            var card = new OfferingCardView();
            SetField(card, "button", button);
            SetField(card, "rerollButton", rerollButton);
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
