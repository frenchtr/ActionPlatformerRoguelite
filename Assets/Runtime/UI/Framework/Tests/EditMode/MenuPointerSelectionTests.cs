using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    /// <summary>
    /// APR-227: a click while a menu is open keeps the highlight.
    /// A chip moves it. Padding, the dimmer, and a HUD graphic in front leave it.
    /// Closing the menu stays cleared.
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
        public void PressOnMenuPadding_RestoresPreviousSelection()
        {
            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Image));
            labelGo.transform.SetParent(this.screenGo.transform, false);
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.previousGo, labelGo);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(this.previousGo));
        }

        [Test]
        public void PressOnRowChip_SelectsThatRow()
        {
            var rowGo = this.CreateButton("Arc");
            var chipGo = new GameObject("Buy", typeof(RectTransform), typeof(Image));
            chipGo.transform.SetParent(rowGo.transform, false);
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.previousGo, chipGo);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(rowGo));
        }

        [Test]
        public void PressWithNoHit_RestoresSelectionInsideOpenMenu()
        {
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.previousGo, null);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(this.previousGo));
        }

        [Test]
        public void PressOnDimmer_RestoresPreviousSelection()
        {
            var dimmerGo = new GameObject("Dimmer", typeof(RectTransform), typeof(Image));
            dimmerGo.transform.SetParent(this.screenGo.transform, false);
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.previousGo, dimmerGo);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(this.previousGo));
        }

        [Test]
        public void PressOutsideMenu_RestoresPreviousSelection()
        {
            var outsideGo = new GameObject("Outside", typeof(RectTransform), typeof(Image), typeof(Button));
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.previousGo, outsideGo);

            Object.DestroyImmediate(outsideGo);
            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(this.previousGo));
        }

        [Test]
        public void PressAfterMenuClosed_StaysCleared()
        {
            this.screenGo.SetActive(false);
            this.eventSystem.SetSelectedGameObject(null);

            MenuPointerSelection.Apply(this.eventSystem, this.previousGo, null);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.Null);
        }

        [Test]
        public void ChooseHit_PrefersTheMenuButtonBehindAHudGraphic()
        {
            var hudGo = new GameObject("Vignette", typeof(RectTransform), typeof(Image));
            var rowGo = this.CreateButton("Arc");
            var results = new System.Collections.Generic.List<RaycastResult>
            {
                new RaycastResult { gameObject = hudGo },
                new RaycastResult { gameObject = rowGo },
            };

            var hit = MenuPointerSelection.ChooseHit(results);

            Object.DestroyImmediate(hudGo);
            Assert.That(hit, Is.SameAs(rowGo));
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
        public void HubRow_EquipChip_ReceivesRaycasts()
        {
            AssertChipRaycasts("Runtime/UI/Hub/SignatureAbility/SignatureAbilityRow.prefab");
            AssertChipRaycasts("Runtime/UI/Hub/StartingWeapon/StartingWeaponRow.prefab");
            AssertChipRaycasts("Runtime/UI/Hub/MetaShop/MetaShopRow.prefab");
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

        private static void AssertChipRaycasts(string assetPath)
        {
            var yaml = System.IO.File.ReadAllText(
                System.IO.Path.Combine(UnityEngine.Application.dataPath, assetPath));
            var buy = yaml.IndexOf("m_Name: Buy", System.StringComparison.Ordinal);
            Assert.That(buy, Is.GreaterThanOrEqualTo(0), assetPath);
            var image = yaml.IndexOf("m_RaycastTarget:", buy, System.StringComparison.Ordinal);
            Assert.That(image, Is.GreaterThanOrEqualTo(0), assetPath);
            Assert.That(yaml.Substring(image, "m_RaycastTarget: 1".Length), Is.EqualTo("m_RaycastTarget: 1"), assetPath);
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
