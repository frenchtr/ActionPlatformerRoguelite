#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode.UI.Framework
{
    public class UiEventSystemHostPlayModeTests
    {
        private const string UIRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";

        private GameObject uiRootInstance;
        private GameObject decoyGo;

        [TearDown]
        public void TearDown()
        {
            if (this.uiRootInstance != null)
            {
                Object.Destroy(this.uiRootInstance);
                this.uiRootInstance = null;
            }

            if (this.decoyGo != null)
            {
                Object.Destroy(this.decoyGo);
                this.decoyGo = null;
            }
        }

        [UnityTest]
        public IEnumerator ApplicationHost_ProvidesExactlyOneEventSystem()
        {
            yield return null;

            Assert.IsNotNull(ApplicationManager.Instance);
            Assert.IsNotNull(
                ApplicationManager.Instance.GetComponent<UiEventSystemHost>(),
                "Application should host UiEventSystemHost.");

            var systems = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            Assert.AreEqual(1, systems.Length, "Process should have exactly one EventSystem.");
            Assert.AreSame(
                ApplicationManager.Instance.transform,
                systems[0].transform.parent,
                "Owned EventSystem should live under Application.");
        }

        [UnityTest]
        public IEnumerator InstantiatingUIRootPrefab_DoesNotCreateSecondEventSystem()
        {
            yield return null;

            var before = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            Assert.AreEqual(1, before.Length);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UIRootPrefabPath);
            Assert.IsNotNull(prefab);

            this.uiRootInstance = Object.Instantiate(prefab);
            Assert.IsNotNull(this.uiRootInstance.GetComponent<UIRoot>());
            yield return null;

            var after = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            Assert.AreEqual(1, after.Length, "UIRoot must not introduce a second EventSystem.");
            Assert.AreSame(before[0], after[0]);
        }

        [UnityTest]
        public IEnumerator CullDuplicateEventSystems_RemovesExtrasImmediately()
        {
            yield return null;

            var host = ApplicationManager.Instance.GetComponent<UiEventSystemHost>();
            Assert.IsNotNull(host);

            this.decoyGo = new GameObject("DecoyEventSystem", typeof(EventSystem));
            Assert.GreaterOrEqual(
                Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
                2);

            typeof(UiEventSystemHost)
                .GetMethod(
                    "CullDuplicateEventSystems",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(host, null);

            var systems = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            Assert.AreEqual(1, systems.Length);
            this.decoyGo = null;
        }
    }
}
#endif
