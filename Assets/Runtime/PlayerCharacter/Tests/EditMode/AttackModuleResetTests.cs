using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class AttackModuleResetTests
    {
        [Test]
        public void Reset_ClearsDamageModifiers_ThenRestoresSerializedBase()
        {
            var go = new GameObject(nameof(Reset_ClearsDamageModifiers_ThenRestoresSerializedBase));
            var attack = go.AddComponent<AttackModule>();
            var stat = attack.Damage as Stat;
            Assert.That(stat, Is.Not.Null);
            var serializedBase = stat.Base;

            stat.Base += 8f;
            stat.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.Additive,
                5f,
                go));

            attack.Reset();

            Assert.That(stat.Base, Is.EqualTo(serializedBase).Within(0.001f));
            Assert.That(stat.Value, Is.EqualTo(serializedBase).Within(0.001f));
            Assert.That(stat.Modifiers.Count, Is.EqualTo(0));
            Assert.That(attack.IsEvolved, Is.False);

            Object.DestroyImmediate(go);
        }
    }
}
