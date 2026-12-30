using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Application.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MetaProgression
{
    public class MetaEffectApplicatorTests
    {
        [Test]
        public void ApplyOwnedUpgrades_AppliesGoldAndMaxHpForOwnedOnly()
        {
            var goldUpgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            SetUpgrade(goldUpgrade, "starting-gold", MetaUpgradeEffectType.StartingGold, 25);
            var hpUpgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            SetUpgrade(hpUpgrade, "iron", MetaUpgradeEffectType.StartingMaxHp, 20);
            var locked = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            SetUpgrade(locked, "locked", MetaUpgradeEffectType.StartingGold, 99);

            var applicator = new MetaEffectApplicator(
                new[] { goldUpgrade, hpUpgrade, locked },
                id => id == "starting-gold" || id == "iron");

            var gold = new GoldWallet();
            var owner = new FakeHasHealth();
            var health = new Health(owner, new SignalBus(), 100f);
            owner.Health = health;

            applicator.ApplyOwnedUpgrades(gold, health);

            Assert.That(gold.Balance, Is.EqualTo(25));
            Assert.That(health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(health.Maximum.Value, Is.EqualTo(120f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers.Count, Is.EqualTo(1));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(hpUpgrade));

            health.Dispose();
            Object.DestroyImmediate(hpUpgrade.Effects[0]);
            Object.DestroyImmediate(goldUpgrade);
            Object.DestroyImmediate(hpUpgrade);
            Object.DestroyImmediate(locked);
        }

        private static void SetUpgrade(
            MetaUpgradeDefinition upgrade,
            string id,
            MetaUpgradeEffectType type,
            int amount)
        {
            var typeInfo = typeof(MetaUpgradeDefinition);
            typeInfo.GetField("id", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(upgrade, id);
            typeInfo.GetField("effectType", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(upgrade, type);
            typeInfo.GetField("amount", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(upgrade, amount);
            if (type == MetaUpgradeEffectType.StartingMaxHp)
            {
                var modify = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
                typeInfo = typeof(ModifyStatEffectTemplate);
                typeInfo.GetField("statTarget", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(modify, EffectStatTarget.MaximumHealth);
                typeInfo.GetField("mode", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(modify, ModifierStackingMode.Additive);
                typeInfo.GetField("value", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(modify, (float)amount);
                typeof(MetaUpgradeDefinition)
                    .GetField("effects", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(upgrade, new EffectTemplate[] { modify });
            }
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }
    }
}
