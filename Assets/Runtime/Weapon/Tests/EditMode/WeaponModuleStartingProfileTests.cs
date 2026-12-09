using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapon
{
    public class WeaponModuleStartingProfileTests
    {
        [Test]
        public void ApplyStartingProfile_ReplacesSwing_AndResetKeepsThatProfile()
        {
            var go = new GameObject(nameof(ApplyStartingProfile_ReplacesSwing_AndResetKeepsThatProfile));
            go.SetActive(false);
            var weapon = go.AddComponent<WeaponModule>();
            WeaponCast.Populate(go);
            go.SetActive(true);

            var before = (weapon.Damage as Stat).Base;
            var riposte = go.GetComponent<SwingDamageEffect>().RiposteMultiplier;

            weapon.ApplyStartingProfile(
                28f,
                0.16f,
                0.5f,
                new Vector3(3.4f, 1.8f, 1.5f),
                2.1f);

            var stat = weapon.Damage as Stat;
            Assert.That(stat.Base, Is.EqualTo(28f).Within(0.001f));
            Assert.That(stat.Base, Is.Not.EqualTo(before).Within(0.001f));
            Assert.That(go.GetComponent<SwingDamageEffect>().Damage, Is.EqualTo(28f).Within(0.001f));
            Assert.That(go.GetComponent<ActiveWindowDelivery>().Duration, Is.EqualTo(0.16f).Within(0.001f));
            Assert.That(go.GetComponent<TimedRecovery>().Duration, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(go.GetComponent<ForwardBoxResolver>().ForwardOffset, Is.EqualTo(2.1f).Within(0.001f));
            Assert.That(go.GetComponent<ForwardBoxResolver>().HitboxSize.x, Is.EqualTo(3.4f).Within(0.001f));
            Assert.That(go.GetComponent<SwingDamageEffect>().RiposteMultiplier, Is.EqualTo(riposte).Within(0.001f));

            stat.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.Additive,
                5f,
                go));
            weapon.ReduceRecoveryDuration(0.1f);

            weapon.Reset();

            Assert.That(stat.Base, Is.EqualTo(28f).Within(0.001f));
            Assert.That(stat.Modifiers.Count, Is.EqualTo(0));
            Assert.That(go.GetComponent<SwingDamageEffect>().Damage, Is.EqualTo(28f).Within(0.001f));
            Assert.That(go.GetComponent<TimedRecovery>().Duration, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(weapon.IsEvolved, Is.False);
            Assert.That(go.GetComponent<SwingDamageEffect>().RiposteMultiplier, Is.EqualTo(riposte).Within(0.001f));

            Object.DestroyImmediate(go);
        }
    }
}
