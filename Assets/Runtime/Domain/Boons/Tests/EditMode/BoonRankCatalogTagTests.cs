using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class BoonRankCatalogTagTests
    {
        [Test]
        public void NamedAbilityRelics_UseTheNamedAbilityTag()
        {
            AssertTags("Aftershock", BuildTag.Skyfall);
            AssertLean("Aftershock", BuildTag.Skyfall);
            AssertTags("Hangman's Pull", BuildTag.Grapple, BuildTag.Weapon);
            AssertLean("Hangman's Pull", BuildTag.Grapple);
            AssertTags("Nightblade", BuildTag.Shadowstep);
            AssertLean("Nightblade", BuildTag.Shadowstep);
            AssertTags("Waltz Opener", BuildTag.FlickeringWaltz);
            AssertLean("Waltz Opener", BuildTag.FlickeringWaltz);
            AssertTags("Thunderhead", BuildTag.RollingThunder);
            AssertLean("Thunderhead", BuildTag.RollingThunder);
        }

        [Test]
        public void CullAndFirstCut_KeepWeaponBesideShadowstep()
        {
            AssertTags("Cull", BuildTag.Shadowstep, BuildTag.Weapon);
            AssertTags("First Cut", BuildTag.Shadowstep, BuildTag.Weapon);
        }

        [Test]
        public void MovementCards_LeaveGenericSpeedWhenTheVerbIsSpecific()
        {
            AssertTags("Leap", BuildTag.Jump);
            AssertTags("Double Jump", BuildTag.Jump);
            AssertTags("Wall Runner", BuildTag.WallJump);
            AssertTags("Disengage", BuildTag.Backstep);
            AssertTags("Phantom Blade", BuildTag.Dash);
            AssertTags("Phantom Dash", BuildTag.Dash);
            AssertLean("Phantom Dash", BuildTag.Dash);
            AssertTags("Scout", BuildTag.MovementSpeed);
            AssertTags("Rampage", BuildTag.MovementSpeed);
            AssertTags("Desecration", BuildTag.MovementSpeed);
        }

        [Test]
        public void GuardCards_SplitIntoParryAndBlock()
        {
            AssertTags("Riposte", BuildTag.Parry);
            AssertTags("Sword Saint", BuildTag.Parry);
            AssertTags("Bastion", BuildTag.Block);
            AssertTags("Sentinel", BuildTag.Parry, BuildTag.Block);
            AssertTags("Flawless", BuildTag.Parry);
            AssertLean("Flawless", BuildTag.Parry);
            AssertTags("Spiked Bulwark", BuildTag.Block);
            AssertLean("Spiked Bulwark", BuildTag.Block);
        }

        [Test]
        public void StatusCards_CarryTheStatusBuildTag()
        {
            AssertTags("Lacerate", BuildTag.Bleed);
            AssertTags("Hemorrhage", BuildTag.Bleed, BuildTag.Weapon);
            AssertLean("Hemorrhage", BuildTag.Bleed);
            AssertTags("Pyromancer", BuildTag.Ability, BuildTag.Burn);
            AssertLean("Pyromancer", BuildTag.Burn);
            AssertTags("Poisoner", BuildTag.Ability, BuildTag.Poison);
            AssertLean("Poisoner", BuildTag.Poison);
            AssertTags("Frost Mage", BuildTag.Ability, BuildTag.Chill);
            AssertLean("Frost Mage", BuildTag.Chill);
        }

        [Test]
        public void GenericAbilityCards_KeepTheBroadAbilityTag()
        {
            AssertTags("Evoker", BuildTag.Ability);
            AssertTags("Quickcast", BuildTag.Ability);
            AssertTags("Shockwave", BuildTag.Ability);
            AssertTags("Frugal Mage", BuildTag.Ability, BuildTag.Mana);
            AssertTags("Haste", BuildTag.Ability);
            AssertTags("Deep Focus", BuildTag.Ability);
            AssertTags("Spell Echo", BuildTag.Ability);
        }

        [Test]
        public void ShopAndGoldCards_StayUntagged()
        {
            AssertTags("Haggler");
            AssertTags("Scholar");
            AssertTags("Treasure Hunter");
        }

        [Test]
        public void Hemomancer_KeepsTheManaDrop()
        {
            Assert.That(BoonRankCatalog.TryGet("Hemomancer", out var spec), Is.True);
            CollectionAssert.AreEquivalent(new[] { BuildTag.Health, BuildTag.Ability }, spec.Tags);
            CollectionAssert.AreEquivalent(new[] { BuildTag.Health }, spec.LeanToward);
            CollectionAssert.AreEquivalent(new[] { BuildTag.Mana }, spec.Drop);
        }

        [Test]
        public void Evolutions_KeepWeaponAndAbilityTagsAfterTheirBehaviorChange()
        {
            AssertTags("Crimson Brand", BuildTag.Weapon);
            AssertTags("Spell Echo", BuildTag.Ability);
        }

        private static void AssertTags(string name, params BuildTag[] expected)
        {
            Assert.That(BoonRankCatalog.TryGet(name, out var spec), Is.True, name);
            CollectionAssert.AreEquivalent(expected, spec.Tags, name);
        }

        private static void AssertLean(string name, params BuildTag[] expected)
        {
            Assert.That(BoonRankCatalog.TryGet(name, out var spec), Is.True, name);
            CollectionAssert.AreEquivalent(expected, spec.LeanToward, name);
        }
    }
}
