using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Playtest;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Playtest
{
    public sealed class RoutePolicyTests
    {
        [Test]
        public void HazardOverlap_DashesAndJumps()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = Vector3.zero,
                FacingSign = 1,
                Grounded = true,
                DashReady = true,
            };
            snapshot.Hazards.Add(new BotHazard
            {
                Center = new Vector3(0f, 0.9f, 0f),
                Size = new Vector3(4f, 3f, 3f),
                ParryWindowOpen = true,
            });

            var command = RoutePolicy.Decide(snapshot);

            Assert.That(command.DashDown, Is.True);
            Assert.That(command.JumpDown, Is.True);
            Assert.That(command.BlockHeld, Is.True);
            Assert.That(command.MoveX, Is.Not.EqualTo(0f));
        }

        [Test]
        public void ClearPathEast_MovesPositive()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = Vector3.zero,
                FacingSign = 1,
                Grounded = true,
                HasEastTarget = true,
                EastTarget = new Vector3(10f, 0f, 0f),
                DashReady = true,
            };

            var command = RoutePolicy.Decide(snapshot);

            Assert.That(command.MoveX, Is.GreaterThan(0f));
            Assert.That(command.AttackDown, Is.False);
            Assert.That(command.InteractDown, Is.False);
        }

        [Test]
        public void EnemyInReach_Attacks()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = Vector3.zero,
                FacingSign = 1,
                Grounded = true,
                AbilityReady = true,
                HasEastTarget = true,
                EastTarget = new Vector3(12f, 0f, 0f),
            };
            snapshot.EnemyPositions.Add(new Vector3(1.2f, 0f, 0f));

            var command = RoutePolicy.Decide(snapshot);

            Assert.That(command.AttackDown, Is.True);
            Assert.That(command.AbilityDown, Is.True);
            Assert.That(command.MoveX, Is.GreaterThan(0f));
        }

        [Test]
        public void EnemyDirectlyBelow_WalksOffTheNearLedgeWithoutJumping()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = Vector3.zero,
                FacingSign = 1,
                Grounded = true,
                FloorAheadMissing = true,
                SecondsWithoutProgress = 4f,
                DashReady = true,
                DropEast = 3f,
                DropWest = 1.2f,
                HasEastTarget = true,
                EastTarget = new Vector3(10f, 0f, 0f),
            };
            snapshot.EnemyPositions.Add(new Vector3(0.15f, -3f, 0f));

            var command = RoutePolicy.Decide(snapshot);

            Assert.That(command.MoveX, Is.LessThan(0f));
            Assert.That(command.JumpDown, Is.False);
            Assert.That(command.DashDown, Is.False);
            Assert.That(command.AttackDown, Is.False);
        }

        [Test]
        public void EnemyOnLedgeAbove_WalksToTheStairsInsteadOfStandingUnderIt()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = Vector3.zero,
                FacingSign = 1,
                Grounded = true,
                HeadroomBlocked = true,
                HasEastTarget = true,
                EastTarget = new Vector3(14f, 0f, 0f),
            };
            snapshot.EnemyPositions.Add(new Vector3(0.2f, 3f, 0f));

            var command = RoutePolicy.Decide(snapshot);

            Assert.That(command.MoveX, Is.GreaterThan(0f));
            Assert.That(command.AttackDown, Is.False);
            Assert.That(command.JumpDown, Is.False);
            Assert.That(command.DashDown, Is.False);
        }

        [Test]
        public void StepAhead_JumpsEvenWhenAWallFaceIsClose()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = Vector3.zero,
                FacingSign = 1,
                Grounded = true,
                StepAhead = true,
                WallAhead = true,
                HasEastTarget = true,
                EastTarget = new Vector3(12f, 0f, 0f),
            };

            var command = RoutePolicy.Decide(snapshot);

            Assert.That(command.MoveX, Is.GreaterThan(0f));
            Assert.That(command.JumpDown, Is.True);
            Assert.That(command.DashDown, Is.False);
        }

        [Test]
        public void OpenDoorwaySeam_KeepsWalkingEast()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = Vector3.zero,
                FacingSign = 1,
                Grounded = true,
                HasEastTarget = true,
                EastTarget = new Vector3(0.1f, 0f, 0f),
            };

            var command = RoutePolicy.Decide(snapshot);

            Assert.That(command.MoveX, Is.GreaterThan(0f));
            Assert.That(command.JumpDown, Is.False);
            Assert.That(command.DashDown, Is.False);
        }

        [Test]
        public void JustPastDoorwaySeam_DoesNotWalkBack()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = Vector3.zero,
                FacingSign = 1,
                Grounded = true,
                HasEastTarget = true,
                EastTarget = new Vector3(-0.3f, 0f, 0f),
            };

            var command = RoutePolicy.Decide(snapshot);

            Assert.That(command.MoveX, Is.GreaterThan(0f));
        }

        [Test]
        public void ClosedDoorLeaf_HoldsInsteadOfDashingIntoIt()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = Vector3.zero,
                FacingSign = 1,
                Grounded = true,
                DashReady = true,
                FloorAheadMissing = true,
                SecondsWithoutProgress = 4f,
                HasEastTarget = true,
                EastTarget = new Vector3(10f, 0f, 0f),
                EastDoorClosed = true,
                EastDoorX = 1.2f,
            };

            var command = RoutePolicy.Decide(snapshot);

            Assert.That(command.MoveX, Is.LessThanOrEqualTo(0f));
            Assert.That(command.JumpDown, Is.False);
            Assert.That(command.DashDown, Is.False);
        }

        [Test]
        public void ClosedDoorStillFar_KeepsWalkingTowardIt()
        {
            var snapshot = new BotSnapshot
            {
                PlayerPosition = Vector3.zero,
                FacingSign = 1,
                Grounded = true,
                HasEastTarget = true,
                EastTarget = new Vector3(12f, 0f, 0f),
                EastDoorClosed = true,
                EastDoorX = 6f,
            };

            var command = RoutePolicy.Decide(snapshot);

            Assert.That(command.MoveX, Is.GreaterThan(0f));
            Assert.That(command.DashDown, Is.False);
        }
    }
}
