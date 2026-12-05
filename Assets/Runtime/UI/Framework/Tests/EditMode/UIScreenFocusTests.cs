using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class UIScreenFocusTests
    {
        private GameObject eventSystemGo;
        private EventSystem eventSystem;
        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            this.eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
            this.eventSystem = this.eventSystemGo.GetComponent<EventSystem>();
            this.root = new GameObject("ScreenRoot", typeof(RectTransform));
        }

        [TearDown]
        public void TearDown()
        {
            if (this.root != null)
            {
                Object.DestroyImmediate(this.root);
            }

            if (this.eventSystemGo != null)
            {
                Object.DestroyImmediate(this.eventSystemGo);
            }
        }

        [Test]
        public void SelectFirst_SelectsFirstInteractableButton_SkipsScrollbar()
        {
            var scrollbarGo = new GameObject("Scrollbar", typeof(RectTransform), typeof(Scrollbar));
            scrollbarGo.transform.SetParent(this.root.transform, false);

            var buttonGo = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(this.root.transform, false);

            UIScreenFocus.SelectFirst(this.root.transform);

            Assert.AreSame(buttonGo, this.eventSystem.currentSelectedGameObject);
        }

        [Test]
        public void SelectFirst_SkipsNonInteractableButtons()
        {
            var disabledGo = new GameObject("Disabled", typeof(RectTransform), typeof(Image), typeof(Button));
            disabledGo.transform.SetParent(this.root.transform, false);
            disabledGo.GetComponent<Button>().interactable = false;

            var enabledGo = new GameObject("Enabled", typeof(RectTransform), typeof(Image), typeof(Button));
            enabledGo.transform.SetParent(this.root.transform, false);

            UIScreenFocus.SelectFirst(this.root.transform);

            Assert.AreSame(enabledGo, this.eventSystem.currentSelectedGameObject);
        }

        [Test]
        public void Clear_ClearsCurrentSelection()
        {
            var buttonGo = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(this.root.transform, false);
            this.eventSystem.SetSelectedGameObject(buttonGo);

            UIScreenFocus.Clear();

            Assert.IsNull(this.eventSystem.currentSelectedGameObject);
        }
    }
}
