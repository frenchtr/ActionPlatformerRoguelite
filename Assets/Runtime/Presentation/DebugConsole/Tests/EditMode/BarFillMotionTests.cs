using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
{
    public sealed class BarFillMotionTests
    {
        [Test]
        public void SetTarget_EasesTheShownFill_AndCompleteLandsOnIt()
        {
            var bar = new BarFillMotion();
            Assert.That(bar.Shown, Is.EqualTo(0f));

            bar.SetTarget(1f);
            bar.Complete();
            Assert.That(bar.Shown, Is.EqualTo(1f).Within(0.0001f));

            bar.SetTarget(0.25f);
            bar.Complete();
            Assert.That(bar.Shown, Is.EqualTo(0.25f).Within(0.0001f));

            bar.SetTarget(0.25f);
            Assert.That(bar.Shown, Is.EqualTo(0.25f).Within(0.0001f));
            bar.Stop();
        }
    }
}
