using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class UiEventSystemHostTests
    {
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

        private GameObject hostGo;
        private GameObject decoyGo;

        [TearDown]
        public void TearDown()
        {
            if (this.hostGo != null)
            {
                Object.DestroyImmediate(this.hostGo);
                this.hostGo = null;
            }

            if (this.decoyGo != null)
            {
                Object.DestroyImmediate(this.decoyGo);
                this.decoyGo = null;
            }

            // Sweep any leftover EventSystems from a failed assertion.
            foreach (var system in Object.FindObjectsByType<EventSystem>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(system.gameObject);
            }
        }

        [Test]
        public void Awake_CreatesOwnedEventSystem_WiredToProjectUiMap()
        {
            var host = this.CreateHost();

            var systems = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            Assert.AreEqual(1, systems.Length);
            Assert.IsNotNull(systems[0]);
            Assert.AreSame(host.transform, systems[0].transform.parent);

            var module = systems[0].GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            Assert.IsNotNull(module);
            Assert.AreSame(
                AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath),
                module.actionsAsset);
            Assert.IsNotNull(module.point);
            Assert.IsNotNull(module.leftClick);
            Assert.AreEqual("Point", module.point.action.name);
            Assert.AreEqual("Click", module.leftClick.action.name);
        }

        [Test]
        public void Awake_DestroysPreExistingDuplicateEventSystems()
        {
            this.decoyGo = new GameObject("DecoyEventSystem", typeof(EventSystem));
            Assert.AreEqual(
                1,
                Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);

            this.CreateHost();

            var systems = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            Assert.AreEqual(1, systems.Length);
            Assert.AreNotSame(this.decoyGo, systems[0].gameObject);
            Assert.IsTrue(this.decoyGo == null || this.decoyGo.Equals(null));
            this.decoyGo = null;
        }

        private UiEventSystemHost CreateHost()
        {
            this.hostGo = new GameObject("UiEventSystemHost");
            this.hostGo.SetActive(false);
            var host = this.hostGo.AddComponent<UiEventSystemHost>();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            Assert.IsNotNull(actions);
            typeof(UiEventSystemHost)
                .GetField("inputActions", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(host, actions);
            this.hostGo.SetActive(true);
            return host;
        }
    }
}
