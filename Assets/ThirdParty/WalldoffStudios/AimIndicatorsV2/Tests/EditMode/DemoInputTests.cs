using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class DemoInputTests
    {
        private const string DemoScenePath = "Assets/ThirdParty/WalldoffStudios/AimIndicatorsV2/Demo/Demo.unity";

        [Test]
        public void DemoScene_RoutesPointersThroughTheInputSystem()
        {
            var scene = EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Additive);
            try
            {
                EventSystem demoSystem = null;
                var systems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (var i = 0; i < systems.Length; i++)
                {
                    if (systems[i].gameObject.scene == scene)
                    {
                        demoSystem = systems[i];
                        break;
                    }
                }

                Assert.That(demoSystem, Is.Not.Null);
                var module = demoSystem.GetComponent<BaseInputModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(module.GetType().Name, Is.EqualTo("InputSystemUIInputModule"));

                var actions = new SerializedObject(module).FindProperty("m_ActionsAsset").objectReferenceValue;
                var path = actions == null ? string.Empty : AssetDatabase.GetAssetPath(actions);
                Assert.That(path, Does.Not.EndWith("InputSystem_Actions.inputactions"));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
