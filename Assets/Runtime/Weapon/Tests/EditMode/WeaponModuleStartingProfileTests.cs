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
                36f,
                0.2f,
                0.58f,
                new Vector3(3.6f, 2f, 1.5f),
                2.2f,
                0.85f);

            var stat = weapon.Damage as Stat;
            Assert.That(stat.Base, Is.EqualTo(36f).Within(0.001f));
            Assert.That(stat.Base, Is.Not.EqualTo(before).Within(0.001f));
            Assert.That(go.GetComponent<SwingDamageEffect>().Damage, Is.EqualTo(36f).Within(0.001f));
            Assert.That(go.GetComponent<ActiveWindowDelivery>().Duration, Is.EqualTo(0.2f).Within(0.001f));
            Assert.That(go.GetComponent<TimedRecovery>().Duration, Is.EqualTo(0.58f).Within(0.001f));
            Assert.That(go.GetComponent<ForwardBoxResolver>().ForwardOffset, Is.EqualTo(2.2f).Within(0.001f));
            Assert.That(go.GetComponent<ForwardBoxResolver>().HitboxSize.x, Is.EqualTo(3.6f).Within(0.001f));
            Assert.That(go.GetComponent<ImpactShakeEffect>().Force, Is.EqualTo(0.85f).Within(0.001f));
            Assert.That(go.GetComponent<SwingDamageEffect>().RiposteMultiplier, Is.EqualTo(riposte).Within(0.001f));

            stat.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.Additive,
                5f,
                go));
            weapon.ReduceRecoveryDuration(0.1f);

            weapon.Reset();

            Assert.That(stat.Base, Is.EqualTo(36f).Within(0.001f));
            Assert.That(stat.Modifiers.Count, Is.EqualTo(0));
            Assert.That(go.GetComponent<SwingDamageEffect>().Damage, Is.EqualTo(36f).Within(0.001f));
            Assert.That(go.GetComponent<TimedRecovery>().Duration, Is.EqualTo(0.58f).Within(0.001f));
            Assert.That(go.GetComponent<ImpactShakeEffect>().Force, Is.EqualTo(0.85f).Within(0.001f));
            Assert.That(weapon.IsEvolved, Is.False);
            Assert.That(go.GetComponent<SwingDamageEffect>().RiposteMultiplier, Is.EqualTo(riposte).Within(0.001f));

            Object.DestroyImmediate(go);
        }
    }
}
