using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Editor.PlayerCharacter;
using UnityEditor;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class PlayerAnimatorClipSelectionTests
    {
        [Test]
        public void ResolveClips_PrefersStationaryKnightClips()
        {
            var clips = PlayerAnimatorBuilder.ResolveClips();

            Assert.That(clips.IsComplete, Is.True);
            Assert.That(clips.UsedStandIn, Is.False);
            Assert.That(AssetDatabase.GetAssetPath(clips.Attack), Does.Contain("Attack1_S"));
            Assert.That(AssetDatabase.GetAssetPath(clips.Dash), Does.Contain("DashForward_S"));
            Assert.That(AssetDatabase.GetAssetPath(clips.MoveAttack), Does.Contain("MoveAttack1_S"));
            Assert.That(AssetDatabase.GetAssetPath(clips.Run), Does.Contain("Knight@Run."));
            Assert.That(AssetDatabase.GetAssetPath(clips.Jump), Does.Contain("Knight@Jump."));
            Assert.That(AssetDatabase.GetAssetPath(clips.Idle), Does.Not.Contain("Sheathed"));
            Assert.That(AssetDatabase.GetAssetPath(clips.Fall), Does.Contain("Knight@Fall."));
            Assert.That(AssetDatabase.GetAssetPath(clips.Block), Does.Contain("Knight@Block."));
            Assert.That(AssetDatabase.GetAssetPath(clips.Death), Does.Contain("Knight@Death."));
            Assert.That(clips.Attack.length, Is.GreaterThan(0.2f));
            Assert.That(clips.Run.length, Is.GreaterThan(0.2f));
        }
    }
}
