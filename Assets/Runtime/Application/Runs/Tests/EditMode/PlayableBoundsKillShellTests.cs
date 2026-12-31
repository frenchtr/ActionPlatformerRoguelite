using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public sealed class PlayableBoundsKillShellTests
    {
        [Test]
        public void Faces_SitOutsideThePlayableBounds_AndShiftWithThem()
        {
            var playable = new Bounds(new Vector3(10f, 2f, 0f), new Vector3(20f, 4f, 2f));
            PlayableBoundsKillShell.ComputeFaces(
                playable,
                out var below,
                out var above,
                out var west,
                out var east,
                out var north,
                out var south);

            Assert.That(below.Contains(playable.center), Is.False);
            Assert.That(above.Contains(playable.center), Is.False);
            Assert.That(west.Contains(playable.center), Is.False);
            Assert.That(east.Contains(playable.center), Is.False);
            Assert.That(north.Contains(playable.center), Is.False);
            Assert.That(south.Contains(playable.center), Is.False);

            Assert.That(
                east.Center.x - (east.Size.x * 0.5f),
                Is.EqualTo(playable.max.x + PlayableBoundsKillShell.OutsideMargin).Within(0.001f));
            Assert.That(
                below.Center.y + (below.Size.y * 0.5f),
                Is.EqualTo(playable.min.y - PlayableBoundsKillShell.BelowMargin).Within(0.001f));
            Assert.That(
                east.Contains(playable.max + (Vector3.right * (PlayableBoundsKillShell.OutsideMargin + 1f))),
                Is.True);

            var shifted = new Bounds(playable.center + new Vector3(100f, 5f, -8f), playable.size);
            PlayableBoundsKillShell.ComputeFaces(
                shifted,
                out _,
                out _,
                out _,
                out var shiftedEast,
                out _,
                out _);

            Assert.That(shiftedEast.Center.x - east.Center.x, Is.EqualTo(100f).Within(0.001f));
            Assert.That(shiftedEast.Center.y - east.Center.y, Is.EqualTo(5f).Within(0.001f));
            Assert.That(shiftedEast.Center.z - east.Center.z, Is.EqualTo(-8f).Within(0.001f));
            Assert.That(shiftedEast.Size, Is.EqualTo(east.Size));
        }
    }
}
