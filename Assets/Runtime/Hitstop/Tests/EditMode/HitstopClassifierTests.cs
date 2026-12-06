using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Hitstop.Tests.EditMode
{
    public class HitstopClassifierTests
    {
        [TestCase(CombatMoveId.ChargeAttack)]
        [TestCase(CombatMoveId.GroundSlam)]
        [TestCase(CombatMoveId.LeapSlam)]
        [TestCase(CombatMoveId.SlamBarrage)]
        [TestCase(CombatMoveId.BeamAttack)]
        public void IsHeavyMove_HeavyVerbs_AreDramatic(CombatMoveId moveId)
        {
            Assert.That(HitstopClassifier.IsHeavyMove(moveId), Is.True);
        }

        [Test]
        public void IsHeavyMove_MeleeSlash_IsNotHeavy()
        {
            Assert.That(HitstopClassifier.IsHeavyMove(CombatMoveId.MeleeSlash), Is.False);
        }

        [Test]
        public void Classify_TimedBlock_IsDramatic()
        {
            var profile = HitstopClassifier.Classify(
                new CombatImpactSignal
                {
                    Kind = CombatImpactKind.TimedBlock,
                    Amount = 20f,
                },
                playerService: null);

            Assert.That(profile, Is.EqualTo(HitstopProfile.Dramatic));
        }

        [Test]
        public void Classify_AttackDeflected_IsDramatic()
        {
            var source = new GameObject("AttackSource");
            try
            {
                var profile = HitstopClassifier.Classify(
                    new AttackDeflectedSignal
                    {
                        AttackSource = source.transform,
                        MoveId = CombatMoveId.MeleeSlash,
                    });

                Assert.That(profile, Is.EqualTo(HitstopProfile.Dramatic));
            }
            finally
            {
                Object.DestroyImmediate(source);
            }
        }

        [Test]
        public void ClassifyIncoming_ContactDamage_IsSubtle()
        {
            var go = new GameObject("Contact");
            try
            {
                var contact = go.AddComponent<ContactDamageBehaviour>();
                Assert.That(
                    HitstopClassifier.ClassifyIncoming(contact),
                    Is.EqualTo(HitstopProfile.Subtle));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
