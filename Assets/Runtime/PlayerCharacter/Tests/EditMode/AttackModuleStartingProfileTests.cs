using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class AttackModuleStartingProfileTests
    {
        [Test]
        public void ApplyStartingProfile_ReplacesSwing_AndResetKeepsThatProfile()
        {
            var go = new GameObject(nameof(ApplyStartingProfile_ReplacesSwing_AndResetKeepsThatProfile));
            var attack = go.AddComponent<AttackModule>();
            var before = (attack.Damage as Stat).Base;

            attack.ApplyStartingProfile(
                28f,
                0.16f,
                0.5f,
                new Vector3(3.4f, 1.8f, 1.5f),
                2.1f);

            var stat = attack.Damage as Stat;
            Assert.That(stat.Base, Is.EqualTo(28f).Within(0.001f));
            Assert.That(stat.Base, Is.Not.EqualTo(before).Within(0.001f));
            Assert.That(Recovery(attack), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(Forward(attack), Is.EqualTo(2.1f).Within(0.001f));

            stat.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.Additive,
                5f,
                go));
            attack.ReduceRecoveryDuration(0.1f);

            attack.Reset();

            Assert.That(stat.Base, Is.EqualTo(28f).Within(0.001f));
            Assert.That(stat.Modifiers.Count, Is.EqualTo(0));
            Assert.That(Recovery(attack), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(attack.IsEvolved, Is.False);

            Object.DestroyImmediate(go);
        }

        private static float Recovery(AttackModule attack)
        {
            return (float)typeof(AttackModule)
                .GetField("recoveryDuration", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(attack);
        }

        private static float Forward(AttackModule attack)
        {
            return (float)typeof(AttackModule)
                .GetField("hitboxForwardOffset", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(attack);
        }
    }
}
