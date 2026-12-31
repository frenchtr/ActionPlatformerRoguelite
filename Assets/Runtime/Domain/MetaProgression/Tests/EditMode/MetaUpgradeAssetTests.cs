using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MetaProgression
{
    public class MetaUpgradeAssetTests
    {
        [Test]
        public void IronConstitution_RaisesMaximumHealth_WithoutAHeal()
        {
            var path = "Assets/Runtime/Content/MetaProgression/Iron Constitution.asset";
            var upgrade = UnityEditor.AssetDatabase.LoadAssetAtPath<MetaUpgradeDefinition>(path);
            Assert.That(upgrade, Is.Not.Null, path);
            Assert.That(upgrade.Id, Is.EqualTo("iron-constitution"));
            Assert.That(upgrade.EffectType, Is.EqualTo(MetaUpgradeEffectType.StartingMaxHp));
            Assert.That(upgrade.Effects.Count, Is.EqualTo(1));
            var modify = upgrade.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.MaximumHealth));
            Assert.That(modify.Mode, Is.EqualTo(ModifierStackingMode.Additive));
            Assert.That(modify.Value, Is.EqualTo(20f).Within(0.001f));
            Assert.That(modify, Is.Not.InstanceOf<HealEffectTemplate>());
        }

        [Test]
        public void StartingGold_StaysAGoldAmount()
        {
            var upgrade = UnityEditor.AssetDatabase.LoadAssetAtPath<MetaUpgradeDefinition>(
                "Assets/Runtime/Content/MetaProgression/Starting Gold.asset");
            Assert.That(upgrade.EffectType, Is.EqualTo(MetaUpgradeEffectType.StartingGold));
            Assert.That(upgrade.Amount, Is.EqualTo(25));
            Assert.That(upgrade.Effects.Count, Is.EqualTo(0));
        }

        [Test]
        public void UnlockLongBreath_StaysAFlag()
        {
            var upgrade = UnityEditor.AssetDatabase.LoadAssetAtPath<MetaUpgradeDefinition>(
                "Assets/Runtime/Content/MetaProgression/Unlock Long Breath.asset");
            Assert.That(upgrade.EffectType, Is.EqualTo(MetaUpgradeEffectType.UnlockRelic));
            Assert.That(upgrade.Relic, Is.Not.Null);
            Assert.That(upgrade.Relic.Id, Is.EqualTo("long-breath"));
            Assert.That(upgrade.Effects.Count, Is.EqualTo(0));
        }
    }
}
