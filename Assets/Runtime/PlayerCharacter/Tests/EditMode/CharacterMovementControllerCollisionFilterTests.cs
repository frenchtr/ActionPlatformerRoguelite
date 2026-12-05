using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class CharacterMovementControllerCollisionFilterTests
    {
        [Test]
        public void IsColliderValidForCollisions_IgnoresOtherCharacterMotors_WhenFlagEnabled()
        {
            var selfGo = new GameObject("Self");
            var otherGo = new GameObject("Other");
            try
            {
                var controller = selfGo.AddComponent<CharacterMovementController>();
                otherGo.AddComponent<CharacterMovementController>();
                var otherCollider = otherGo.AddComponent<CapsuleCollider>();

                controller.IgnoreOtherCharacterMotors = true;

                Assert.That(controller.IsColliderValidForCollisions(otherCollider), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(selfGo);
                Object.DestroyImmediate(otherGo);
            }
        }

        [Test]
        public void IsColliderValidForCollisions_AllowsOtherCharacterMotors_WhenFlagDisabled()
        {
            var selfGo = new GameObject("Self");
            var otherGo = new GameObject("Other");
            try
            {
                var controller = selfGo.AddComponent<CharacterMovementController>();
                otherGo.AddComponent<CharacterMovementController>();
                var otherCollider = otherGo.AddComponent<CapsuleCollider>();

                controller.IgnoreOtherCharacterMotors = false;

                Assert.That(controller.IsColliderValidForCollisions(otherCollider), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(selfGo);
                Object.DestroyImmediate(otherGo);
            }
        }

        [Test]
        public void IsColliderValidForCollisions_AllowsNonCharacterColliders_RegardlessOfFlag()
        {
            var selfGo = new GameObject("Self");
            var wallGo = new GameObject("Wall");
            try
            {
                var controller = selfGo.AddComponent<CharacterMovementController>();
                var wallCollider = wallGo.AddComponent<BoxCollider>();

                controller.IgnoreOtherCharacterMotors = true;
                Assert.That(controller.IsColliderValidForCollisions(wallCollider), Is.True);

                controller.IgnoreOtherCharacterMotors = false;
                Assert.That(controller.IsColliderValidForCollisions(wallCollider), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(selfGo);
                Object.DestroyImmediate(wallGo);
            }
        }

        [Test]
        public void IsColliderValidForCollisions_IgnoresDamageables_WhenFlagEnabled()
        {
            var selfGo = new GameObject("Self");
            var enemyGo = new GameObject("Enemy");
            try
            {
                var controller = selfGo.AddComponent<CharacterMovementController>();
                enemyGo.SetActive(false);
                var health = enemyGo.AddComponent<HealthBehaviour>();
                var enemyCollider = enemyGo.AddComponent<CapsuleCollider>();
                InvokeAwake(health);
                enemyGo.SetActive(true);

                controller.IgnoreDamageableColliders = true;
                Assert.That(controller.IsColliderValidForCollisions(enemyCollider), Is.False);

                controller.IgnoreDamageableColliders = false;
                Assert.That(controller.IsColliderValidForCollisions(enemyCollider), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(selfGo);
                Object.DestroyImmediate(enemyGo);
            }
        }

        [Test]
        public void IsColliderValidForCollisions_AllowsWalls_WhenIgnoringDamageables()
        {
            var selfGo = new GameObject("Self");
            var wallGo = new GameObject("Wall");
            try
            {
                var controller = selfGo.AddComponent<CharacterMovementController>();
                var wallCollider = wallGo.AddComponent<BoxCollider>();

                controller.IgnoreDamageableColliders = true;
                Assert.That(controller.IsColliderValidForCollisions(wallCollider), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(selfGo);
                Object.DestroyImmediate(wallGo);
            }
        }

        private static void InvokeAwake(object target)
        {
            var method = target.GetType().GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null);
            method.Invoke(target, null);
        }
    }
}
