using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.StartingWeapon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Hub.StartingWeapon
{
    public class StartingWeaponViewSelectionTests
    {
        [Test]
        public void PreferredRowIndex_UsesTheEquippedRow()
        {
            var rows = new List<StartingWeaponRowPresentation>
            {
                new StartingWeaponRowPresentation
                {
                    Id = "shortsword",
                    Title = "Shortsword",
                    IsEquipped = false,
                },
                new StartingWeaponRowPresentation
                {
                    Id = "cleaver",
                    Title = "Cleaver",
                    IsEquipped = true,
                },
            };

            Assert.That(StartingWeaponView.PreferredRowIndex(rows), Is.EqualTo(1));

            rows[0] = new StartingWeaponRowPresentation
            {
                Id = "shortsword",
                Title = "Shortsword",
                IsEquipped = true,
            };
            rows[1] = new StartingWeaponRowPresentation
            {
                Id = "cleaver",
                Title = "Cleaver",
                IsEquipped = false,
            };

            Assert.That(StartingWeaponView.PreferredRowIndex(rows), Is.EqualTo(0));
            Assert.That(StartingWeaponView.PreferredRowIndex(null), Is.EqualTo(-1));
        }

        [Test]
        public void EquipButton_KeepsEquippedOnOneLine()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/Content/UI/Hub/StartingWeapon/StartingWeaponRow.prefab");
            var buy = prefab.transform.Find("Buy");
            Assert.That(buy, Is.Not.Null);

            var layout = buy.GetComponent<LayoutElement>();
            var label = buy.GetComponentInChildren<TMP_Text>(true);
            Assert.That(layout.minWidth, Is.EqualTo(148f).Within(0.01f));
            Assert.That(layout.preferredWidth, Is.EqualTo(148f).Within(0.01f));
            Assert.That(label.textWrappingMode, Is.EqualTo(TextWrappingModes.NoWrap));
        }
    }
}
