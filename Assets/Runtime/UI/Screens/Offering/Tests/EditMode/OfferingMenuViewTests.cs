using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using UnityEditor;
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
        public void Cancel_WhenChoicesAreInteractable_RaisesBack_AndIgnoresItWhileLocked()
        {
            var root = new GameObject("OfferingRoot");
            root.SetActive(false);
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var buttonGo = new GameObject("Card0", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(panel.transform, false);

            var view = root.AddComponent<OfferingMenuView>();
            SetField(view, "root", panel);
            SetField(view, "cards", new[] { CreateCard(buttonGo.GetComponent<Button>()) });
            root.SetActive(true);

            var backs = 0;
            view.BackChosen += () => backs++;
            Invoke(view, "NotifyCancelPressed");
            Assert.AreEqual(0, backs, "Cancel before the draft is shown must not close it");

            view.Show(new[]
            {
                new OfferingPresentation { Title = "A", Description = "Desc" },
            });
            Invoke(view, "NotifyCancelPressed");
            Assert.AreEqual(1, backs);

            SetField(view, "choicesInteractable", false);
            Invoke(view, "NotifyCancelPressed");
            Assert.AreEqual(1, backs, "Cancel during the entrance must not close the draft");

            Object.DestroyImmediate(root);
        }

        [Test]
        public void UiCancel_IsTheGoBackBinding()
        {
            var path = Path.GetFullPath(
                Path.Combine(UnityEngine.Application.dataPath, "InputSystem_Actions.inputactions"));
            var json = File.ReadAllText(path);
            var uiStart = json.IndexOf("\"name\": \"UI\"");
            var debugStart = json.IndexOf("\"name\": \"Debug\"");
            Assert.That(uiStart, Is.GreaterThanOrEqualTo(0));
            Assert.That(debugStart, Is.GreaterThan(uiStart));
            var uiJson = json.Substring(uiStart, debugStart - uiStart);
            var match = Regex.Match(
                uiJson,
                "\"path\":\\s*\"(\\*/\\{Cancel\\})\"[\\s\\S]*?\"action\":\\s*\"Cancel\"");
            Assert.That(match.Success, Is.True, "UI/Cancel should bind */{Cancel}");
        }

        [Test]
        public void OfferingPrefab_AssignsTheSharedInputActions()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/UI/Screens/Offering/OfferingMenu.prefab");
            var view = prefab.GetComponent<OfferingMenuView>();
            var actions = new SerializedObject(view).FindProperty("actions");
            Assert.That(actions, Is.Not.Null);
            Assert.That(actions.objectReferenceValue, Is.Not.Null);
            Assert.That(actions.objectReferenceValue.name, Is.EqualTo("InputSystem_Actions"));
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

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, methodName);
            method.Invoke(target, null);
        }
    }
}
