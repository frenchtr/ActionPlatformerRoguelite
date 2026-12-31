using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Hub.MetaShop
{
    /// <summary>
    /// APR-77: MetaShop scrollbars must not steal controller navigation focus.
    /// </summary>
    public class MetaShopScrollbarNavigationTests
    {
        private const string MetaShopPrefabPath = "Assets/Runtime/Content/UI/Hub/MetaShop/MetaShop.prefab";

        [Test]
        public void MetaShop_Scrollbars_HaveNavigationNone()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MetaShopPrefabPath);
            Assert.That(prefab, Is.Not.Null);

            var scrollbars = prefab.GetComponentsInChildren<Scrollbar>(true);
            Assert.That(scrollbars.Length, Is.GreaterThan(0));

            foreach (var scrollbar in scrollbars)
            {
                Assert.That(
                    scrollbar.navigation.mode,
                    Is.EqualTo(Navigation.Mode.None),
                    $"{scrollbar.name} must use Navigation.Mode.None.");
            }
        }
    }
}
