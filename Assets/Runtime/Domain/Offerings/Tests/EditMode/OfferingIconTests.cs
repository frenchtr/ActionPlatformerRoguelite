using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingIconTests
    {
        private const string IconRoot = "Assets/ThirdParty/5000FantasyIcons/";

        private static readonly string[] CatalogFolders =
        {
            "Assets/Runtime/Content/Offerings",
            "Assets/Runtime/Content/Boons/Relics",
            "Assets/Runtime/Content/Boons/Evolutions",
        };

        [Test]
        public void CatalogOfferings_UseDistinctFantasyIcons()
        {
            var offerings = LoadCatalog();
            Assert.That(offerings.Count, Is.GreaterThanOrEqualTo(19));

            var seen = new HashSet<string>();
            foreach (var offering in offerings)
            {
                var name = string.IsNullOrEmpty(offering.DisplayName)
                    ? offering.Asset.ToString()
                    : offering.DisplayName;
                Assert.That(offering.Icon, Is.Not.Null, name);

                var path = AssetDatabase.GetAssetPath(offering.Icon);
                Assert.That(path, Does.StartWith(IconRoot), name);
                Assert.That(seen.Add(path), Is.True, $"{name} shares {path}");
            }
        }

        private static List<CatalogIcon> LoadCatalog()
        {
            var guids = AssetDatabase.FindAssets("t:ScriptableObject", CatalogFolders);
            var offerings = new List<CatalogIcon>();
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (asset is IBoonTemplate template
                    && BoonPresentationIndex.TryGet(template, out var presentation))
                {
                    offerings.Add(new CatalogIcon(asset, presentation.DisplayName, presentation.Icon));
                }
                else if (asset is IBoon boon)
                {
                    offerings.Add(new CatalogIcon(asset, boon.DisplayName, boon.Icon));
                }
                else if (asset is HealOffering heal)
                {
                    offerings.Add(new CatalogIcon(asset, heal.DisplayName, heal.Icon));
                }
            }

            return offerings;
        }

        private readonly struct CatalogIcon
        {
            public CatalogIcon(UnityEngine.Object asset, string displayName, Sprite icon)
            {
                this.Asset = asset;
                this.DisplayName = displayName;
                this.Icon = icon;
            }

            public UnityEngine.Object Asset { get; }

            public string DisplayName { get; }

            public Sprite Icon { get; }
        }
    }
}
