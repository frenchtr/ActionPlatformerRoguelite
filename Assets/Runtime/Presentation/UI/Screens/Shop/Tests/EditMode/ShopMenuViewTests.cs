using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Shop;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Shop
{
    public sealed class ShopMenuViewTests
    {
        [Test]
        public void Refresh_AfterSelectedCardSold_MovesFocusToUsableControl()
        {
            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
            var eventSystem = eventSystemGo.GetComponent<EventSystem>();

            var root = new GameObject("ShopRoot", typeof(RectTransform));
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);

            var card0Go = new GameObject("Card0", typeof(RectTransform), typeof(Image), typeof(Button));
            card0Go.transform.SetParent(panel.transform, false);
            var card1Go = new GameObject("Card1", typeof(RectTransform), typeof(Image), typeof(Button));
            card1Go.transform.SetParent(panel.transform, false);
            var leaveGo = new GameObject("Leave", typeof(RectTransform), typeof(Image), typeof(Button));
            leaveGo.transform.SetParent(panel.transform, false);

            var view = root.AddComponent<ShopMenuView>();
            SetField(view, "root", panel);
            SetField(view, "leaveButton", leaveGo.GetComponent<Button>());
            SetField(view, "cards", new[]
            {
                CreateCard(card0Go.GetComponent<Button>()),
                CreateCard(card1Go.GetComponent<Button>()),
            });

            view.Show(
                new[]
                {
                    new ShopPresentation { Title = "A", Price = 10, IsSold = false, CanAfford = true },
                    new ShopPresentation { Title = "B", Price = 10, IsSold = false, CanAfford = true },
                },
                goldBalance: 50);

            eventSystem.SetSelectedGameObject(card0Go);

            view.Refresh(
                new[]
                {
                    new ShopPresentation { Title = "A", Price = 10, IsSold = true, CanAfford = false },
                    new ShopPresentation { Title = "B", Price = 10, IsSold = false, CanAfford = true },
                },
                goldBalance: 40);

            Assert.That(card0Go.GetComponent<Button>().interactable, Is.False);
            Assert.That(card1Go.GetComponent<Button>().interactable, Is.True);
            Assert.That(eventSystem.currentSelectedGameObject, Is.SameAs(card1Go));

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(eventSystemGo);
        }

        [Test]
        public void Refresh_UnaffordableUnsold_KeepsCardInteractableForNavigation()
        {
            var root = new GameObject("ShopRoot", typeof(RectTransform));
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var cardGo = new GameObject("Card0", typeof(RectTransform), typeof(Image), typeof(Button));
            cardGo.transform.SetParent(panel.transform, false);
            var leaveGo = new GameObject("Leave", typeof(RectTransform), typeof(Image), typeof(Button));
            leaveGo.transform.SetParent(panel.transform, false);

            var view = root.AddComponent<ShopMenuView>();
            SetField(view, "root", panel);
            SetField(view, "leaveButton", leaveGo.GetComponent<Button>());
            SetField(view, "cards", new[] { CreateCard(cardGo.GetComponent<Button>()) });

            view.Show(
                new[]
                {
                    new ShopPresentation { Title = "A", Price = 99, IsSold = false, CanAfford = false },
                },
                goldBalance: 1);

            Assert.That(cardGo.GetComponent<Button>().interactable, Is.True);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ShopPrefab_AssignsTheSharedInputActions()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/Content/UI/Screens/Shop/ShopMenu.prefab");
            var view = prefab.GetComponent<ShopMenuView>();
            var actions = new SerializedObject(view).FindProperty("actions");
            Assert.That(actions.objectReferenceValue, Is.Not.Null);
            Assert.That(actions.objectReferenceValue.name, Is.EqualTo("InputSystem_Actions"));
        }

        private static ShopCardView CreateCard(Button button)
        {
            var card = new ShopCardView();
            SetField(card, "button", button);
            return card;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(
                name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }
    }
}
