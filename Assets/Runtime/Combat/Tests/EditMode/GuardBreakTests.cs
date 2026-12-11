using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Combat
{
    public class GuardBreakTests
    {
        [Test]
        public void Try_BreakingSource_WhileGuarding_CallsBreakWithOpenSeconds()
        {
            var guard = new StubGuard { IsGuarding = true };
            var source = new BreakingSource { BreaksGuard = true };

            var broke = GuardBreak.Try(source, guard);

            Assert.That(broke, Is.True);
            Assert.That(guard.BreakCallCount, Is.EqualTo(1));
            Assert.That(guard.LastBreakDuration, Is.EqualTo(GuardBreak.OpenSeconds).Within(0.001f));
            Assert.That(GuardBreak.OpenSeconds, Is.EqualTo(1.25f).Within(0.001f));
        }

        [Test]
        public void Try_BreakingSource_WhileNotGuarding_DoesNotBreak()
        {
            var guard = new StubGuard { IsGuarding = false };
            var source = new BreakingSource { BreaksGuard = true };

            var broke = GuardBreak.Try(source, guard);

            Assert.That(broke, Is.False);
            Assert.That(guard.BreakCallCount, Is.EqualTo(0));
        }

        [Test]
        public void Try_LightSource_DoesNotBreak()
        {
            var guard = new StubGuard { IsGuarding = true };
            var source = new BreakingSource { BreaksGuard = false };

            var broke = GuardBreak.Try(source, guard);

            Assert.That(broke, Is.False);
            Assert.That(guard.BreakCallCount, Is.EqualTo(0));
        }

        [Test]
        public void WeaponModule_BreaksGuard_OnlyDuringHeavyCast()
        {
            var player = new GameObject(nameof(WeaponModule_BreaksGuard_OnlyDuringHeavyCast));
            var weaponRoot = new GameObject("Weapon");
            try
            {
                player.SetActive(false);
                var weapon = player.AddComponent<WeaponModule>();
                WeaponCast.ApplyProfile(weaponRoot, WeaponProfile.Shortsword);
                player.SetActive(true);
                weapon.Equip(weaponRoot);

                Assert.That(weapon.BreaksGuard, Is.False);

                HoldUntilHeavy(weapon);

                Assert.That(weapon.BreaksGuard, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(weaponRoot);
            }
        }

        [Test]
        public void Swing_Heavy_LandsFullDamageThroughGuard()
        {
            var remaining = SwingAgainstGuardingTarget(WeaponProfile.Cleaver, heavy: true, startHealth: 100f);

            Assert.That(remaining, Is.EqualTo(100f - WeaponProfile.Cleaver.HeavyDamage).Within(0.001f));
        }

        [Test]
        public void Swing_Light_DealsZeroWhileGuarding()
        {
            var remaining = SwingAgainstGuardingTarget(WeaponProfile.Cleaver, heavy: false, startHealth: 100f);

            Assert.That(remaining, Is.EqualTo(100f).Within(0.001f));
        }

        [Test]
        public void Swing_ShortswordHeavy_AlsoBreaksGuard()
        {
            var remaining = SwingAgainstGuardingTarget(WeaponProfile.Shortsword, heavy: true, startHealth: 100f);

            Assert.That(remaining, Is.EqualTo(100f - WeaponProfile.Shortsword.HeavyDamage).Within(0.001f));
        }

        private static float SwingAgainstGuardingTarget(WeaponProfile profile, bool heavy, float startHealth)
        {
            var player = new GameObject("Player");
            var victim = new GameObject("Victim");
            var weaponRoot = new GameObject("Weapon");
            try
            {
                player.SetActive(false);
                var weapon = player.AddComponent<WeaponModule>();
                WeaponCast.ApplyProfile(weaponRoot, profile);
                player.SetActive(true);
                weapon.Equip(weaponRoot);

                if (heavy)
                {
                    HoldUntilHeavy(weapon);
                }

                victim.SetActive(false);
                var healthBehaviour = victim.AddComponent<HealthBehaviour>();
                var guard = victim.AddComponent<GuardingMitigator>();
                InvokeMessage(healthBehaviour, "Awake");
                victim.SetActive(true);
                healthBehaviour.Health.AddDamageMitigator(guard);

                var effect = player.GetComponentInChildren<SwingDamageEffect>(true);
                var context = new AbilityContext
                {
                    Owner = player,
                };
                context.Targets.Add(healthBehaviour);
                effect.Apply(context);

                return healthBehaviour.Health.Current.Value;
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(victim);
                Object.DestroyImmediate(weaponRoot);
            }
        }

        private static void HoldUntilHeavy(WeaponModule weapon)
        {
            Tick(weapon, new CharacterCommand { AttackDown = true, AttackHeld = true }, 0.1f);
            Tick(weapon, new CharacterCommand { AttackHeld = true }, 0.1f);
        }

        private static void Tick(WeaponModule weapon, CharacterCommand command, float deltaTime)
        {
            weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = command,
                FacingSign = 1,
                DeltaTime = deltaTime,
            });
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private sealed class BreakingSource : IDamageSource, IGuardBreakSource
        {
            public bool BreaksGuard { get; set; }
        }

        private sealed class StubGuard : IHasHealth, IBreakableGuard
        {
            public IHealth Health => null;

            public bool IsGuarding { get; set; }

            public int BreakCallCount { get; private set; }

            public float LastBreakDuration { get; private set; } = -1f;

            public void Break(float duration)
            {
                this.BreakCallCount++;
                this.LastBreakDuration = duration;
                this.IsGuarding = false;
            }
        }

        /// <summary>
        /// Blocks all damage while guarding. A break opens the guard for the same hit.
        /// </summary>
        private sealed class GuardingMitigator : MonoBehaviour, IBreakableGuard, IIncomingDamageMitigator
        {
            public bool IsGuarding { get; private set; } = true;

            public void Break(float duration)
            {
                this.IsGuarding = false;
            }

            public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
            {
                return this.IsGuarding ? 0f : amount;
            }
        }
    }
}
