using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class LedgeSlotAssistTests
    {
        [Test]
        public void TwoHighLip_WhileFeetAreAboveIt_IsMountable()
        {
            var center = Floor(0f);
            var side = Floor(2f);

            Assert.That(LedgeSlotAssist.IsMountableLedge(2.3f, center, side), Is.True);
        }

        [Test]
        public void MidJumpHighAboveACombatPlatform_IsNotMountable()
        {
            var center = Floor(0f);
            var side = Floor(2f);

            Assert.That(
                LedgeSlotAssist.IsMountableLedge(4.5f, center, side),
                Is.False,
                "Airborne far above a platform must not lateral-teleport onto it.");
        }

        [Test]
        public void ArenaWall_TallerThanAJumpUp_IsNotMountable()
        {
            var center = Floor(0f);
            var side = Floor(4f);

            Assert.That(LedgeSlotAssist.IsMountableLedge(4.2f, center, side), Is.False);
        }

        [Test]
        public void FlatGround_IsNotMountable()
        {
            var ground = Floor(1f);

            Assert.That(LedgeSlotAssist.IsMountableLedge(1.05f, ground, ground), Is.False);
        }

        [Test]
        public void FeetStillBelowTheLip_AreNotMountable()
        {
            Assert.That(
                LedgeSlotAssist.IsMountableLedge(1.5f, Floor(0f), Floor(2f)),
                Is.False);
        }

        [Test]
        public void SteepFace_IsNotAFloor()
        {
            var side = new LedgeSlotAssist.Probe
            {
                Hit = true,
                SurfaceY = 2f,
                NormalY = 0.2f,
            };

            Assert.That(LedgeSlotAssist.IsMountableLedge(2.2f, Floor(0f), side), Is.False);
        }

        [Test]
        public void MoveInput_BeatsAWallJumpPushTheOtherWay()
        {
            var direction = LedgeSlotAssist.ChooseDirection(
                moveX: -1f,
                velocityX: 10f,
                facingSign: 1,
                leftIsLedge: true,
                rightIsLedge: true);

            Assert.That(direction, Is.EqualTo(-1));
        }

        [Test]
        public void AirborneSpeed_ChoosesTheLipWhenTheStickIsNeutral()
        {
            var direction = LedgeSlotAssist.ChooseDirection(
                moveX: 0f,
                velocityX: -3f,
                facingSign: 1,
                leftIsLedge: true,
                rightIsLedge: false);

            Assert.That(direction, Is.EqualTo(-1));
        }

        [Test]
        public void NeutralHopInASlot_ExitsTowardFacing()
        {
            var direction = LedgeSlotAssist.ChooseDirection(
                moveX: 0f,
                velocityX: 0f,
                facingSign: -1,
                leftIsLedge: true,
                rightIsLedge: true);

            Assert.That(direction, Is.EqualTo(-1));
        }

        [Test]
        public void NeutralHopBesideOneLip_DoesNotMagnet()
        {
            var direction = LedgeSlotAssist.ChooseDirection(
                moveX: 0f,
                velocityX: 0f,
                facingSign: -1,
                leftIsLedge: true,
                rightIsLedge: false);

            Assert.That(direction, Is.EqualTo(0));
        }

        private static LedgeSlotAssist.Probe Floor(float surfaceY)
        {
            return new LedgeSlotAssist.Probe
            {
                Hit = true,
                SurfaceY = surfaceY,
                NormalY = 1f,
            };
        }
    }
}
