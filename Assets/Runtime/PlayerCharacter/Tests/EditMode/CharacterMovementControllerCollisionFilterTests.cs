using System.Reflection;
using KinematicCharacterController;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class CharacterMovementControllerCollisionFilterTests
    {
        [Test]
        public void IsColliderValidForCollisions_IgnoresOtherCharacterMotors_WhenFlagDisabled()
        {
            var selfGo = new GameObject("Self");
            var otherGo = new GameObject("Other");
            try
            {
                var controller = selfGo.AddComponent<CharacterMovementController>();
                otherGo.AddComponent<CharacterMovementController>();
                var otherCollider = otherGo.AddComponent<CapsuleCollider>();

                controller.IgnoreOtherCharacterMotors = false;
                Assert.That(controller.IsColliderValidForCollisions(otherCollider), Is.False);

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
        public void IsColliderValidForCollisions_IgnoresHealthCollidersWithoutAMotor_WhenFlagDisabled()
        {
            var selfGo = new GameObject("Self");
            var dummyGo = new GameObject("Dummy");
            try
            {
                var controller = selfGo.AddComponent<CharacterMovementController>();
                dummyGo.SetActive(false);
                var health = dummyGo.AddComponent<HealthBehaviour>();
                var dummyCollider = dummyGo.AddComponent<CapsuleCollider>();
                InvokeAwake(health);
                dummyGo.SetActive(true);

                Assert.That(dummyGo.GetComponent<KinematicCharacterMotor>(), Is.Null);

                controller.IgnoreDamageableColliders = false;
                Assert.That(controller.IsColliderValidForCollisions(dummyCollider), Is.False);

                controller.IgnoreDamageableColliders = true;
                Assert.That(controller.IsColliderValidForCollisions(dummyCollider), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(selfGo);
                Object.DestroyImmediate(dummyGo);
            }
        }

        [Test]
        public void IsColliderValidForCollisions_AllowsWalls_RegardlessOfFlags()
        {
            var selfGo = new GameObject("Self");
            var wallGo = new GameObject("Wall");
            try
            {
                var controller = selfGo.AddComponent<CharacterMovementController>();
                var wallCollider = wallGo.AddComponent<BoxCollider>();

                controller.IgnoreOtherCharacterMotors = true;
                controller.IgnoreDamageableColliders = true;
                Assert.That(controller.IsColliderValidForCollisions(wallCollider), Is.True);

                controller.IgnoreOtherCharacterMotors = false;
                controller.IgnoreDamageableColliders = false;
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
