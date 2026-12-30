using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.InteractPrompt
{
    public class InteractPromptViewTests
    {
        [Test]
        public void Show_ReplacesAHardcodedKey_WithTheInteractGlyph()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/InputSystem_Actions.inputactions");
            var root = new GameObject("InteractPrompt", typeof(RectTransform), typeof(InteractPromptView));
            root.SetActive(false);
            try
            {
                var panel = new GameObject("Panel", typeof(RectTransform));
                panel.transform.SetParent(root.transform, false);
                var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelGo.transform.SetParent(panel.transform, false);
                var label = labelGo.GetComponent<TextMeshProUGUI>();
                var view = root.GetComponent<InteractPromptView>();
                Set(view, "root", panel);
                Set(view, "labelText", label);
                Set(view, "actions", asset);

                view.Show("[E] Shop");

                Assert.That(label.text, Is.EqualTo("<sprite name=\"e\">  Shop"));
                Assert.That(label.color, Is.EqualTo(DialogChromePalette.Ink));
                Assert.That(panel.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void Set(object target, string field, object value)
        {
            typeof(InteractPromptView).GetField(
                field,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
