using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class BoonRankAssetTests
    {
        [Test]
        public void EveryRunBoon_MatchesTheCatalog()
        {
            var seen = new HashSet<string>();
            Check<RelicDefinition>(seen, unlistedRelic: true);
            Check<StatUpgradeBoon>(seen, unlistedRelic: false);
            Check<WeaponDamageBoon>(seen, unlistedRelic: false);
            Check<AbilityCooldownBoon>(seen, unlistedRelic: false);
            Check<MaxHealthBoon>(seen, unlistedRelic: false);
            Check<EvolutionDefinition>(seen, unlistedRelic: false);
            Check<BoonTemplate>(seen, unlistedRelic: false);

            foreach (var name in BoonRankCatalog.Names)
            {
                Assert.That(seen, Does.Contain(name), name);
            }
        }

        [Test]
        public void EveryRunBoon_AssetNameMatchesDisplayName()
        {
            AssertNameMatches<RelicDefinition>();
            AssertNameMatches<StatUpgradeBoon>();
            AssertNameMatches<WeaponDamageBoon>();
            AssertNameMatches<AbilityCooldownBoon>();
            AssertNameMatches<MaxHealthBoon>();
            AssertNameMatches<EvolutionDefinition>();
            AssertNameMatches<BoonTemplate>();
        }

        [Test]
        public void ManaBarrier_DescribesTheRankRatio()
        {
            var relic = Load<RelicDefinition>("Aegis");
            Assert.That(relic.DescribeRank(1), Is.EqualTo("While you have mana, 10% of each hit is paid from mana."));
            Assert.That(relic.DescribeRank(4), Is.EqualTo("While you have mana, 100% of each hit is paid from mana."));
            Assert.That(relic.RankValues, Is.EqualTo(new[] { 0.1f, 0.25f, 0.5f, 1f }));
        }

        private static void Check<T>(HashSet<string> seen, bool unlistedRelic) where T : ScriptableObject, IBoon
        {
            var guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            Assert.That(guids.Length, Is.GreaterThan(0), typeof(T).Name);
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                Assert.That(asset, Is.Not.Null, path);
                seen.Add(asset.name);
                var listed = BoonRankCatalog.TryGet(asset.name, out var spec);
                if (!listed)
                {
                    Assert.That(unlistedRelic, Is.True, asset.name + " is missing from the catalog");
                    spec = BoonRankCatalog.UnlistedRelic;
                }

                Assert.That(asset.Rarity, Is.EqualTo(spec.Rarity), asset.name);
                Assert.That(asset.RankCap, Is.EqualTo(spec.RankCap), asset.name);
                Assert.That(asset.RankMode, Is.EqualTo(spec.RankMode), asset.name);
                if (!listed)
                {
                    continue;
                }

                CollectionAssert.AreEquivalent(spec.Tags, asset.Tags, asset.name);
                if (asset is RelicDefinition relic)
                {
                    CollectionAssert.AreEquivalent(spec.LeanToward, relic.LeanToward, asset.name);
                    CollectionAssert.AreEquivalent(spec.Drop, relic.Drop, asset.name);
                }
            }
        }

        private static void AssertNameMatches<T>() where T : ScriptableObject, IBoon
        {
            var guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            Assert.That(guids.Length, Is.GreaterThan(0), typeof(T).Name);
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                Assert.That(asset, Is.Not.Null, path);
                Assert.That(asset.name, Is.EqualTo(asset.DisplayName), path);
            }
        }

        private static T Load<T>(string assetName) where T : Object
        {
            var guids = AssetDatabase.FindAssets(assetName + " t:" + typeof(T).Name);
            Assert.That(guids.Length, Is.GreaterThan(0), assetName);
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }
}
