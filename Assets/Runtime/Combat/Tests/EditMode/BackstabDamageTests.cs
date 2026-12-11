using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Combat
{
    public class BackstabDamageTests
    {
        [Test]
        public void Resolve_FacingRight_AttackerOnTheLeft_Multiplies()
        {
            var amount = BackstabDamage.Resolve(20f, attackerX: -1f, victimX: 0f, victimFacingSign: 1);

            Assert.That(amount, Is.EqualTo(30f));
        }

        [Test]
        public void Resolve_FacingLeft_AttackerOnTheRight_Multiplies()
        {
            var amount = BackstabDamage.Resolve(20f, attackerX: 1f, victimX: 0f, victimFacingSign: -1);

            Assert.That(amount, Is.EqualTo(30f));
        }

        [Test]
        public void Resolve_AttackerInFront_IsUnchanged()
        {
            var amount = BackstabDamage.Resolve(20f, attackerX: 1f, victimX: 0f, victimFacingSign: 1);

            Assert.That(amount, Is.EqualTo(20f));
        }

        [Test]
        public void Resolve_SameX_IsUnchanged()
        {
            var amount = BackstabDamage.Resolve(20f, attackerX: 0f, victimX: 0f, victimFacingSign: 1);

            Assert.That(amount, Is.EqualTo(20f));
        }

        [Test]
        public void Resolve_InsideEpsilonBand_IsUnchanged()
        {
            var amount = BackstabDamage.Resolve(
                20f,
                attackerX: -BackstabDamage.BehindEpsilon + 0.01f,
                victimX: 0f,
                victimFacingSign: 1);

            Assert.That(amount, Is.EqualTo(20f));
        }

        [Test]
        public void Resolve_MissingFacing_IsUnchanged()
        {
            var attacker = new GameObject("Attacker");
            var victim = new GameObject("Victim");
            try
            {
                attacker.transform.position = new Vector3(-1f, 0f, 0f);
                var source = attacker.AddComponent<TestSource>();
                var target = victim.AddComponent<HealthBehaviour>();

                var amount = BackstabDamage.Resolve(source, target, 20f);

                Assert.That(amount, Is.EqualTo(20f));
            }
            finally
            {
                Object.DestroyImmediate(attacker);
                Object.DestroyImmediate(victim);
            }
        }

        [Test]
        public void IsBehind_FacingRight_AttackerOnTheLeft_IsTrue()
        {
            AssertIsBehind(attackerX: -1f, facingSign: 1, expected: true);
        }

        [Test]
        public void IsBehind_FacingRight_AttackerOnTheRight_IsFalse()
        {
            AssertIsBehind(attackerX: 1f, facingSign: 1, expected: false);
        }

        [Test]
        public void IsBehind_NonComponentSource_IsFalse()
        {
            var victim = new GameObject("Victim");
            try
            {
                victim.SetActive(false);
                var movement = victim.AddComponent<CharacterMovementController>();
                movement.SetFacingSign(1);

                Assert.That(BackstabDamage.IsBehind(new NonComponentSource(), movement), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(victim);
            }
        }

        [Test]
        public void IsBehind_MissingFacing_IsFalse()
        {
            var attacker = new GameObject("Attacker");
            var victim = new GameObject("Victim");
            try
            {
                attacker.transform.position = new Vector3(-1f, 0f, 0f);
                var source = attacker.AddComponent<TestSource>();

                Assert.That(BackstabDamage.IsBehind(source, victim.transform), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(attacker);
                Object.DestroyImmediate(victim);
            }
        }

        private static void AssertIsBehind(float attackerX, int facingSign, bool expected)
        {
            var attacker = new GameObject("Attacker");
            var victim = new GameObject("Victim");
            try
            {
                attacker.transform.position = new Vector3(attackerX, 0f, 0f);
                var source = attacker.AddComponent<TestSource>();

                victim.SetActive(false);
                victim.transform.position = Vector3.zero;
                var movement = victim.AddComponent<CharacterMovementController>();
                movement.SetFacingSign(facingSign);

                Assert.That(BackstabDamage.IsBehind(source, movement), Is.EqualTo(expected));
            }
            finally
            {
                Object.DestroyImmediate(attacker);
                Object.DestroyImmediate(victim);
            }
        }

        [Test]
        public void Resolve_RiposteAmount_IsMultipliedAgain()
        {
            var amount = BackstabDamage.Resolve(30f, attackerX: -1f, victimX: 0f, victimFacingSign: 1);

            Assert.That(amount, Is.EqualTo(45f));
        }

        [Test]
        public void Resolve_UsesBodyFacing_NotAChildHealthOffset()
        {
            var attacker = new GameObject("Attacker");
            var body = new GameObject("Body");
            try
            {
                attacker.transform.position = new Vector3(-1f, 0f, 0f);
                var source = attacker.AddComponent<TestSource>();

                body.SetActive(false);
                var movement = body.AddComponent<CharacterMovementController>();
                movement.SetFacingSign(1);
                var child = new GameObject("Health");
                child.transform.SetParent(body.transform, false);
                child.transform.position = new Vector3(-2f, 0f, 0f);
                var target = child.AddComponent<HealthBehaviour>();

                var amount = BackstabDamage.Resolve(source, target, 20f);

                Assert.That(amount, Is.EqualTo(30f));
            }
            finally
            {
                Object.DestroyImmediate(attacker);
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void Hitbox_FromBehind_DealsBonusDamage()
        {
            var health = HitFrom(attackerX: -2f, facingSign: 1);

            Assert.That(health, Is.EqualTo(70f));
        }

        [Test]
        public void Hitbox_FromTheFront_DealsBaseDamage()
        {
            var health = HitFrom(attackerX: 2f, facingSign: 1);

            Assert.That(health, Is.EqualTo(80f));
        }

        private static float HitFrom(float attackerX, int facingSign)
        {
            var attacker = new GameObject("Attacker");
            var victim = new GameObject("Victim");
            try
            {
                attacker.transform.position = new Vector3(attackerX, 0f, 0f);
                var source = attacker.AddComponent<TestSource>();

                victim.SetActive(false);
                victim.transform.position = Vector3.zero;
                var health = victim.AddComponent<HealthBehaviour>();
                var movement = victim.AddComponent<CharacterMovementController>();
                var box = victim.AddComponent<BoxCollider>();
                box.size = Vector3.one;
                movement.SetFacingSign(facingSign);
                InvokeMessage(health, "Awake");
                victim.SetActive(true);
                Physics.SyncTransforms();

                var applied = HitboxUtility.ApplyBoxDamage(
                    source,
                    attacker.transform,
                    victim.transform.position,
                    Vector3.one * 2f,
                    20f,
                    (LayerMask)~0,
                    new HashSet<int>());

                Assert.That(applied, Is.EqualTo(1));
                return health.Health.Current.Value;
            }
            finally
            {
                Object.DestroyImmediate(victim);
                Object.DestroyImmediate(attacker);
            }
        }

        private sealed class TestSource : MonoBehaviour, IDamageSource
        {
        }

        private sealed class NonComponentSource : IDamageSource
        {
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }
}
