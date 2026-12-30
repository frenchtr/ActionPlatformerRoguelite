using System.IO;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.InputPrompts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.InputPrompts
{
    public class InputPromptComposerTests
    {
        [Test]
        public void Glyph_UsesTheBindingForTheActiveGroup()
        {
            var path = Path.GetFullPath(
                Path.Combine(UnityEngine.Application.dataPath, "InputSystem_Actions.inputactions"));
            var asset = InputActionAsset.FromJson(File.ReadAllText(path));
            try
            {
                Assert.That(
                    InputPromptComposer.Glyph(asset, "Player/Interact", "Keyboard&Mouse", false),
                    Is.EqualTo("<sprite name=\"e\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "Player/Interact", "Gamepad", false),
                    Is.EqualTo("<sprite name=\"xy\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "Player/Pause", "Keyboard&Mouse", false),
                    Is.EqualTo("<sprite name=\"esc\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "Player/Pause", "Gamepad", false),
                    Is.EqualTo("<sprite name=\"xmenu\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "UI/Submit", "Keyboard&Mouse", false),
                    Is.EqualTo("<sprite name=\"enter\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "UI/Submit", "Gamepad", false),
                    Is.EqualTo("<sprite name=\"xa\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "UI/Cancel", "Keyboard&Mouse", false),
                    Is.EqualTo("<sprite name=\"esc\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "UI/Cancel", "Gamepad", false),
                    Is.EqualTo("<sprite name=\"xb\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "UI/Navigate", "Keyboard&Mouse", true),
                    Is.EqualTo("<sprite name=\"w\"><sprite name=\"s\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "UI/Navigate", "Gamepad", true),
                    Is.EqualTo("<sprite name=\"dpad\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "UI/Secondary", "Keyboard&Mouse", false),
                    Is.EqualTo("<sprite name=\"r\">"));
                Assert.That(
                    InputPromptComposer.Glyph(asset, "UI/Secondary", "Gamepad", false),
                    Is.EqualTo("<sprite name=\"xx\">"));
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void Line_JoinsGlyphAndCaption()
        {
            var path = Path.GetFullPath(
                Path.Combine(UnityEngine.Application.dataPath, "InputSystem_Actions.inputactions"));
            var asset = InputActionAsset.FromJson(File.ReadAllText(path));
            try
            {
                var slots = new[]
                {
                    new PromptSlot { action = "UI/Navigate", caption = "Move", vertical = true },
                    new PromptSlot { action = "UI/Submit", caption = "Confirm", vertical = false },
                };
                Assert.That(
                    InputPromptComposer.Line(asset, "Keyboard&Mouse", slots, glyphFirst: true),
                    Is.EqualTo("<sprite name=\"w\"><sprite name=\"s\">  Move    <sprite name=\"enter\">  Confirm"));
                Assert.That(
                    InputPromptComposer.Line(
                        asset,
                        "Gamepad",
                        new[] { new PromptSlot { action = "UI/Submit", caption = "Choose an Offering" } },
                        glyphFirst: false),
                    Is.EqualTo("Choose an Offering  <sprite name=\"xa\">"));
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }
    }
}
