using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Hub.MetaShop
{
    public sealed class MetaShopCopyTests
    {
        [Test]
        public void Describe_AppendsTheNamedRelic()
        {
            var relic = Relic("Long Breath", "Reduce ability cooldown by 0.6s.");
            var upgrade = Upgrade(
                "Add Long Breath to the relic draft pool.",
                relic);

            Assert.That(
                MetaShopCopy.Describe(upgrade),
                Is.EqualTo(
                    "Add Long Breath to the relic draft pool.\nLong Breath: Reduce ability cooldown by 0.6s."));

            Object.DestroyImmediate(upgrade);
            Object.DestroyImmediate(relic);
        }

        [Test]
        public void Describe_KeepsThePurchaseLine_WhenNoRelicIsNamed()
        {
            var upgrade = Upgrade("Begin each run with +25 gold.", null);

            Assert.That(MetaShopCopy.Describe(upgrade), Is.EqualTo("Begin each run with +25 gold."));

            Object.DestroyImmediate(upgrade);
        }

        [Test]
        public void Describe_UsesTheRelicLine_WhenThePurchaseLineIsEmpty()
        {
            var relic = Relic("Long Breath", "Reduce ability cooldown by 0.6s.");
            var upgrade = Upgrade("  ", relic);

            Assert.That(
                MetaShopCopy.Describe(upgrade),
                Is.EqualTo("Long Breath: Reduce ability cooldown by 0.6s."));

            Object.DestroyImmediate(upgrade);
            Object.DestroyImmediate(relic);
        }

        [Test]
        public void Describe_DoesNotRepeatAnExplanationAlreadyInThePurchaseLine()
        {
            var relic = Relic("Long Breath", "Reduce ability cooldown by 0.6s.");
            var upgrade = Upgrade(
                "Add Long Breath to the relic draft pool. Reduce ability cooldown by 0.6s.",
                relic);

            Assert.That(
                MetaShopCopy.Describe(upgrade),
                Is.EqualTo("Add Long Breath to the relic draft pool. Reduce ability cooldown by 0.6s."));

            Object.DestroyImmediate(upgrade);
            Object.DestroyImmediate(relic);
        }

        [Test]
        public void Describe_KeepsThePurchaseLine_WhenTheRelicHasNoExplanation()
        {
            var relic = Relic("Long Breath", " ");
            var upgrade = Upgrade("Add Long Breath to the relic draft pool.", relic);

            Assert.That(
                MetaShopCopy.Describe(upgrade),
                Is.EqualTo("Add Long Breath to the relic draft pool."));

            Object.DestroyImmediate(upgrade);
            Object.DestroyImmediate(relic);
        }

        [Test]
        public void Describe_ReturnsEmpty_WhenTheUpgradeIsMissing()
        {
            Assert.That(MetaShopCopy.Describe(null), Is.EqualTo(string.Empty));
        }

        [Test]
        public void UnlockLongBreath_ShopLineExplainsTheRelic()
        {
            var upgrade = AssetDatabase.LoadAssetAtPath<MetaUpgradeDefinition>(
                "Assets/Runtime/MetaProgression/Unlock Long Breath.asset");
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(
                "Assets/Runtime/Relics/Long Breath.asset");

            Assert.That(upgrade, Is.Not.Null);
            Assert.That(relic, Is.Not.Null);
            Assert.That(
                MetaShopCopy.Describe(upgrade),
                Is.EqualTo(
                    upgrade.Description.Trim() + "\n" + relic.DisplayName + ": " + relic.Description.Trim()));
            Assert.That(MetaShopCopy.Describe(upgrade), Does.Contain("Reduce ability cooldown by 0.6s."));
        }

        private static MetaUpgradeDefinition Upgrade(string description, RelicDefinition relic)
        {
            var upgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            SetField(upgrade, "description", description);
            SetField(upgrade, "relic", relic);
            return upgrade;
        }

        private static RelicDefinition Relic(string displayName, string description)
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = displayName;
            SetField(relic, "displayName", displayName);
            SetField(relic, "description", description);
            return relic;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
