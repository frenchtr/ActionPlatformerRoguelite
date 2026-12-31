using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.RunSummary;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class ScrollViewPrefabTests
    {
        private const string ScrollPath = "Assets/Runtime/Content/UI/Framework/ScrollView.prefab";
        private const string ShopPath = "Assets/Runtime/Content/UI/Hub/MetaShop/MetaShop.prefab";
        private const string SummaryPath = "Assets/Runtime/Content/UI/Screens/RunSummary/RunSummaryScreen.prefab";

        [Test]
        public void ScrollViewPrefab_IsTheMetaShopScroller()
        {
            var prefab = PrefabUtility.LoadPrefabContents(ScrollPath);
            try
            {
                AssertScroller(prefab.GetComponent<CustomScrollView>());
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private static void AssertScroller(CustomScrollView scroll)
        {
            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll.vertical, Is.True);
            Assert.That(scroll.horizontal, Is.False);
            Assert.That(scroll.content, Is.Not.Null);
            Assert.That(scroll.content.name, Is.EqualTo("Content"));
            Assert.That(scroll.viewport, Is.Not.Null);
            Assert.That(scroll.content.IsChildOf(scroll.viewport), Is.True);
            var scrollbars = scroll.GetComponentsInChildren<Scrollbar>(true);
            Assert.That(scrollbars.Length, Is.EqualTo(2));
            for (var i = 0; i < scrollbars.Length; i++)
            {
                Assert.That(
                    scrollbars[i].navigation.mode,
                    Is.EqualTo(Navigation.Mode.None),
                    scrollbars[i].name + " must stay out of controller navigation.");
            }
        }

        [Test]
        public void MetaShop_UsesTheSharedScrollView()
        {
            var root = PrefabUtility.LoadPrefabContents(ShopPath);
            try
            {
                var scroll = root.GetComponentInChildren<CustomScrollView>(true);
                Assert.That(scroll, Is.Not.Null);
                AssertUsesScrollViewPrefab(scroll.gameObject);

                var view = root.GetComponent<MetaShopView>();
                var rowsParent = new SerializedObject(view).FindProperty("rowsParent").objectReferenceValue;
                Assert.That(rowsParent, Is.SameAs(scroll.content));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void RunSummary_UsesTheSharedScrollView()
        {
            var root = PrefabUtility.LoadPrefabContents(SummaryPath);
            try
            {
                var scroll = root.GetComponentInChildren<CustomScrollView>(true);
                Assert.That(scroll, Is.Not.Null);
                AssertUsesScrollViewPrefab(scroll.gameObject);

                var view = root.GetComponent<RunSummaryView>();
                var choiceContent = new SerializedObject(view).FindProperty("choiceContent").objectReferenceValue;
                Assert.That(choiceContent, Is.SameAs(scroll.content));

                var layout = scroll.GetComponent<LayoutElement>();
                Assert.That(layout, Is.Not.Null);
                Assert.That(layout.minHeight, Is.EqualTo(160f));
                Assert.That(layout.flexibleHeight, Is.EqualTo(1f));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AssertUsesScrollViewPrefab(GameObject instance)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(instance);
            Assert.That(source, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(source), Is.EqualTo(ScrollPath));
        }
    }
}
