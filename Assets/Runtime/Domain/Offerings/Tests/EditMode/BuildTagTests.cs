using System;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class BuildTagTests
    {
        [Test]
        public void Enum_KeepsStableValuesForTheOriginalTags()
        {
            Assert.That((int)BuildTag.Health, Is.EqualTo(0));
            Assert.That((int)BuildTag.Mana, Is.EqualTo(1));
            Assert.That((int)BuildTag.MovementSpeed, Is.EqualTo(2));
            Assert.That((int)BuildTag.Weapon, Is.EqualTo(3));
            Assert.That((int)BuildTag.Bow, Is.EqualTo(4));
            Assert.That((int)BuildTag.Ability, Is.EqualTo(5));
            Assert.That((int)BuildTag.Dash, Is.EqualTo(7));
        }

        [Test]
        public void Enum_IncludesTheLiveMechanicTags()
        {
            var names = Enum.GetNames(typeof(BuildTag));
            Assert.That(names, Does.Contain(nameof(BuildTag.Jump)));
            Assert.That(names, Does.Contain(nameof(BuildTag.WallJump)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Backstep)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Skyfall)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Grapple)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Shadowstep)));
            Assert.That(names, Does.Contain(nameof(BuildTag.FlickeringWaltz)));
            Assert.That(names, Does.Contain(nameof(BuildTag.RollingThunder)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Smite)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Bleed)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Burn)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Poison)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Chill)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Parry)));
            Assert.That(names, Does.Contain(nameof(BuildTag.Block)));
        }

        [Test]
        public void Enum_DoesNotKeepABroadGuardTag()
        {
            Assert.That(Enum.GetNames(typeof(BuildTag)), Does.Not.Contain("Guard"));
        }

        [Test]
        public void Enum_DoesNotAddTagsForMechanicsTheGameDoesNotHave()
        {
            var names = Enum.GetNames(typeof(BuildTag));
            Assert.That(names, Does.Not.Contain("Invisibility"));
            Assert.That(names, Does.Not.Contain("Stun"));
            Assert.That(names, Does.Not.Contain("Pulse"));
            Assert.That(names, Does.Not.Contain("Arc"));
        }
    }
}
