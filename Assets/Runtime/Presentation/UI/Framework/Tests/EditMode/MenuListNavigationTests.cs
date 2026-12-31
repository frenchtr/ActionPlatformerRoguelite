using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class MenuListNavigationTests
    {
        private GameObject eventSystemGo;
        private EventSystem eventSystem;
        private readonly List<GameObject> created = new();

        [SetUp]
        public void SetUp()
        {
            this.eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
            this.eventSystem = this.eventSystemGo.GetComponent<EventSystem>();
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = this.created.Count - 1; i >= 0; i--)
            {
                if (this.created[i] != null)
                {
                    Object.DestroyImmediate(this.created[i]);
                }
            }

            if (this.eventSystemGo != null)
            {
                Object.DestroyImmediate(this.eventSystemGo);
            }
        }

        [Test]
        public void FirstIndex_ReturnsTheMatchingRow()
        {
            var rows = new List<bool> { false, true };
            Assert.That(MenuListNavigation.FirstIndex(rows, row => row), Is.EqualTo(1));
            Assert.That(MenuListNavigation.FirstIndex(rows, row => !row), Is.EqualTo(0));
            Assert.That(MenuListNavigation.FirstIndex<bool>(null, row => row), Is.EqualTo(-1));
        }

        [Test]
        public void WireVertical_LinksHeaderAndRows()
        {
            var header = this.CreateButton("Close");
            var first = this.CreateButton("First");
            var second = this.CreateButton("Second");
            var rows = new List<Button> { first, second };

            MenuListNavigation.WireVertical(rows, header);

            Assert.That(header.navigation.mode, Is.EqualTo(Navigation.Mode.Explicit));
            Assert.That(header.navigation.selectOnDown, Is.SameAs(first));
            Assert.That(first.navigation.selectOnUp, Is.SameAs(header));
            Assert.That(first.navigation.selectOnDown, Is.SameAs(second));
            Assert.That(second.navigation.selectOnUp, Is.SameAs(first));
            Assert.That(second.navigation.selectOnDown, Is.Null);
        }

        [Test]
        public void Focus_SelectsThePreferredRow()
        {
            var header = this.CreateButton("Close");
            var first = this.CreateButton("First");
            var second = this.CreateButton("Second");

            MenuListNavigation.Focus(second, new List<Button> { first, second }, header);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(second.gameObject));
        }

        [Test]
        public void Focus_FallsBackToTheFirstRow()
        {
            var header = this.CreateButton("Close");
            var first = this.CreateButton("First");

            MenuListNavigation.Focus(null, new List<Button> { first }, header);

            Assert.That(this.eventSystem.currentSelectedGameObject, Is.SameAs(first.gameObject));
        }

        private Button CreateButton(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            this.created.Add(go);
            return go.GetComponent<Button>();
        }
    }
}
