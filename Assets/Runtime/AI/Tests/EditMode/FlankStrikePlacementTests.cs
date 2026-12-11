using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class FlankStrikePlacementTests
    {
        [Test]
        public void OpenArena_CommitsBehindThePlayerFacing()
        {
            var x = FlankStrikePlacement.ResolveCommitX(
                targetX: 0f,
                targetFacingSign: 1,
                strikeDepth: 1.2f,
                hasArena: true,
                arenaMinX: -10f,
                arenaMaxX: 10f,
                out var behind);

            Assert.That(behind, Is.True);
            Assert.That(x, Is.EqualTo(-1.2f).Within(0.0001f));
            Assert.That(BackstabDamage.IsBehind(x, 0f, 1), Is.True);
        }

        [Test]
        public void OpenArena_FacingLeft_CommitsToTheRight()
        {
            var x = FlankStrikePlacement.ResolveCommitX(
                targetX: 0f,
                targetFacingSign: -1,
                strikeDepth: 1.2f,
                hasArena: true,
                arenaMinX: -10f,
                arenaMaxX: 10f,
                out var behind);

            Assert.That(behind, Is.True);
            Assert.That(x, Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(BackstabDamage.IsBehind(x, 0f, -1), Is.True);
        }

        [Test]
        public void WallAhead_FallsBackToTheFrontPocket()
        {
            var x = FlankStrikePlacement.ResolveCommitX(
                targetX: -9.98f,
                targetFacingSign: 1,
                strikeDepth: 1.2f,
                hasArena: true,
                arenaMinX: -10f,
                arenaMaxX: 10f,
                out var behind);

            Assert.That(behind, Is.False);
            Assert.That(x, Is.EqualTo(-8.78f).Within(0.0001f));
            Assert.That(BackstabDamage.IsBehind(x, -9.98f, 1), Is.False);
        }
    }
}
