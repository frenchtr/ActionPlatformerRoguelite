using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MetaProgression
{
    public sealed class HomesInterfaceTests
    {
        [Test]
        public void Homes_ExposeLoadoutKeepsakesUpgradesAndUnlocks()
        {
            var go = new GameObject("Homes");
            try
            {
                var homes = go.AddComponent<RunMetaBootstrap>();
                IHomes owner = homes;

                Assert.That(owner.LoadoutWeaponId, Is.Not.Null);
                Assert.That(owner.LoadoutAbilityId, Is.Not.Null);
                Assert.That(owner.Keepsakes, Is.EqualTo(0));
                Assert.That(owner.OwnsHomeUpgrade("missing"), Is.False);
                Assert.That(owner.IsUnlocked(null), Is.True);
                Assert.That(owner.TryEquipLoadoutWeapon("missing"), Is.False);
                Assert.That(owner.TryEquipLoadoutAbility("missing"), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
