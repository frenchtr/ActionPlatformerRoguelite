using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using UnityEditor;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class FeaturedFightRuleTests
    {
        [Test]
        public void NumberOnlyLiveCards_DoNotChangeAFightRule()
        {
            Assert.That(LoadRelic("Keen Edge.asset").ChangesFightRule, Is.False);
            Assert.That(LoadRelic("Haste.asset").ChangesFightRule, Is.False);
            Assert.That(LoadRelic("Cloudburst.asset").ChangesFightRule, Is.False);
            Assert.That(LoadRelic("Masterwork.asset").ChangesFightRule, Is.False);
            Assert.That(LoadRelic("Deep Focus.asset").ChangesFightRule, Is.False);
            Assert.That(LoadTemplate("Quickcast.asset").ChangesFightRule, Is.False);
            Assert.That(LoadTemplate("Haggler.asset").ChangesFightRule, Is.False);
        }

        [Test]
        public void FightRuleLiveCards_CanFillFeatured()
        {
            Assert.That(LoadRelic("Aegis.asset").ChangesFightRule, Is.True);
            Assert.That(LoadRelic("Phantom Dash.asset").ChangesFightRule, Is.True);
            Assert.That(LoadRelic("Marked for Death.asset").ChangesFightRule, Is.True);
            Assert.That(LoadRelic("Hemomancer.asset").ChangesFightRule, Is.True);
            Assert.That(LoadTemplate("Double Jump.asset").ChangesFightRule, Is.True);
            Assert.That(LoadEvolution("Crimson Brand.asset").ChangesFightRule, Is.True);
            Assert.That(LoadEvolution("Spell Echo.asset").ChangesFightRule, Is.True);
        }

        [Test]
        public void Evolutions_KeepWeaponAndAbilityTags()
        {
            CollectionAssert.AreEquivalent(
                new[] { Domain.Offerings.BuildTag.Weapon },
                LoadEvolution("Crimson Brand.asset").Tags);
            CollectionAssert.AreEquivalent(
                new[] { Domain.Offerings.BuildTag.Ability },
                LoadEvolution("Spell Echo.asset").Tags);
        }

        private static RelicDefinition LoadRelic(string fileName)
        {
            var path = "Assets/Runtime/Content/Boons/Relics/" + fileName;
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(path);
            Assert.That(relic, Is.Not.Null, path);
            return relic;
        }

        private static BoonTemplate LoadTemplate(string fileName)
        {
            var path = "Assets/Runtime/Content/Offerings/" + fileName;
            var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(path);
            Assert.That(template, Is.Not.Null, path);
            return template;
        }

        private static EvolutionDefinition LoadEvolution(string fileName)
        {
            var path = "Assets/Runtime/Content/Boons/Evolutions/" + fileName;
            var evolution = AssetDatabase.LoadAssetAtPath<EvolutionDefinition>(path);
            Assert.That(evolution, Is.Not.Null, path);
            return evolution;
        }
    }
}
