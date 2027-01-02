using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEditor;
using UnityEngine;
using ManaModel = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class AbilityManaBaselineTests
    {
        private const string CatalogPath =
            "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset";
        private const string PlayerPrefabPath =
            "Assets/Runtime/Content/Players/PlayerCharacter.prefab";
        private const float AbilityManaCost = 50f;
        private const float PlayerManaMaximum = 200f;

        [Test]
        public void CatalogAbilities_SpendTheBaselineManaCost()
        {
            var catalog = LoadCatalog();
            Assert.That(catalog.Entries.Count, Is.GreaterThan(0));

            for (var i = 0; i < catalog.Entries.Count; i++)
            {
                var entry = catalog.Entries[i];
                Assert.That(entry, Is.Not.Null);
                Assert.That(entry.AbilityPrefab, Is.Not.Null, entry.Id);

                var manaCost = entry.AbilityPrefab.GetComponent<ManaCost>();
                Assert.That(manaCost, Is.Not.Null, entry.Id);
                Assert.That(
                    manaCost.Amount,
                    Is.EqualTo(AbilityManaCost).Within(0.001f),
                    entry.Id);
            }
        }

        [Test]
        public void FullManaBar_PaysForMoreThanTwoAbilityCasts()
        {
            var maximum = ReadPlayerManaMaximum();
            Assert.That(maximum, Is.EqualTo(PlayerManaMaximum).Within(0.001f));

            var affordableCasts = Mathf.FloorToInt(maximum / AbilityManaCost);
            Assert.That(affordableCasts, Is.GreaterThan(2));
        }

        [Test]
        public void AfterTwoHordeCasts_ThirdFightCanStillCast()
        {
            var entity = new TestEntity();
            using var mana = new ManaModel(entity, null, PlayerManaMaximum);
            mana.Spend(null, AbilityManaCost);
            mana.Spend(null, AbilityManaCost);

            Assert.That(mana.Current.Value, Is.GreaterThanOrEqualTo(AbilityManaCost));
            mana.Spend(null, AbilityManaCost);
            Assert.That(mana.Current.Value, Is.EqualTo(50f).Within(0.001f));
        }

        [Test]
        public void Rest_StillRestoresFullMana()
        {
            Assert.That(
                RestHeal.ManaAmountForMaximum(PlayerManaMaximum),
                Is.EqualTo(PlayerManaMaximum).Within(0.001f));
        }

        private static SignatureAbilityCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            return catalog;
        }

        private static float ReadPlayerManaMaximum()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.That(player, Is.Not.Null);
            var mana = player.GetComponent<ManaBehaviour>()
                ?? player.GetComponentInChildren<ManaBehaviour>(true);
            Assert.That(mana, Is.Not.Null);

            var serialized = new SerializedObject(mana);
            return serialized.FindProperty("baseMaximum").floatValue;
        }

        private sealed class TestEntity : IHasMana
        {
            public IMana Mana { get; set; }
        }
    }
}
