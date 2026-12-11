using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public sealed class ControlSchemeBindingTests
    {
        [Test]
        public void Backstep_IsButtonEast_AndDashKeepsRightBumper()
        {
            var bindings = this.LoadPlayerBindings();

            AssertHas(bindings, "Dash", "<Keyboard>/leftShift");
            AssertHas(bindings, "Dash", "<Gamepad>/rightShoulder");
            AssertDoesNotHave(bindings, "Dash", "<Gamepad>/buttonEast");

            AssertHas(bindings, "Backstep", "<Keyboard>/leftCtrl");
            AssertHas(bindings, "Backstep", "<Gamepad>/buttonEast");
            AssertDoesNotHave(bindings, "Backstep", "<Gamepad>/rightStickPress");
        }

        [Test]
        public void PlayerMap_MatchesDocumentedControlScheme()
        {
            var bindings = this.LoadPlayerBindings();

            AssertHas(bindings, "Move", "<Gamepad>/leftStick");
            AssertHas(bindings, "Move", "<Keyboard>/a");
            AssertHas(bindings, "Move", "<Keyboard>/d");
            AssertHas(bindings, "Move", "<Keyboard>/leftArrow");
            AssertHas(bindings, "Move", "<Keyboard>/rightArrow");
            AssertDoesNotHave(bindings, "Move", "<Keyboard>/w");
            AssertDoesNotHave(bindings, "Move", "<Keyboard>/s");

            AssertHas(bindings, "VerticalAim", "<Gamepad>/leftStick/y");
            AssertHas(bindings, "VerticalAim", "<Keyboard>/w");
            AssertHas(bindings, "VerticalAim", "<Keyboard>/s");

            AssertHas(bindings, "Jump", "<Keyboard>/space");
            AssertHas(bindings, "Jump", "<Gamepad>/buttonSouth");

            AssertHas(bindings, "Dash", "<Keyboard>/leftShift");
            AssertHas(bindings, "Dash", "<Gamepad>/rightShoulder");
            AssertDoesNotHave(bindings, "Dash", "<Gamepad>/buttonEast");

            AssertHas(bindings, "Backstep", "<Keyboard>/leftCtrl");
            AssertHas(bindings, "Backstep", "<Gamepad>/buttonEast");
            AssertDoesNotHave(bindings, "Backstep", "<Gamepad>/rightStickPress");

            AssertHas(bindings, "Attack", "<Mouse>/leftButton");
            AssertHas(bindings, "Attack", "<Keyboard>/j");
            AssertHas(bindings, "Attack", "<Gamepad>/rightTrigger");
            AssertHas(bindings, "Attack", "<Gamepad>/buttonWest");

            AssertHas(bindings, "Ability", "<Keyboard>/q");
            AssertHas(bindings, "Ability", "<Gamepad>/leftShoulder");

            AssertHas(bindings, "Block", "<Mouse>/rightButton");
            AssertHas(bindings, "Block", "<Keyboard>/k");
            AssertHas(bindings, "Block", "<Gamepad>/leftTrigger");

            AssertHas(bindings, "Interact", "<Keyboard>/e");
            AssertHas(bindings, "Interact", "<Gamepad>/buttonNorth");

            AssertHas(bindings, "Pause", "<Keyboard>/escape");
            AssertHas(bindings, "Pause", "<Gamepad>/start");
        }

        private List<(string action, string path)> LoadPlayerBindings()
        {
            var path = Path.GetFullPath(
                Path.Combine(UnityEngine.Application.dataPath, "InputSystem_Actions.inputactions"));
            Assert.That(File.Exists(path), Is.True, path);

            var json = File.ReadAllText(path);
            var playerStart = json.IndexOf("\"name\": \"Player\"");
            var uiStart = json.IndexOf("\"name\": \"UI\"");
            Assert.That(playerStart, Is.GreaterThanOrEqualTo(0));
            Assert.That(uiStart, Is.GreaterThan(playerStart));

            Assert.That(json, Does.Contain("\"name\": \"ToggleConsole\""));
            Assert.That(json, Does.Contain("<Keyboard>/backquote"));

            return ParseBindings(json.Substring(playerStart, uiStart - playerStart));
        }

        private static List<(string action, string path)> ParseBindings(string mapJson)
        {
            var results = new List<(string action, string path)>();
            var matches = Regex.Matches(
                mapJson,
                "\"path\":\\s*\"([^\"]+)\"[\\s\\S]*?\"action\":\\s*\"([^\"]+)\"[\\s\\S]*?\"isComposite\":\\s*(true|false)",
                RegexOptions.Multiline);
            foreach (Match match in matches)
            {
                if (match.Groups[3].Value == "true")
                {
                    continue;
                }

                results.Add((match.Groups[2].Value, match.Groups[1].Value));
            }

            return results;
        }

        private static void AssertHas(
            List<(string action, string path)> bindings,
            string action,
            string path)
        {
            Assert.That(
                bindings.Exists(b => b.action == action && b.path == path),
                Is.True,
                $"{action} should bind {path}");
        }

        private static void AssertDoesNotHave(
            List<(string action, string path)> bindings,
            string action,
            string path)
        {
            Assert.That(
                bindings.Exists(b => b.action == action && b.path == path),
                Is.False,
                $"{action} should not bind {path}");
        }
    }
}
