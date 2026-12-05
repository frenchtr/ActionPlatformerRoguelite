using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake.Tests.EditMode
{
    public class ScreenShakeClassifierTests
    {
        private ScriptablePlayerService playerService;
        private GameObject playerGo;
        private HealthBehaviour playerHealth;
        private FakePlayer player;

        [SetUp]
        public void SetUp()
        {
            this.playerService = ScriptableObject.CreateInstance<ScriptablePlayerService>();
            this.playerGo = new GameObject("Player");
            this.playerHealth = this.playerGo.AddComponent<HealthBehaviour>();
            this.player = this.playerGo.AddComponent<FakePlayer>();
            this.player.Health = this.playerHealth;
            this.playerService.Bind(this.player);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.playerService != null)
            {
                this.playerService.Clear(this.player);
                Object.DestroyImmediate(this.playerService);
            }

            if (this.playerGo != null)
            {
                Object.DestroyImmediate(this.playerGo);
            }
        }

        [Test]
        public void Classify_PlayerHitByBossContact_IsIncomingContactBoss()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.AddComponent<BossMarker>();
                var contact = bossGo.AddComponent<ContactDamageBehaviour>();

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = contact,
                        Target = this.playerHealth,
                        Amount = 5f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Kind, Is.EqualTo(ScreenShakeAttackKind.IncomingContact));
                Assert.That(result.Tier, Is.EqualTo(ScreenShakeEnemyTier.Boss));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void Classify_PlayerHitByBossStrike_IsIncomingStrikeBoss()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.AddComponent<BossMarker>();
                var strike = bossGo.AddComponent<GroundSlamBehaviour>();

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = strike,
                        Target = this.playerHealth,
                        Amount = 20f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Kind, Is.EqualTo(ScreenShakeAttackKind.IncomingStrike));
                Assert.That(result.Tier, Is.EqualTo(ScreenShakeEnemyTier.Boss));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void Classify_PlayerDamagesBoss_IsOutgoingBoss()
        {
            var bossGo = new GameObject("Boss");
            var attackGo = new GameObject("Attack");
            attackGo.transform.SetParent(this.playerGo.transform);
            try
            {
                var bossHealth = bossGo.AddComponent<HealthBehaviour>();
                bossGo.AddComponent<BossMarker>();
                var attack = attackGo.AddComponent<FakePlayerDamageSource>();

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = attack,
                        Target = bossHealth,
                        Amount = 20f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Kind, Is.EqualTo(ScreenShakeAttackKind.OutgoingHit));
                Assert.That(result.Tier, Is.EqualTo(ScreenShakeEnemyTier.Boss));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
                Object.DestroyImmediate(attackGo);
            }
        }

        [Test]
        public void Classify_PlayerDamagesElite_IsOutgoingElite()
        {
            var eliteGo = new GameObject("Elite");
            var attackGo = new GameObject("Attack");
            attackGo.transform.SetParent(this.playerGo.transform);
            try
            {
                var eliteHealth = eliteGo.AddComponent<HealthBehaviour>();
                eliteGo.AddComponent<EliteMarker>();
                var attack = attackGo.AddComponent<FakePlayerDamageSource>();

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = attack,
                        Target = eliteHealth,
                        Amount = 20f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Kind, Is.EqualTo(ScreenShakeAttackKind.OutgoingHit));
                Assert.That(result.Tier, Is.EqualTo(ScreenShakeEnemyTier.Elite));
            }
            finally
            {
                Object.DestroyImmediate(eliteGo);
                Object.DestroyImmediate(attackGo);
            }
        }

        [Test]
        public void Classify_PlayerDamagesNormal_IsOutgoingNormal()
        {
            var enemyGo = new GameObject("Normal");
            var attackGo = new GameObject("Attack");
            attackGo.transform.SetParent(this.playerGo.transform);
            try
            {
                var enemyHealth = enemyGo.AddComponent<HealthBehaviour>();
                var attack = attackGo.AddComponent<FakePlayerDamageSource>();

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = attack,
                        Target = enemyHealth,
                        Amount = 20f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Kind, Is.EqualTo(ScreenShakeAttackKind.OutgoingHit));
                Assert.That(result.Tier, Is.EqualTo(ScreenShakeEnemyTier.Normal));
            }
            finally
            {
                Object.DestroyImmediate(enemyGo);
                Object.DestroyImmediate(attackGo);
            }
        }

        [Test]
        public void Classify_EnemyDamagesEnemy_DoesNotShake()
        {
            var attackerGo = new GameObject("Attacker");
            var victimGo = new GameObject("Victim");
            try
            {
                attackerGo.AddComponent<EliteMarker>();
                var contact = attackerGo.AddComponent<ContactDamageBehaviour>();
                var victimHealth = victimGo.AddComponent<HealthBehaviour>();
                victimGo.AddComponent<EliteMarker>();

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = contact,
                        Target = victimHealth,
                        Amount = 10f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(attackerGo);
                Object.DestroyImmediate(victimGo);
            }
        }

        [Test]
        public void Classify_PlayerHitWithNullSource_UsesIncomingGenericNormal()
        {
            var result = ScreenShakeClassifier.Classify(
                new DamagedSignal
                {
                    Source = null,
                    Target = this.playerHealth,
                    Amount = 10f,
                },
                this.playerService);

            Assert.That(result.ShouldShake, Is.True);
            Assert.That(result.Kind, Is.EqualTo(ScreenShakeAttackKind.IncomingGeneric));
            Assert.That(result.Tier, Is.EqualTo(ScreenShakeEnemyTier.Normal));
            Assert.That(result.Amount, Is.EqualTo(10f));
        }

        [Test]
        public void Classify_TimedBlockImpact_UsesPreMitigationAmountAndBossTier()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.AddComponent<BossMarker>();
                var contact = bossGo.AddComponent<ContactDamageBehaviour>();

                var result = ScreenShakeClassifier.Classify(
                    new CombatImpactSignal
                    {
                        Kind = CombatImpactKind.TimedBlock,
                        Source = contact,
                        Target = this.playerHealth,
                        Amount = 22f,
                    },
                    this.playerService,
                    parryReferenceAmount: 20f);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Kind, Is.EqualTo(ScreenShakeAttackKind.TimedBlock));
                Assert.That(result.Tier, Is.EqualTo(ScreenShakeEnemyTier.Boss));
                Assert.That(result.Amount, Is.EqualTo(22f));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void Classify_AttackDeflected_UsesParryReferenceAmount()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.AddComponent<BossMarker>();
                var strike = bossGo.AddComponent<GroundSlamBehaviour>();

                var result = ScreenShakeClassifier.Classify(
                    new AttackDeflectedSignal
                    {
                        Parrier = this.player,
                        AttackSource = strike,
                        MoveId = default,
                        WorldPosition = Vector3.zero,
                    },
                    parryReferenceAmount: 20f);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Kind, Is.EqualTo(ScreenShakeAttackKind.ParryDeflect));
                Assert.That(result.Tier, Is.EqualTo(ScreenShakeEnemyTier.Boss));
                Assert.That(result.Amount, Is.EqualTo(20f));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        private sealed class FakePlayer : MonoBehaviour, IPlayer
        {
            public Transform Root => this.transform;

            public HealthBehaviour Health { get; set; }

            public OfferingHostBehaviour OfferingHost => null;

            public GoldWalletBehaviour GoldWallet => null;
        }

        private sealed class FakePlayerDamageSource : MonoBehaviour, IDamageSource
        {
        }
    }
}
