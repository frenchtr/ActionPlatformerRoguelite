using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Players
{
    public class ParryModuleDeflectTests
    {
        private GameObject playerGo;
        private GameObject enemyGo;
        private ParryModule parry;
        private WeaponModule weapon;
        private FakeParryableAttack fakeAttack;

        [SetUp]
        public void SetUp()
        {
            this.playerGo = new GameObject("ParryPlayer");
            this.playerGo.SetActive(false);
            this.parry = this.playerGo.AddComponent<ParryModule>();
            this.weapon = this.playerGo.AddComponent<WeaponModule>();
            WeaponCast.Populate(this.playerGo);
            this.playerGo.SetActive(true);

            this.enemyGo = new GameObject("ParryEnemy");
            this.fakeAttack = this.enemyGo.AddComponent<FakeParryableAttack>();
            this.fakeAttack.WorldPosition = new Vector3(1.5f, 0f, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.playerGo != null)
            {
                Object.DestroyImmediate(this.playerGo);
            }

            if (this.enemyGo != null)
            {
                Object.DestroyImmediate(this.enemyGo);
            }
        }

        [Test]
        public void AttackInWindow_Deflects_SuppressesSwing()
        {
            this.fakeAttack.WindowOpen = true;
            AttackDeflectedSignal? raised = null;
            this.parry.Deflected += signal => raised = signal;

            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            };

            Assert.That(this.parry.TryParryCandidates(context, new List<IParryableAttack> { this.fakeAttack }), Is.True);
            Assert.That(this.parry.DidDeflectThisFrame, Is.True);
            Assert.That(context.SuppressAttack, Is.True);
            Assert.That(context.Command.AttackDown, Is.False);
            Assert.That(this.fakeAttack.DeflectCount, Is.EqualTo(1));
            Assert.That(raised.HasValue, Is.True);

            // WeaponModule must not begin a swing when SuppressAttack is set.
            this.weapon.BeforeUpdate(context);
            Assert.That(this.weapon.IsAttacking, Is.False);
        }

        [Test]
        public void AttackOutsideWindow_DoesNotDeflect_AllowsSwing()
        {
            this.fakeAttack.WindowOpen = false;

            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            };

            Assert.That(this.parry.TryParryCandidates(context, new List<IParryableAttack> { this.fakeAttack }), Is.False);
            Assert.That(this.parry.DidDeflectThisFrame, Is.False);
            Assert.That(context.SuppressAttack, Is.False);
            Assert.That(context.Command.AttackDown, Is.True);
            Assert.That(this.fakeAttack.DeflectCount, Is.EqualTo(0));

            this.weapon.BeforeUpdate(context);
            Assert.That(this.weapon.IsAttacking, Is.True);
        }

        [Test]
        public void Parry_DuringRecovery_ClearsTheCastTheSameFrame()
        {
            this.playerGo.GetComponentInChildren<TimedRecovery>(true).SetDuration(0.90f);
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.2f,
            });
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));

            this.fakeAttack.WindowOpen = true;
            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            };

            Assert.That(this.parry.TryParryCandidates(context, new List<IParryableAttack> { this.fakeAttack }), Is.True);
            this.weapon.BeforeUpdate(context);

            Assert.That(context.CancelWeaponCast, Is.EqualTo(WeaponCastCancel.All));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                FacingSign = 1,
                DeltaTime = 0.016f,
            });
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });
            Assert.That(this.weapon.IsAttacking, Is.True);
        }

        [Test]
        public void Parry_ClearsABufferedPress_SoTheRiposteStaysASecondPress()
        {
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.2f,
            });
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));

            this.fakeAttack.WindowOpen = true;
            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            };
            Assert.That(this.parry.TryParryCandidates(context, new List<IParryableAttack> { this.fakeAttack }), Is.True);
            this.weapon.BeforeUpdate(context);
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                FacingSign = 1,
                DeltaTime = 0.016f,
            });

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void ParryAttempt_PrefersFacingTarget()
        {
            var behind = this.enemyGo.AddComponent<FakeParryableAttack>();
            behind.WindowOpen = true;
            behind.WorldPosition = new Vector3(-1f, 0f, 0f);

            this.fakeAttack.WindowOpen = true;
            this.fakeAttack.WorldPosition = new Vector3(1f, 0f, 0f);

            var ok = ParryAttempt.TryDeflectNearest(
                Vector3.zero,
                facingSign: 1,
                maxRange: 3f,
                candidates: new List<IParryableAttack> { behind, this.fakeAttack },
                parrier: this.parry,
                out var deflected);

            Assert.That(ok, Is.True);
            Assert.That(deflected, Is.SameAs(this.fakeAttack));
            Assert.That(this.fakeAttack.DeflectCount, Is.EqualTo(1));
            Assert.That(behind.DeflectCount, Is.EqualTo(0));
        }

        private sealed class FakeParryableAttack : MonoBehaviour, IParryableAttack
        {
            public bool WindowOpen;

            public int DeflectCount { get; private set; }

            public bool IsInPreImpactDefenseWindow => this.WindowOpen;

            public float RemainingPreImpactDefenseWindow => this.WindowOpen ? 0.1f : 0f;

            public bool IsParryWindowOpen => this.WindowOpen;

            public Vector3 WorldPosition { get; set; }

            public CombatMoveId MoveId => CombatMoveId.MeleeSlash;

            public bool TryDeflect(Component parrier)
            {
                if (!this.WindowOpen)
                {
                    return false;
                }

                this.WindowOpen = false;
                this.DeflectCount++;
                return true;
            }
        }
    }
}
