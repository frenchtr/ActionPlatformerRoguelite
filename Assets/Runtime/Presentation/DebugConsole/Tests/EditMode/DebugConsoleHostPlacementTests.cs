using NUnit.Framework;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
{
    public sealed class DebugConsoleHostPlacementTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/DebugConsole/Debug Console.prefab";

        [Test]
        public void Adopt_ParentsTheConsoleUnderTheSystemLayerAndParksTheDimmerInThePanel()
        {
            var systemGo = new GameObject("System", typeof(RectTransform), typeof(Canvas), typeof(UILayer));
            var systemCanvas = systemGo.GetComponent<Canvas>();
            systemCanvas.overrideSorting = true;
            systemCanvas.sortingOrder = 4;
            systemGo.GetComponent<UILayer>().Configure(UILayerId.System, null);

            var rootGo = new GameObject("UIRoot");
            rootGo.SetActive(false);
            var uiRoot = rootGo.AddComponent<UIRoot>();
            var rootSerialized = new SerializedObject(uiRoot);
            rootSerialized.FindProperty("systemLayer").objectReferenceValue = systemGo.GetComponent<UILayer>();
            rootSerialized.ApplyModifiedPropertiesWithoutUndo();

            var parked = new GameObject("DebugConsoleSpawn");
            parked.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var instance = Object.Instantiate(prefab, parked.transform);
            var console = instance.GetComponent<QuantumConsole>();
            DebugConsoleStartup.Apply(console);
            // Keep Quantum Console from building its command table when the canvas is enabled.
            console.enabled = false;

            var hostGo = new GameObject("Application");
            hostGo.SetActive(false);
            var host = hostGo.AddComponent<DebugConsoleHost>();

            try
            {
                host.AdoptConsole(console, uiRoot);

                var canvas = instance.GetComponent<Canvas>();
                var raycaster = instance.GetComponent<GraphicRaycaster>();
                var container = instance.transform.Find("ConsoleRect");
                var dimmer = container.Find("Dim");
                var canvasData = new SerializedObject(canvas);

                Assert.That(instance.transform.parent, Is.EqualTo(systemGo.transform));
                Assert.That(instance.transform.IsChildOf(hostGo.transform), Is.False);
                Assert.That(canvasData.FindProperty("m_OverrideSorting").boolValue, Is.True);
                Assert.That(canvasData.FindProperty("m_SortingOrder").intValue, Is.EqualTo(4));
                Assert.That(raycaster.enabled, Is.False, "A closed console must not raycast above the menus.");
                Assert.That(dimmer, Is.Not.Null);
                Assert.That(dimmer.GetComponent<Image>().raycastTarget, Is.True);

                console.Deactivate();
                Assert.That(container.gameObject.activeSelf, Is.False);
                Assert.That(dimmer.gameObject.activeInHierarchy, Is.False);
            }
            finally
            {
                if (instance != null)
                {
                    Object.DestroyImmediate(instance);
                }

                if (parked != null)
                {
                    Object.DestroyImmediate(parked);
                }

                Object.DestroyImmediate(hostGo);
                Object.DestroyImmediate(rootGo);
                Object.DestroyImmediate(systemGo);
            }
        }
    }
}
