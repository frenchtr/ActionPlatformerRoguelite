using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Evolutions
{
    public class EvolutionAssetTests
    {
        [Test]
        public void CrimsonArc_AddsWeaponDamage_AndStillRequiresKeenBlade()
        {
            var evolution = Load("Crimson Brand.asset");
            Assert.That(evolution.Id, Is.EqualTo("crimson-arc"));
            Assert.That(evolution.RequiredRelicId, Is.EqualTo("keen-blade"));
            Assert.That(evolution.Target, Is.EqualTo(EvolutionTarget.Weapon));
            Assert.That(evolution.Effects.Count, Is.EqualTo(1));
            var modify = evolution.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.WeaponDamage));
            Assert.That(modify.Mode, Is.EqualTo(ModifierStackingMode.Additive));
            Assert.That(modify.Value, Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void EchoCast_ReducesCooldown_AndStillRequiresSwiftMind()
        {
            var evolution = Load("Spell Echo.asset");
            Assert.That(evolution.Id, Is.EqualTo("echo-cast"));
            Assert.That(evolution.RequiredRelicId, Is.EqualTo("swift-mind"));
            Assert.That(evolution.Target, Is.EqualTo(EvolutionTarget.Ability));
            Assert.That(evolution.Effects.Count, Is.EqualTo(1));
            var cooldown = evolution.Effects[0] as ReduceAbilityCooldownEffectTemplate;
            Assert.That(cooldown, Is.Not.Null);
            Assert.That(cooldown.Amount, Is.EqualTo(0.3f).Within(0.001f));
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
