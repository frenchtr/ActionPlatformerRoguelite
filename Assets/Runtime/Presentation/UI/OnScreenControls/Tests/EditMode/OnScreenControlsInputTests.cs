using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.OnScreenControls;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.OnScreenControls
{
    public class OnScreenControlsInputTests
    {
        [Test]
        public void Bind_LeavesTheSharedPlayerMapAlone()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            var sharedPlayer = asset.FindActionMap("Player", true);
            sharedPlayer.Disable();

            var go = new GameObject("OnScreenControls");
            try
            {
                var visualizer = go.AddComponent<OnScreenControlsVisualizer>();
                var serialized = new SerializedObject(visualizer);
                serialized.FindProperty("actions").objectReferenceValue = asset;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                typeof(OnScreenControlsVisualizer)
                    .GetMethod("BindActions", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(visualizer, null);

                Assert.That(sharedPlayer.enabled, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
