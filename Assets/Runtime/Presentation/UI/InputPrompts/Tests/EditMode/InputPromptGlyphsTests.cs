using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.InputPrompts;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.InputPrompts
{
    public class InputPromptGlyphsTests
    {
        [Test]
        public void TagForPath_MapsKeyboardMouseAndGamepadControls()
        {
            Assert.That(InputPromptGlyphs.TagForPath("<Keyboard>/tab"), Is.EqualTo("<sprite name=\"tab\">"));
            Assert.That(InputPromptGlyphs.TagForPath("<Keyboard>/e"), Is.EqualTo("<sprite name=\"e\">"));
            Assert.That(InputPromptGlyphs.TagForPath("<Keyboard>/escape"), Is.EqualTo("<sprite name=\"esc\">"));
            Assert.That(InputPromptGlyphs.TagForPath("<Keyboard>/leftArrow"), Is.EqualTo("<sprite name=\"kl\">"));
            Assert.That(InputPromptGlyphs.TagForPath("<Mouse>/leftButton"), Is.EqualTo("<sprite name=\"ml\">"));
            Assert.That(InputPromptGlyphs.TagForPath("<Gamepad>/select"), Is.EqualTo("<sprite name=\"xwin\">"));
            Assert.That(InputPromptGlyphs.TagForPath("<Gamepad>/buttonNorth"), Is.EqualTo("<sprite name=\"xy\">"));
            Assert.That(InputPromptGlyphs.TagForPath("<Gamepad>/dpad/up"), Is.EqualTo("<sprite name=\"du\">"));
            Assert.That(InputPromptGlyphs.TagForPath("<DualShockGamepad>/buttonSouth"), Is.EqualTo("<sprite name=\"px\">"));
            Assert.That(InputPromptGlyphs.TagForPath("<SwitchProControllerHID>/select"), Is.EqualTo("<sprite name=\"n-\">"));
            Assert.That(InputPromptGlyphs.TagForPath("<Keyboard>/comma"), Is.EqualTo(string.Empty));
            Assert.That(InputPromptGlyphs.TagForPath(null), Is.EqualTo(string.Empty));
        }
    }
}
