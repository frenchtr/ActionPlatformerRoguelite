using System.Collections;
using System.Reflection;
using KinematicCharacterController;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class EnemyDeathFallPlayModeTests
    {
        private GameObject floor;
        private GameObject body;
        private ScriptableSignalBus bus;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (this.body != null)
            {
                Object.Destroy(this.body);
            }

            if (this.floor != null)
            {
                Object.Destroy(this.floor);
            }

            if (this.bus != null)
            {
                Object.Destroy(this.bus);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator AirborneDeath_FallsThenFreezesOnTheFloor()
        {
            var motor = this.BuildEnemy(new Vector3(0f, 5f, 0f));
            yield return null;

            var startY = this.body.transform.position.y;
            this.body.GetComponent<HealthBehaviour>().Health.TakeDamage(null, 1000f, null);

            var fellWhileSimulating = false;
            for (var i = 0; i < 25; i++)
            {
                yield return new WaitForFixedUpdate();
                if (motor.enabled && this.body.transform.position.y < startY - 0.25f)
                {
                    fellWhileSimulating = true;
                    break;
                }
            }

            Assert.That(
                fellWhileSimulating,
                Is.True,
                $"Corpse froze in the air at y={this.body.transform.position.y} (started {startY}), motor enabled={motor.enabled}.");

            var settled = false;
            for (var i = 0; i < 180; i++)
            {
                yield return new WaitForFixedUpdate();
                var y = this.body.transform.position.y;
                if (!motor.enabled && y > -0.2f && y < 0.35f)
                {
                    settled = true;
                    break;
                }
            }

            Assert.That(
                settled,
                Is.True,
                $"Expected the corpse on the floor with the motor frozen. y={this.body.transform.position.y}, motor enabled={motor.enabled}.");
        }

        [UnityTest]
        public IEnumerator GroundedDeath_FreezesOnTheFloor()
        {
            var motor = this.BuildEnemy(new Vector3(0f, 0.05f, 0f));
            var grounded = false;
            for (var i = 0; i < 30; i++)
            {
                yield return new WaitForFixedUpdate();
                if (motor.GroundingStatus.IsStableOnGround)
                {
                    grounded = true;
                    break;
                }
            }

            Assert.That(
                grounded,
                Is.True,
                $"Enemy never landed before the kill. y={this.body.transform.position.y}.");

            var groundedY = this.body.transform.position.y;
            this.body.GetComponent<HealthBehaviour>().Health.TakeDamage(null, 1000f, null);

            var frozen = false;
            for (var i = 0; i < 20; i++)
            {
                yield return new WaitForFixedUpdate();
                if (!motor.enabled)
                {
                    frozen = true;
                    break;
                }
            }

            Assert.That(frozen, Is.True, "A grounded corpse should freeze its motor for the death pose.");
            Assert.That(
                this.body.transform.position.y,
                Is.EqualTo(groundedY).Within(0.2f),
                "A grounded corpse should stay on the floor.");
        }

        private KinematicCharacterMotor BuildEnemy(Vector3 position)
        {
            this.floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            this.floor.name = "Floor";
            this.floor.transform.position = new Vector3(0f, -0.5f, 0f);
            this.floor.transform.localScale = new Vector3(20f, 1f, 8f);

            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            this.body = new GameObject("DyingEnemy");
            this.body.SetActive(false);
            this.body.AddComponent<CapsuleCollider>();
            var motor = this.body.AddComponent<KinematicCharacterMotor>();
            this.body.AddComponent<MoveModule>();
            this.body.AddComponent<CharacterMovementController>();
            var health = this.body.AddComponent<HealthBehaviour>();
            var death = this.body.AddComponent<EnemyDeath>();
            SetField(health, "signalBus", this.bus);
            SetField(health, "baseMaximum", 10f);
            SetField(death, "healthBehaviour", health);
            SetField(death, "signalBus", this.bus);
            SetField(death, "deathPoseSeconds", 30f);
            this.body.transform.position = position;
            this.body.SetActive(true);
            return motor;
        }

        private static void SetField(Object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
