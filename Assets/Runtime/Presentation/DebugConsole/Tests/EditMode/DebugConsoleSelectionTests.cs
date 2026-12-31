using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
{
    public class DebugConsoleSelectionTests
    {
        [TearDown]
        public void TearDown()
        {
            DebugConsoleSelection.Clear();
        }

        [Test]
        public void SetKindAndId_StoresSelection()
        {
            var result = DebugConsoleSelection.Set("room", "Horde_01");

            Assert.That(DebugConsoleSelection.HasSelection, Is.True);
            Assert.That(DebugConsoleSelection.Kind, Is.EqualTo(DebugConsoleSelectionKind.Room));
            Assert.That(DebugConsoleSelection.Id, Is.EqualTo("Horde_01"));
            Assert.That(result, Does.Contain("room").IgnoreCase);
            Assert.That(result, Does.Contain("Horde_01"));
        }

        [Test]
        public void TryGet_RequiresMatchingKind()
        {
            DebugConsoleSelection.Set("shop", "Shop_A");

            Assert.That(DebugConsoleSelection.TryGet(DebugConsoleSelectionKind.Shop, out var shopId), Is.True);
            Assert.That(shopId, Is.EqualTo("Shop_A"));
            Assert.That(DebugConsoleSelection.TryGet(DebugConsoleSelectionKind.Room, out _), Is.False);
        }

        [Test]
        public void Clear_RemovesSelection()
        {
            DebugConsoleSelection.Set("room", "Boss");
            DebugConsoleSelection.Clear();

            Assert.That(DebugConsoleSelection.HasSelection, Is.False);
            Assert.That(DebugConsoleSelection.Describe(), Does.Contain("none"));
        }

        [Test]
        public void SetClearToken_ClearsSelection()
        {
            DebugConsoleSelection.Set("room", "Elite");
            var result = DebugConsoleSelection.Set("clear");

            Assert.That(result, Does.Contain("cleared").IgnoreCase);
            Assert.That(DebugConsoleSelection.HasSelection, Is.False);
        }
    }
}
