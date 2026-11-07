using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Abilities
{
    public class AbilityPrototypeTests
    {
        [Test]
        public void Slash_DamagesTargetsInOverlap()
        {
            var slash = ScriptableObject.CreateInstance<SlashAbility>();
            var self = new FakeHasHealth(100f);
            var enemy = new FakeHasHealth(100f);
            var world = new FakeAbilityWorld();
            world.OverlapTargets.Add(self);
            world.OverlapTargets.Add(enemy);

            var result = slash.TryCast(new AbilityCastContext
            {
                Origin = Vector3.zero,
                Direction = Vector3.right,
                SelfHealth = self,
                World = world,
            });

            Assert.AreEqual(AbilityCastResult.Success, result);
            Assert.AreEqual(100f, self.Health.Current.Value);
            Assert.AreEqual(100f - slash.Damage, enemy.Health.Current.Value);

            Object.DestroyImmediate(slash);
        }

        [Test]
        public void Heal_RestoresMissingHealth()
        {
            var heal = ScriptableObject.CreateInstance<HealAbility>();
            var self = new FakeHasHealth(100f);
            self.Health.TakeDamage(null, 40f, null);

            var result = heal.TryCast(new AbilityCastContext
            {
                SelfHealth = self,
                World = new FakeAbilityWorld(),
            });

            Assert.AreEqual(AbilityCastResult.Success, result);
            Assert.AreEqual(90f, self.Health.Current.Value);

            Object.DestroyImmediate(heal);
        }

        [Test]
        public void Heal_FailsWhenAlreadyFull()
        {
            var heal = ScriptableObject.CreateInstance<HealAbility>();
            var self = new FakeHasHealth(100f);

            var result = heal.TryCast(new AbilityCastContext
            {
                SelfHealth = self,
                World = new FakeAbilityWorld(),
            });

            Assert.AreEqual(AbilityCastResult.FailedPreconditions, result);

            Object.DestroyImmediate(heal);
        }

        [Test]
        public void Fireball_RequestsProjectileSpawn()
        {
            var fireball = ScriptableObject.CreateInstance<FireballAbility>();
            var world = new FakeAbilityWorld();

            var result = fireball.TryCast(new AbilityCastContext
            {
                Origin = new Vector3(1f, 2f, 0f),
                Direction = Vector3.left,
                World = world,
                Caster = this,
            });

            Assert.AreEqual(AbilityCastResult.Success, result);
            Assert.AreEqual(1, world.FireballCallCount);
            Assert.IsTrue(world.LastFireball.HasValue);
            Assert.AreEqual(fireball.Damage, world.LastFireball.Value.Damage);
            Assert.AreEqual(Vector3.left, world.LastFireball.Value.Direction);

            Object.DestroyImmediate(fireball);
        }

        [Test]
        public void Blink_TeleportsAlongFacing()
        {
            var blink = ScriptableObject.CreateInstance<BlinkAbility>();
            var world = new FakeAbilityWorld();
            var origin = new Vector3(3f, 1f, 0f);

            var result = blink.TryCast(new AbilityCastContext
            {
                Origin = origin,
                Direction = Vector3.right,
                World = world,
            });

            Assert.AreEqual(AbilityCastResult.Success, result);
            Assert.AreEqual(origin + Vector3.right * blink.Distance, world.LastTeleport);

            Object.DestroyImmediate(blink);
        }
    }
}
