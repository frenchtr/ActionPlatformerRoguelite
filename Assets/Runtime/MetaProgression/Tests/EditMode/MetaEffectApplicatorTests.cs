using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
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
            Assert.That(health.Maximum.Value, Is.EqualTo(120f).Within(0.001f));

            health.Dispose();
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
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }
    }
}
