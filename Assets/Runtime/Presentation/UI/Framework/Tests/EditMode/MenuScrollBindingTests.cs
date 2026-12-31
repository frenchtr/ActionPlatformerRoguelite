using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    /// <summary>
    /// APR-214: right stick scrolls menus and no longer navigates them.
    /// </summary>
    public class MenuScrollBindingTests
    {
        private const string MenuScrollInputGuid = "c5e7a91b3d4f4a6e8b0c2d1f5a7e9b3c";
        private const string ProjectActionsGuid = "052faaac586de48259a63d0c4782560b";

        [Test]
        public void UiScroll_IsRightStickWithDeadzone_AndNavigateKeepsTheMouseWheel()
        {
            var path = Path.GetFullPath(
                Path.Combine(UnityEngine.Application.dataPath, "InputSystem_Actions.inputactions"));
            var json = File.ReadAllText(path);
            var uiStart = json.IndexOf("\"name\": \"UI\"");
            Assert.That(uiStart, Is.GreaterThanOrEqualTo(0));
            var uiJson = json.Substring(uiStart);

            Assert.That(uiJson, Does.Contain("\"name\": \"Scroll\""));
            Assert.That(
                Binding(uiJson, "Scroll", "<Gamepad>/rightStick"),
                Does.Contain("\"processors\": \"StickDeadzone\""));
            Assert.That(Binding(uiJson, "ScrollWheel", "<Mouse>/scroll"), Is.Not.Null);
            Assert.That(uiJson, Does.Not.Contain("<Gamepad>/rightStick/"));
            Assert.That(uiJson, Does.Contain("<Gamepad>/leftStick/up"));
            Assert.That(uiJson, Does.Contain("<Gamepad>/dpad"));
        }

        [Test]
        public void UIRoot_MenuScrollInput_ReferencesProjectActions()
        {
            var yaml = File.ReadAllText(
                Path.Combine(UnityEngine.Application.dataPath, "Runtime/Content/UI/UIRoot.prefab"));
            var index = yaml.IndexOf(MenuScrollInputGuid, StringComparison.Ordinal);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), "UIRoot EventSystem must have MenuScrollInput.");

            var block = yaml.Substring(index, Math.Min(600, yaml.Length - index));
            Assert.That(block, Does.Contain("pixelsPerSecond: 900"));
            Assert.That(
                block,
                Does.Contain($"guid: {ProjectActionsGuid}"),
                "MenuScrollInput must reference InputSystem_Actions.");
        }

        private static string Binding(string uiJson, string action, string path)
        {
            var match = Regex.Match(
                uiJson,
                "\"path\":\\s*\"" + Regex.Escape(path) + "\"[\\s\\S]*?\"action\":\\s*\"" + action + "\"");
            return match.Success ? match.Value : null;
        }
    }
}
