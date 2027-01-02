using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.MetaShop;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Homes.MetaShop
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
                    "Add Long Breath to the relic draft pool.\nReduce ability cooldown by 0.6s."));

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
                Is.EqualTo("Reduce ability cooldown by 0.6s."));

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
                "Assets/Runtime/Content/Homes/Unlock Deep Focus.asset");
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(
                "Assets/Runtime/Content/Boons/Relics/Deep Focus.asset");

            Assert.That(upgrade, Is.Not.Null);
            Assert.That(relic, Is.Not.Null);
            Assert.That(
                MetaShopCopy.Describe(upgrade),
                Is.EqualTo(
                    upgrade.Description.Trim() + "\nAbility cooldown is 0.2 seconds shorter."));
            Assert.That(MetaShopCopy.Describe(upgrade), Does.Contain("Ability cooldown is 0.2 seconds shorter."));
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
