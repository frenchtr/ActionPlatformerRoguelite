using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class SignatureAbilityCatalogTests
    {
        private const string CatalogPath =
            "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset";

        private static readonly string[] LoadoutIds =
        {
            SignatureAbilityIds.Skyfall,
            SignatureAbilityIds.Grapple,
            SignatureAbilityIds.Shadowstep,
            SignatureAbilityIds.FlickeringWaltz,
            SignatureAbilityIds.RollingThunder,
            SignatureAbilityIds.Smite,
        };

        [Test]
        public void CatalogAsset_ListsTheCurrentLoadout_WithoutPulseOrArc()
        {
            var catalog = LoadCatalog();
            Assert.That(catalog.Entries.Count, Is.EqualTo(LoadoutIds.Length));

            for (var i = 0; i < LoadoutIds.Length; i++)
            {
                Assert.That(catalog.Entries[i].Id, Is.EqualTo(LoadoutIds[i]));
                Assert.That(catalog.TryGet(LoadoutIds[i], out var entry), Is.True);
                Assert.That(entry.AbilityPrefab, Is.Not.Null, LoadoutIds[i]);
            }

            Assert.That(catalog.TryGet(SignatureAbilityIds.Pulse, out _), Is.False);
            Assert.That(catalog.TryGet(SignatureAbilityIds.Arc, out _), Is.False);
        }

        [Test]
        public void CatalogAsset_GivesEachAbilityAUniqueIcon()
        {
            var catalog = LoadCatalog();
            var seen = new HashSet<Sprite>();
            for (var i = 0; i < LoadoutIds.Length; i++)
            {
                Assert.That(catalog.TryGet(LoadoutIds[i], out var entry), Is.True);
                Assert.That(entry.Icon, Is.Not.Null, LoadoutIds[i]);
                Assert.That(seen.Add(entry.Icon), Is.True, LoadoutIds[i]);
            }
        }

        [Test]
        public void CatalogAsset_KeepsDistinctShadowstepStageIcons()
        {
            var catalog = LoadCatalog();
            Assert.That(catalog.TryGet(SignatureAbilityIds.Shadowstep, out var entry), Is.True);
            Assert.That(entry.Icon, Is.Not.Null);
            Assert.That(entry.StageTwoIcon, Is.Not.Null);
            Assert.That(entry.StageTwoIcon, Is.Not.SameAs(entry.Icon));
            Assert.That(entry.IconForStage(1), Is.SameAs(entry.Icon));
            Assert.That(entry.IconForStage(2), Is.SameAs(entry.StageTwoIcon));
        }

        [Test]
        public void ResolveId_MissingUnknownOrRetiredIds_UseSkyfallInsteadOfPulse()
        {
            var catalog = LoadCatalog();
            Assert.That(SignatureAbilityIds.Default, Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(catalog.ResolveId(null), Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(catalog.ResolveId(string.Empty), Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(catalog.ResolveId("missing-ability"), Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(catalog.ResolveId(SignatureAbilityIds.Pulse), Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(catalog.ResolveId(SignatureAbilityIds.Arc), Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(catalog.ResolveId("draft-burst"), Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(catalog.ResolveId(SignatureAbilityIds.Grapple), Is.EqualTo(SignatureAbilityIds.Grapple));
            Assert.That(SignatureAbilityIds.Normalize(null), Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(SignatureAbilityIds.Normalize(SignatureAbilityIds.Pulse), Is.EqualTo(SignatureAbilityIds.Skyfall));
            Assert.That(SignatureAbilityIds.Normalize(SignatureAbilityIds.Arc), Is.EqualTo(SignatureAbilityIds.Skyfall));
        }

        private static SignatureAbilityCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            return catalog;
        }
    }
}
