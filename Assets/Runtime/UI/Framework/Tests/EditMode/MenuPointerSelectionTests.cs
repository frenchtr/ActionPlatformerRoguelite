using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    /// <summary>
    /// APR-227: clicking a menu control that cannot take focus must not drop controller selection.
    /// </summary>
    public class MenuPointerSelectionTests
    {
        private GameObject eventSystemGo;
        private EventSystem eventSystem;
        private GameObject screenGo;
        private GameObject previousGo;
        private GameObject soldGo;
        private GameObject scrollbarGo;

        [SetUp]
        public void SetUp()
        {
            this.eventSystemGo = new GameObject(nameof(EventSystem), typeof(EventSystem));
            this.eventSystem = this.eventSystemGo.GetComponent<EventSystem>();
            this.screenGo = new GameObject("Screen", typeof(RectTransform), typeof(TestScreen));
            this.previousGo = this.CreateButton("Previous");
            this.soldGo = this.CreateButton("Sold");
            this.soldGo.GetComponent<Button>().interactable = false;
            this.scrollbarGo = new GameObject("Scrollbar", typeof(RectTransform), typeof(Scrollbar));
            this.scrollbarGo.transform.SetParent(this.screenGo.transform, false);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.screenGo != null)
            {
                Object.DestroyImmediate(this.screenGo);
            }

            if (this.eventSystemGo != null)
            {
                Object.DestroyImmediate(this.eventSystemGo);
            }
        }

        [Test]
        public void PressOnNonInteractableButton_RestoresPreviousSelection()
        {
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.previousGo, this.soldGo);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(this.previousGo));
        }

        [Test]
        public void PressOnScrollbar_RestoresPreviousSelection()
        {
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.previousGo, this.scrollbarGo);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(this.previousGo));
        }

        [Test]
        public void PressOnInteractableButtonWithNoNavigation_SelectsThatButton()
        {
            var plainGo = this.CreateButton("Plain");
            var plain = plainGo.GetComponent<Button>();
            plain.navigation = new Navigation { mode = Navigation.Mode.None };
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.previousGo, plainGo);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(plainGo));
        }

        [Test]
        public void PressOffAnyControl_LeavesSelectionCleared()
        {
            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Image));
            labelGo.transform.SetParent(this.screenGo.transform, false);
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.previousGo, labelGo);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.Null);
        }

        [Test]
        public void PressWhenSelectionAlreadyMoved_KeepsTheNewSelection()
        {
            this.eventSystem.SetSelectedGameObject(this.previousGo);

            MenuPointerSelection.Apply(this.eventSystem, this.soldGo, this.soldGo);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(this.previousGo));
        }

        [Test]
        public void PressOnDisabledSelection_MovesToTheNextUsableControl()
        {
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.soldGo, this.soldGo);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(this.previousGo));
        }

        [Test]
        public void UIRoot_EventSystem_HasMenuPointerSelectionGuard()
        {
            var yaml = System.IO.File.ReadAllText(
                System.IO.Path.Combine(
                    UnityEngine.Application.dataPath,
                    "Runtime/UI/UIRoot.prefab"));

            Assert.That(yaml, Does.Contain("a7c3e91d4b2f4e6a8c1d5f0e9b3a7c41"));
        }

        private GameObject CreateButton(string name)
        {
            var buttonGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(this.screenGo.transform, false);
            return buttonGo;
        }

        private sealed class TestScreen : UIScreen
        {
        }
    }
}
