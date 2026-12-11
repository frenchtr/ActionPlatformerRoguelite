using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Combat
{
    public class RiposteAnimationTests
    {
        private GameObject player;
        private WeaponModule weapon;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject(nameof(RiposteAnimationTests));
            this.player.SetActive(false);
            this.weapon = this.player.AddComponent<WeaponModule>();
            var sword = new GameObject("Shortsword");
            WeaponCast.ApplyProfile(sword, WeaponProfile.Shortsword);
            this.weapon.Equip(sword);
            Object.DestroyImmediate(sword);
            this.player.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.player != null)
            {
                Object.DestroyImmediate(this.player);
            }
        }

        [Test]
        public void ForSwing_UsesTheRiposteClipOnlyWhileTheFollowUpPlays()
        {
            var swing = new AnimationClip { name = "swing" };
            var riposte = new AnimationClip { name = "riposte" };

            Assert.That(RiposteClipSelection.ForSwing(swing, riposte, false), Is.SameAs(swing));
            Assert.That(RiposteClipSelection.ForSwing(swing, riposte, true), Is.SameAs(riposte));
            Assert.That(RiposteClipSelection.ForSwing(swing, null, true), Is.SameAs(swing));

            Object.DestroyImmediate(swing);
            Object.DestroyImmediate(riposte);
        }

        [Test]
        public void GuardBreak_ArmsOneFollowUpSwing()
        {
            this.HoldUntilHeavy();
            this.ApplyBreak();
            Assert.That(this.weapon.PlayingRiposte, Is.False);

            this.FinishCast();
            this.Tap();

            Assert.That(this.weapon.PlayingRiposte, Is.True);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));

            this.FinishCast();
            this.Tap();

            Assert.That(this.weapon.PlayingRiposte, Is.False);
        }

        [Test]
        public void LightSwing_DoesNotArmARiposte()
        {
            this.Tap();
            this.ApplyBreak();
            this.FinishCast();
            this.Tap();

            Assert.That(this.weapon.PlayingRiposte, Is.False);
        }

        [Test]
        public void FollowUp_ExpiresAfterTheGuardBreakWindow()
        {
            this.weapon.ArmRiposteFollowUp();
            this.Tick(default, GuardBreak.OpenSeconds + 0.05f);
            this.Tap();

            Assert.That(this.weapon.PlayingRiposte, Is.False);
        }

        private void ApplyBreak()
        {
            var victim = new GameObject("Victim");
            victim.SetActive(false);
            var health = victim.AddComponent<HealthBehaviour>();
            victim.AddComponent<OpenGuard>();
            var awake = typeof(HealthBehaviour).GetMethod(
                "Awake",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            awake.Invoke(health, null);
            victim.SetActive(true);

            var effect = this.player.GetComponentInChildren<SwingDamageEffect>(true);
            var context = new AbilityContext { Owner = this.player };
            context.Targets.Add(health);
            effect.Apply(context);
            Object.DestroyImmediate(victim);
        }

        private void HoldUntilHeavy()
        {
            this.Tick(new CharacterCommand { AttackDown = true, AttackHeld = true }, 0.1f);
            this.Tick(new CharacterCommand { AttackHeld = true }, 0.1f);
            Assert.That(this.weapon.BreaksGuard, Is.True);
        }

        private void Tap()
        {
            this.Tick(new CharacterCommand { AttackDown = true }, 0.016f);
        }

        private void FinishCast()
        {
            for (var i = 0; i < 8 && this.weapon.ActiveAbility.State != AbilityState.Idle; i++)
            {
                this.Tick(default, 1f);
            }

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
        }

        private void Tick(CharacterCommand command, float deltaTime)
        {
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = command,
                FacingSign = 1,
                DeltaTime = deltaTime,
            });
        }

        private sealed class OpenGuard : MonoBehaviour, IBreakableGuard
        {
            public bool IsGuarding { get; private set; } = true;

            public void Break(float duration)
            {
                this.IsGuarding = false;
            }
        }
    }
}
