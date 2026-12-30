using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class MenuRaycastTargetTests
    {
        private static readonly string[] RowPrefabs =
        {
            "Assets/Runtime/Content/UI/Hub/SignatureAbility/SignatureAbilityRow.prefab",
            "Assets/Runtime/Content/UI/Hub/StartingWeapon/StartingWeaponRow.prefab",
            "Assets/Runtime/Content/UI/Hub/MetaShop/MetaShopRow.prefab",
        };

        private static readonly string[] HubScreens =
        {
            "Assets/Runtime/Content/UI/Hub/SignatureAbility/SignatureAbility.prefab",
            "Assets/Runtime/Content/UI/Hub/StartingWeapon/StartingWeapon.prefab",
            "Assets/Runtime/Content/UI/Hub/MetaShop/MetaShop.prefab",
        };

        [Test]
        public void HubBuyChips_Raycast()
        {
            foreach (var path in RowPrefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var chip = FindNamed(prefab.transform, "Buy").GetComponent<Image>();

                Assert.That(chip, Is.Not.Null, path);
                Assert.That(chip.raycastTarget, Is.True, path);
                Assert.That(chip.GetComponentInParent<Button>(true), Is.Not.Null, path);
            }
        }

        [Test]
        public void HubCloseButtons_TargetGraphicRaycasts()
        {
            foreach (var path in HubScreens)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var close = FindNamed(prefab.transform, "CloseButton").GetComponent<Button>();

                Assert.That(close, Is.Not.Null, path);
                Assert.That(close.targetGraphic, Is.Not.Null, path);
                Assert.That(close.targetGraphic.raycastTarget, Is.True, path);
            }
        }

        [Test]
        public void MenuLayers_RaycastAsScreenSpaceOverlays()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/UI/UIRoot.prefab");
            foreach (var layerName in new[] { "Screens", "Overlays", "System" })
            {
                var canvas = FindNamed(root.transform, layerName).GetComponent<Canvas>();
                Assert.That(canvas, Is.Not.Null, layerName);
                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay), layerName);
                Assert.That(canvas.GetComponent<GraphicRaycaster>(), Is.Not.Null, layerName);
            }
        }

        [Test]
        public void BloodVignette_DoesNotRaycast()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/Content/UI/HUD/BloodVignette/BloodVignette.prefab");
            var image = prefab.GetComponentInChildren<Image>(true);

            Assert.That(image.raycastTarget, Is.False);
        }

        private static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindNamed(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
