using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapon
{
    public class AttackChainRulesTests
    {
        [Test]
        public void Buffer_AdvancesOneStep_AndStopsAfterTheThirdSwing()
        {
            var chain = new AttackChain();

            Assert.That(chain.TryBuffer(), Is.True);
            Assert.That(chain.Consume(out var step), Is.True);
            Assert.That(step, Is.EqualTo(1));

            Assert.That(chain.TryBuffer(), Is.True);
            Assert.That(chain.Consume(out step), Is.True);
            Assert.That(step, Is.EqualTo(2));

            Assert.That(chain.TryBuffer(), Is.False);
            Assert.That(chain.Step, Is.EqualTo(2));

            chain.Reset();
            Assert.That(chain.Step, Is.EqualTo(0));
            Assert.That(chain.TryBuffer(), Is.True);
        }

        [Test]
        public void ForChain_UsesTheStepClip_AndFallsBackWhenALaterClipIsMissing()
        {
            var first = new AnimationClip { name = "a" };
            var second = new AnimationClip { name = "b" };
            var third = new AnimationClip { name = "c" };

            Assert.That(SwingClipSelection.ForChain(first, second, third, 0), Is.SameAs(first));
            Assert.That(SwingClipSelection.ForChain(first, second, third, 1), Is.SameAs(second));
            Assert.That(SwingClipSelection.ForChain(first, second, third, 2), Is.SameAs(third));
            Assert.That(SwingClipSelection.ForChain(first, null, null, 2), Is.SameAs(first));

            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
            Object.DestroyImmediate(third);
        }
    }

    public class AttackChainSimulationTests
    {
        private GameObject player;
        private WeaponModule weapon;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject(nameof(AttackChainSimulationTests));
            this.player.SetActive(false);
            this.weapon = this.player.AddComponent<WeaponModule>();
            var sword = new GameObject("Greatsword");
            WeaponCast.ApplyProfile(sword, WeaponProfile.Greatsword);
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

            foreach (var arrow in Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(arrow.gameObject);
            }
        }

        [Test]
        public void PressDuringRecovery_StartsTheNextSwingBeforeTheFollowThroughEnds()
        {
            this.Tap();
            this.AdvanceTo(AbilityState.Recovery);
            Assert.That(this.weapon.ChainStep, Is.EqualTo(0));
            Assert.That(this.weapon.ActiveAbility.PhaseTimeRemaining, Is.GreaterThan(0.4f));

            this.Tick(new CharacterCommand { AttackDown = true }, 0.02f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
            Assert.That(this.weapon.ActiveAbility.PhaseTimeRemaining, Is.LessThanOrEqualTo(AttackChain.LinkGap));

            this.Tick(default, AttackChain.LinkGap);

            Assert.That(this.weapon.ChainStep, Is.EqualTo(1));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
        }

        [Test]
        public void ThreePresses_PlayThreeSteps_AndTheFourthDoesNotLink()
        {
            this.Tap();
            this.Link();
            Assert.That(this.weapon.ChainStep, Is.EqualTo(1));

            this.Link();
            Assert.That(this.weapon.ChainStep, Is.EqualTo(2));

            this.AdvanceTo(AbilityState.Recovery);
            var remaining = this.weapon.ActiveAbility.PhaseTimeRemaining;
            this.Tick(new CharacterCommand { AttackDown = true }, 0.02f);

            Assert.That(this.weapon.ChainStep, Is.EqualTo(2));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
            Assert.That(this.weapon.ActiveAbility.PhaseTimeRemaining, Is.GreaterThan(remaining - 0.05f));
        }

        [Test]
        public void WaitingOutRecovery_ReturnsToTheFirstSwing()
        {
            this.Tap();
            this.Link();
            Assert.That(this.weapon.ChainStep, Is.EqualTo(1));

            this.FinishCast();

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.weapon.ChainStep, Is.EqualTo(0));

            this.Tap();
            Assert.That(this.weapon.ChainStep, Is.EqualTo(0));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
        }

        [Test]
        public void HeavySwing_DoesNotContinueAChain()
        {
            this.Tap();
            this.Link();
            this.FinishCast();

            this.Tick(new CharacterCommand { AttackDown = true, AttackHeld = true }, 0.1f);
            this.Tick(new CharacterCommand { AttackHeld = true }, 0.1f);

            Assert.That(this.weapon.ChainStep, Is.EqualTo(0));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
        }

        [Test]
        public void Bow_DoesNotChain()
        {
            var bow = new GameObject("Bow");
            WeaponCast.ApplyBow(bow);
            this.weapon.Equip(bow);
            Object.DestroyImmediate(bow);

            this.Tick(new CharacterCommand { AttackDown = true, AttackHeld = true }, 0.05f);
            this.Tick(default, 0.016f);
            this.AdvanceTo(AbilityState.Recovery);
            this.Tick(new CharacterCommand { AttackDown = true }, 0.02f);
            this.Tick(default, AttackChain.LinkGap);

            Assert.That(this.weapon.ChainStep, Is.EqualTo(0));
            Assert.That(this.weapon.ActiveAbility.State, Is.Not.EqualTo(AbilityState.Windup));
        }

        private void Tap()
        {
            this.Tick(new CharacterCommand { AttackDown = true }, 0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
        }

        private void Link()
        {
            this.AdvanceTo(AbilityState.Recovery);
            this.Tick(new CharacterCommand { AttackDown = true }, 0.02f);
            this.Tick(default, AttackChain.LinkGap);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
        }

        private void AdvanceTo(AbilityState state)
        {
            for (var i = 0; i < 8 && this.weapon.ActiveAbility.State != state; i++)
            {
                this.Tick(default, 1f);
            }

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(state));
        }

        private void FinishCast()
        {
            for (var i = 0; i < 8 && this.weapon.ActiveAbility.State != AbilityState.Idle; i++)
            {
                this.Tick(default, 1f);
            }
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
    }
}
