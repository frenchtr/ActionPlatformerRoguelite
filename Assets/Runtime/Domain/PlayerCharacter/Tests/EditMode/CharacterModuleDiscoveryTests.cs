using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class CharacterModuleDiscoveryTests
    {
        [Test]
        public void GetComponents_IncludesAbilityCasterWhenItIsACharacterModule()
        {
            var go = new GameObject("Player");
            go.AddComponent<MoveModule>();
            go.AddComponent<WeaponModule>();
            go.AddComponent<AbilityCasterModule>();

            var modules = go.GetComponents<CharacterModule>();

            Assert.That(modules, Has.Some.TypeOf<AbilityCasterModule>());
            Assert.That(modules, Has.Some.TypeOf<WeaponModule>());
            Assert.That(modules.Length, Is.GreaterThanOrEqualTo(3));

            Object.DestroyImmediate(go);
        }

        [Test]
        public void StaleSerializedModules_WouldOmitAbility_UntilRediscovered()
        {
            var go = new GameObject("Player");
            var move = go.AddComponent<MoveModule>();
            var attack = go.AddComponent<WeaponModule>();
            go.AddComponent<AbilityCasterModule>();

            // Simulates a prefab/scene modules[] baked before ability became a CharacterModule.
            CharacterModule[] stale = { move, attack };
            Assert.That(stale, Has.None.TypeOf<AbilityCasterModule>());

            var rediscovered = go.GetComponents<CharacterModule>();
            Assert.That(rediscovered, Has.Some.TypeOf<AbilityCasterModule>());

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Awake_InitializesMotorInitialTickPose_ToSpawnPosition_RegardlessOfAwakeOrder()
        {
            var spawnPos = new Vector3(145f, 0.05f, 0f);
            var spawnRot = Quaternion.Euler(0f, 180f, 0f);

            // Order 1: CharacterMovementController.Awake runs before KinematicCharacterMotor.Awake.
            var firstGo = new GameObject("Enemy_ControllerFirst");
            firstGo.SetActive(false);
            try
            {
                firstGo.transform.SetPositionAndRotation(spawnPos, spawnRot);
                var controller = firstGo.AddComponent<CharacterMovementController>();
                var motor = FindMotorComponent(firstGo);
                Assert.That(motor, Is.Not.Null);

                InvokeMessage(controller, "Awake");
                InvokeMessage(motor, "Awake");

                AssertMotorInitialTickPose(motor, spawnPos, spawnRot);
            }
            finally
            {
                Object.DestroyImmediate(firstGo);
            }

            // Order 2: KinematicCharacterMotor.Awake runs before CharacterMovementController.Awake.
            var secondGo = new GameObject("Enemy_MotorFirst");
            secondGo.SetActive(false);
            try
            {
                secondGo.transform.SetPositionAndRotation(spawnPos, spawnRot);
                var controller = secondGo.AddComponent<CharacterMovementController>();
                var motor = FindMotorComponent(secondGo);
                Assert.That(motor, Is.Not.Null);

                InvokeMessage(motor, "Awake");
                InvokeMessage(controller, "Awake");

                AssertMotorInitialTickPose(motor, spawnPos, spawnRot);
            }
            finally
            {
                Object.DestroyImmediate(secondGo);
            }
        }

        private static Component FindMotorComponent(GameObject go)
        {
            var behaviours = go.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null && behaviours[i].GetType().Name == "KinematicCharacterMotor")
                {
                    return behaviours[i];
                }
            }

            return null;
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, null);
        }

        private static void AssertMotorInitialTickPose(Component motor, Vector3 expectedPos, Quaternion expectedRot)
        {
            var posField = motor.GetType().GetField("InitialTickPosition", BindingFlags.Instance | BindingFlags.Public);
            var rotField = motor.GetType().GetField("InitialTickRotation", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(posField, Is.Not.Null);
            Assert.That(rotField, Is.Not.Null);

            var actualPos = (Vector3)posField.GetValue(motor);
            var actualRot = (Quaternion)rotField.GetValue(motor);

            Assert.That(actualPos, Is.EqualTo(expectedPos).Within(0.001f));
            Assert.That(Quaternion.Angle(actualRot, expectedRot), Is.LessThan(0.1f));
        }
    }
}
