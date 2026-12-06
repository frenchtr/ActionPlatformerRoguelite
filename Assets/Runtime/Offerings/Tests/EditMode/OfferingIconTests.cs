using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingIconTests
    {
        private const string IconRoot = "Assets/ThirdParty/5000FantasyIcons/";

        private static readonly string[] CatalogFolders =
        {
            "Assets/Runtime/Offerings",
            "Assets/Runtime/Relics",
            "Assets/Runtime/Evolutions",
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
                    ? offering.ToString()
                    : offering.DisplayName;
                Assert.That(offering.Icon, Is.Not.Null, name);

                var path = AssetDatabase.GetAssetPath(offering.Icon);
                Assert.That(path, Does.StartWith(IconRoot), name);
                Assert.That(seen.Add(path), Is.True, $"{name} shares {path}");
            }
        }

        private static List<IOffering> LoadCatalog()
        {
            var guids = AssetDatabase.FindAssets("t:ScriptableObject", CatalogFolders);
            var offerings = new List<IOffering>();
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (asset is IOffering offering)
                {
                    offerings.Add(offering);
                }
            }

            return offerings;
        }
    }
}
