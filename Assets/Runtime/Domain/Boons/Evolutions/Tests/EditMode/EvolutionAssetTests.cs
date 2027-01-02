using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Evolutions
{
    public class EvolutionAssetTests
    {
        [Test]
        public void CrimsonBrand_BrandsWeaponHits_AndStillRequiresKeenBlade()
        {
            var evolution = Load("Crimson Brand.asset");
            Assert.That(evolution.Id, Is.EqualTo("crimson-arc"));
            Assert.That(evolution.RequiredRelicId, Is.EqualTo("keen-blade"));
            Assert.That(evolution.Target, Is.EqualTo(EvolutionTarget.Weapon));
            Assert.That(evolution.Rule, Is.EqualTo(BoonRuleId.CrimsonBrand));
            Assert.That(evolution.RulePrimary, Is.EqualTo(BoonRuleState.CrimsonBrandDelay).Within(0.001f));
            Assert.That(evolution.RuleSecondary, Is.EqualTo(1f).Within(0.001f));
            Assert.That(evolution.Effects.Count, Is.EqualTo(0));
            Assert.That(evolution.Description, Does.Contain("brand"));
            Assert.That(evolution.Description, Does.Contain("detonates"));
            Assert.That(evolution.Description, Does.Not.Contain("damage +"));
        }

        [Test]
        public void SpellEcho_EchoesAbilityHits_AndStillRequiresHaste()
        {
            var evolution = Load("Spell Echo.asset");
            Assert.That(evolution.Id, Is.EqualTo("echo-cast"));
            Assert.That(evolution.RequiredRelicId, Is.EqualTo("swift-mind"));
            Assert.That(evolution.Target, Is.EqualTo(EvolutionTarget.Ability));
            Assert.That(evolution.Rule, Is.EqualTo(BoonRuleId.SpellEcho));
            Assert.That(evolution.RulePrimary, Is.EqualTo(BoonRuleState.SpellEchoDelay).Within(0.001f));
            Assert.That(evolution.RuleSecondary, Is.EqualTo(1f).Within(0.001f));
            Assert.That(evolution.Effects.Count, Is.EqualTo(0));
            Assert.That(evolution.Description, Does.Contain("echo"));
            Assert.That(evolution.Description, Does.Not.Contain("cooldown"));
        }

        private static EvolutionDefinition Load(string fileName)
        {
            var path = "Assets/Runtime/Content/Boons/Evolutions/" + fileName;
            var evolution = UnityEditor.AssetDatabase.LoadAssetAtPath<EvolutionDefinition>(path);
            Assert.That(evolution, Is.Not.Null, path);
            return evolution;
        }
    }
}
