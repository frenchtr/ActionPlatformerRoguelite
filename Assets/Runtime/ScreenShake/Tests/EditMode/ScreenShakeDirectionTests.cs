using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake.Tests.EditMode
{
    public class ScreenShakeDirectionTests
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
        public void Travel_HitFromTheLeft_ShakesRight()
        {
            Assert.That(
                ScreenShakeDirection.TryTravelDirection(new Vector3(-4f, 0f, 2f), Vector3.zero, out var direction),
                Is.True);
            Assert.That(direction, Is.EqualTo(Vector3.right));
        }

        [Test]
        public void Travel_HitFromTheRight_ShakesLeft()
        {
            Assert.That(
                ScreenShakeDirection.TryTravelDirection(new Vector3(4f, 0.2f, -3f), Vector3.zero, out var direction),
                Is.True);
            Assert.That(direction, Is.EqualTo(Vector3.left));
        }

        [Test]
        public void Travel_HitFromAbove_ShakesDown()
        {
            Assert.That(
                ScreenShakeDirection.TryTravelDirection(new Vector3(0.2f, 5f, 1f), Vector3.zero, out var direction),
                Is.True);
            Assert.That(direction, Is.EqualTo(Vector3.down));
        }

        [Test]
        public void Travel_HitFromBelow_ShakesUp()
        {
            Assert.That(
                ScreenShakeDirection.TryTravelDirection(new Vector3(0f, -3f, 0f), Vector3.zero, out var direction),
                Is.True);
            Assert.That(direction, Is.EqualTo(Vector3.up));
        }

        [Test]
        public void Travel_OverlappingBodies_KeepsNoDirection()
        {
            Assert.That(
                ScreenShakeDirection.TryTravelDirection(
                    Vector3.zero,
                    new Vector3(0.01f, 0.01f, 8f),
                    out var direction),
                Is.False);
            Assert.That(direction, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void DashFromTheLeft_ShakesRight()
        {
            var enemyGo = new GameObject("Enemy");
            try
            {
                enemyGo.transform.position = new Vector3(3f, 0f, 0f);
                var enemyHealth = enemyGo.AddComponent<HealthBehaviour>();
                var dash = this.playerGo.AddComponent<DashContactDamageModule>();

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = dash,
                        Target = enemyHealth,
                        Amount = 12f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.right));
            }
            finally
            {
                Object.DestroyImmediate(enemyGo);
            }
        }

        [Test]
        public void SwingFromTheRight_ShakesLeft()
        {
            var enemyGo = new GameObject("Enemy");
            try
            {
                this.playerGo.transform.position = new Vector3(3f, 0f, 0f);
                var enemyHealth = enemyGo.AddComponent<HealthBehaviour>();
                var attack = this.playerGo.AddComponent<AttackModule>();

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = attack,
                        Target = enemyHealth,
                        Amount = 20f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.left));
            }
            finally
            {
                Object.DestroyImmediate(enemyGo);
            }
        }

        [Test]
        public void ChargeThatHasPassedThePlayer_StillShakesWithItsFacing()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.transform.position = new Vector3(-3f, 0f, 0f);
                bossGo.AddComponent<BossMarker>();
                var charge = bossGo.AddComponent<FacingVerb>();
                charge.Move = CombatMoveId.ChargeAttack;
                charge.Facing = -1;

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = charge,
                        Target = this.playerHealth,
                        Amount = 18f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.left));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void SlashFromTheRight_ShakesLeft()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.transform.position = new Vector3(4f, 0f, 0f);
                bossGo.AddComponent<BossMarker>();
                var slash = bossGo.AddComponent<FacingVerb>();
                slash.Move = CombatMoveId.MeleeSlash;
                slash.Facing = -1;

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = slash,
                        Target = this.playerHealth,
                        Amount = 15f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.left));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void BeamFromTheLeft_ShakesRight()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.transform.position = new Vector3(-6f, 0.2f, 0f);
                bossGo.AddComponent<BossMarker>();
                var beam = bossGo.AddComponent<FacingVerb>();
                beam.Move = CombatMoveId.BeamAttack;
                beam.Facing = 1;

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = beam,
                        Target = this.playerHealth,
                        Amount = 16f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.right));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void LeapBesideThePlayer_StillShakesDown()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.transform.position = new Vector3(2f, 0f, 0f);
                bossGo.AddComponent<BossMarker>();
                var leap = bossGo.AddComponent<FacingVerb>();
                leap.Move = CombatMoveId.LeapSlam;

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = leap,
                        Target = this.playerHealth,
                        Amount = 22f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.down));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void ChargeFromTheLeft_ShakesRight()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.transform.position = new Vector3(-4f, 0f, 0f);
                bossGo.AddComponent<BossMarker>();
                var charge = bossGo.AddComponent<DirectionalAttack>();
                charge.MoveId = CombatMoveId.ChargeAttack;

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = charge,
                        Target = this.playerHealth,
                        Amount = 20f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.right));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void LeapFromAbove_ShakesDown()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.transform.position = new Vector3(0.1f, 4f, 0f);
                bossGo.AddComponent<BossMarker>();
                var leap = bossGo.AddComponent<DirectionalAttack>();
                leap.MoveId = CombatMoveId.LeapSlam;

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = leap,
                        Target = this.playerHealth,
                        Amount = 24f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.down));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void GroundSlam_KeepsNoDirection()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.transform.position = new Vector3(0f, 3f, 0f);
                bossGo.AddComponent<BossMarker>();
                var slam = bossGo.AddComponent<GroundSlamBehaviour>();

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = slam,
                        Target = this.playerHealth,
                        Amount = 30f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.zero));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void Contact_KeepsNoDirection()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.transform.position = new Vector3(-2f, 0f, 0f);
                bossGo.AddComponent<BossMarker>();
                var contact = bossGo.AddComponent<ContactDamageBehaviour>();

                var result = ScreenShakeClassifier.Classify(
                    new DamagedSignal
                    {
                        Source = contact,
                        Target = this.playerHealth,
                        Amount = 8f,
                    },
                    this.playerService);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.zero));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void TimedBlockOfALeap_ShakesDown()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.transform.position = new Vector3(0f, 4f, 0f);
                bossGo.AddComponent<BossMarker>();
                var leap = bossGo.AddComponent<DirectionalAttack>();
                leap.MoveId = CombatMoveId.LeapSlam;

                var result = ScreenShakeClassifier.Classify(
                    new CombatImpactSignal
                    {
                        Kind = CombatImpactKind.TimedBlock,
                        Source = leap,
                        Target = this.playerHealth,
                        Amount = 18f,
                    },
                    this.playerService,
                    parryReferenceAmount: 20f);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.down));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [Test]
        public void DeflectedChargeFromTheLeft_ShakesRight()
        {
            var bossGo = new GameObject("Boss");
            try
            {
                bossGo.transform.position = new Vector3(-3f, 0f, 0f);
                bossGo.AddComponent<BossMarker>();
                var charge = bossGo.AddComponent<DirectionalAttack>();
                charge.MoveId = CombatMoveId.ChargeAttack;

                var result = ScreenShakeClassifier.Classify(
                    new AttackDeflectedSignal
                    {
                        Parrier = this.player,
                        AttackSource = charge,
                        MoveId = CombatMoveId.ChargeAttack,
                    },
                    parryReferenceAmount: 20f);

                Assert.That(result.ShouldShake, Is.True);
                Assert.That(result.Direction, Is.EqualTo(Vector3.right));
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
            }
        }

        [TestCase(CombatMoveId.MeleeSlash, true)]
        [TestCase(CombatMoveId.ChargeAttack, true)]
        [TestCase(CombatMoveId.BeamAttack, true)]
        [TestCase(CombatMoveId.LeapSlam, true)]
        [TestCase(CombatMoveId.GroundSlam, false)]
        [TestCase(CombatMoveId.SlamBarrage, false)]
        [TestCase(CombatMoveId.Warp, false)]
        [TestCase(CombatMoveId.None, false)]
        public void DirectionalMoves_AreTravelBlowsOnly(CombatMoveId moveId, bool directional)
        {
            Assert.That(ScreenShakeDirection.IsDirectionalMove(moveId), Is.EqualTo(directional));
        }

        private sealed class FakePlayer : MonoBehaviour, IPlayer
        {
            public Transform Root => this.transform;

            public HealthBehaviour Health { get; set; }

            public OfferingHostBehaviour OfferingHost => null;

            public GoldWalletBehaviour GoldWallet => null;
        }

        private sealed class FacingVerb : AICombatBehaviourBase
        {
            public CombatMoveId Move = CombatMoveId.ChargeAttack;

            public int Facing = 1;

            protected override CombatMoveId MoveId => this.Move;

            public override int StrikeFacingSign => this.Facing >= 0 ? 1 : -1;

            public override bool Begin() => false;
        }

        private sealed class DirectionalAttack : MonoBehaviour, IDamageSource, IParryableAttack
        {
            public bool IsParryWindowOpen => false;

            public Vector3 WorldPosition => this.transform.position;

            public CombatMoveId MoveId { get; set; }

            public bool IsInPreImpactDefenseWindow => false;

            public float RemainingPreImpactDefenseWindow => 0f;

            public bool TryDeflect(Component parrier) => false;
        }
    }
}
