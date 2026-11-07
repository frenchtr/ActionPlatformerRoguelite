using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Abilities
{
    public class AbilityCasterTests
    {
        [Test]
        public void TryCast_PutsAbilityOnCooldown()
        {
            var blink = ScriptableObject.CreateInstance<BlinkAbility>();
            var world = new FakeAbilityWorld();
            var caster = new AbilityCaster(new IAbility[] { blink });
            var context = new AbilityCastContext
            {
                Origin = Vector3.zero,
                Direction = Vector3.right,
                World = world,
            };

            var first = caster.TryCast(0, in context);
            var second = caster.TryCast(0, in context);

            Assert.AreEqual(AbilityCastResult.Success, first);
            Assert.AreEqual(AbilityCastResult.OnCooldown, second);
            Assert.AreEqual(1, world.TeleportCallCount);

            Object.DestroyImmediate(blink);
        }

        [Test]
        public void Tick_ExpiresCooldown()
        {
            var blink = ScriptableObject.CreateInstance<BlinkAbility>();
            var world = new FakeAbilityWorld();
            var caster = new AbilityCaster(new IAbility[] { blink });
            var context = new AbilityCastContext
            {
                Origin = Vector3.zero,
                Direction = Vector3.right,
                World = world,
            };

            Assert.AreEqual(AbilityCastResult.Success, caster.TryCast(0, in context));
            caster.Tick(blink.Cooldown + 0.01f);
            Assert.AreEqual(AbilityCastResult.Success, caster.TryCast(0, in context));
            Assert.AreEqual(2, world.TeleportCallCount);

            Object.DestroyImmediate(blink);
        }
    }
}
