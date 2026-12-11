using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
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
        public void Try_ShortswordSource_DoesNotBreak()
        {
            var guard = new StubGuard { IsGuarding = true };
            var source = new BreakingSource { BreaksGuard = false };

            var broke = GuardBreak.Try(source, guard);

            Assert.That(broke, Is.False);
            Assert.That(guard.BreakCallCount, Is.EqualTo(0));
        }

        [Test]
        public void Profiles_ReportBreaksGuard_ForCommittedMeleeOnly()
        {
            Assert.That(WeaponProfile.Cleaver.BreaksGuard, Is.True);
            Assert.That(WeaponProfile.Greatsword.BreaksGuard, Is.True);
            Assert.That(WeaponProfile.Shortsword.BreaksGuard, Is.False);
        }

        [Test]
        public void ApplyProfile_StampsBreaksGuard_OntoSwingDamageEffect()
        {
            var cleaver = new GameObject(nameof(ApplyProfile_StampsBreaksGuard_OntoSwingDamageEffect) + "_Cleaver");
            var shortsword = new GameObject(nameof(ApplyProfile_StampsBreaksGuard_OntoSwingDamageEffect) + "_Shortsword");
            try
            {
                WeaponCast.ApplyProfile(cleaver, WeaponProfile.Cleaver);
                WeaponCast.ApplyProfile(shortsword, WeaponProfile.Shortsword);

                Assert.That(cleaver.GetComponentInChildren<SwingDamageEffect>(true).BreaksGuard, Is.True);
                Assert.That(shortsword.GetComponentInChildren<SwingDamageEffect>(true).BreaksGuard, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(cleaver);
                Object.DestroyImmediate(shortsword);
            }
        }

        [Test]
        public void Swing_BreakingWeapon_LandsFullDamageThroughGuard()
        {
            var remaining = SwingAgainstGuardingTarget(WeaponProfile.Cleaver, startHealth: 100f);

            Assert.That(remaining, Is.EqualTo(100f - WeaponProfile.Cleaver.Damage).Within(0.001f));
        }

        [Test]
        public void Swing_Shortsword_DealsZeroWhileGuarding()
        {
            var remaining = SwingAgainstGuardingTarget(WeaponProfile.Shortsword, startHealth: 100f);

            Assert.That(remaining, Is.EqualTo(100f).Within(0.001f));
        }

        private static float SwingAgainstGuardingTarget(WeaponProfile profile, float startHealth)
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
