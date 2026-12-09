using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class AttackModuleSwingTests
    {
        [Test]
        public void IsSwinging_StaysTrueThroughRecovery_AfterTheActiveWindow()
        {
            var body = new GameObject(nameof(this.IsSwinging_StaysTrueThroughRecovery_AfterTheActiveWindow));
            var attack = body.AddComponent<AttackModule>();
            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = CharacterAnimationPose.ActiveDuration,
            };

            attack.BeforeUpdate(context);

            Assert.That(attack.IsAttacking, Is.True);
            Assert.That(attack.IsSwinging, Is.True);

            attack.AfterUpdate(context);

            Assert.That(attack.IsAttacking, Is.False);
            Assert.That(attack.IsSwinging, Is.True);

            context.Command = default;
            context.DeltaTime = CharacterAnimationPose.RecoveryDuration;
            attack.BeforeUpdate(context);

            Assert.That(attack.IsSwinging, Is.False);
            Object.DestroyImmediate(body);
        }
    }
}
