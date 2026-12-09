using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.StartingWeapon;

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
    }
}
