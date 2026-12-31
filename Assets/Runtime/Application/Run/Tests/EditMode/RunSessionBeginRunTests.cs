using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public class RunSessionBeginRunTests
    {
        [Test]
        public void BeginRun_UsesWeaponOverride_AndKeepsKitAbility()
        {
            var kit = CreateKit("starter_weapon", "starter_ability");
            var session = ScriptableObject.CreateInstance<RunSession>();

            session.BeginRun(kit, "heavy");

            Assert.That(session.IsActive, Is.True);
            Assert.That(session.WeaponId, Is.EqualTo("heavy"));
            Assert.That(session.AbilityId, Is.EqualTo("starter_ability"));
        }

        [Test]
        public void BeginRun_EmptyOverride_UsesKitWeaponId()
        {
            var kit = CreateKit("starter_weapon", "starter_ability");
            var session = ScriptableObject.CreateInstance<RunSession>();

            session.BeginRun(kit, "heavy");
            session.BeginRun(kit, null);
            Assert.That(session.WeaponId, Is.EqualTo("starter_weapon"));

            session.BeginRun(kit, string.Empty);
            Assert.That(session.WeaponId, Is.EqualTo("starter_weapon"));
            Assert.That(session.AbilityId, Is.EqualTo("starter_ability"));
        }

        private static StarterKitDefinition CreateKit(string weaponId, string abilityId)
        {
            var kit = ScriptableObject.CreateInstance<StarterKitDefinition>();
            SetField(kit, "weaponId", weaponId);
            SetField(kit, "abilityId", abilityId);
            return kit;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
