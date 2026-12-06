using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Playtest
{
    /// <summary>
    /// Walks east, fights what is in the room, and dodges telegraph boxes.
    /// </summary>
    public static class RoutePolicy
    {
        public const float AttackRange = 2.15f;
        public const float AbilityRange = 2.8f;
        public const float StuckSeconds = 1.5f;
        public const float DoorWaitDistance = 1.5f;
        public const float DoorHoldDistance = 2f;
        public const float DoorBackoffDistance = 1.1f;
        public const float ReachableHeight = 1.25f;

        private static readonly Vector3 BodyHalfExtents = new(0.4f, 0.9f, 0.7f);
        private const float BodyCenterHeight = 0.9f;

        public static CharacterCommand Decide(BotSnapshot snapshot)
        {
            var command = new CharacterCommand();
            if (snapshot == null)
            {
                return command;
            }

            if (TryDodge(snapshot, ref command))
            {
                return Finish(command, snapshot);
            }

            if (TryFight(snapshot, ref command))
            {
                return Finish(command, snapshot);
            }

            if (TryDescend(snapshot, ref command))
            {
                return Finish(command, snapshot);
            }

            if (snapshot.ShopInRange || snapshot.RestInRange)
            {
                command.InteractDown = true;
                return Finish(command, snapshot);
            }

            Navigate(snapshot, ref command);
            return Finish(command, snapshot);
        }

        private static bool TryDodge(BotSnapshot snapshot, ref CharacterCommand command)
        {
            var found = false;
            var parry = false;
            var away = 0f;
            var bestGap = float.MaxValue;
            var bodyCenter = snapshot.PlayerPosition + (Vector3.up * BodyCenterHeight);

            for (var i = 0; i < snapshot.Hazards.Count; i++)
            {
                var hazard = snapshot.Hazards[i];
                if (!Overlaps(bodyCenter, BodyHalfExtents, hazard.Center, hazard.Size))
                {
                    continue;
                }

                found = true;
                parry |= hazard.ParryWindowOpen;
                var gap = Mathf.Abs(bodyCenter.x - hazard.Center.x);
                if (gap < bestGap)
                {
                    bestGap = gap;
                    away = bodyCenter.x - hazard.Center.x;
                }
            }

            if (!found)
            {
                return false;
            }

            command.MoveX = Mathf.Abs(away) < 0.05f ? -Mathf.Sign(snapshot.FacingSign) : Mathf.Sign(away);
            if (command.MoveX == 0f)
            {
                command.MoveX = -1f;
            }

            command.DashDown = true;
            if (snapshot.Grounded)
            {
                command.JumpDown = true;
            }

            if (parry)
            {
                command.BlockDown = true;
                command.BlockHeld = true;
            }

            return true;
        }

        private static bool TryFight(BotSnapshot snapshot, ref CharacterCommand command)
        {
            if (!TryNearestEnemy(snapshot, out var enemy, out var distance, out var moveX))
            {
                return false;
            }

            command.MoveX = distance <= 0.35f ? 0f : moveX;
            if (snapshot.FloorAheadMissing && snapshot.Grounded)
            {
                command.JumpDown = true;
            }

            if (distance <= AttackRange)
            {
                command.AttackDown = true;
                if (snapshot.AbilityReady && distance <= AbilityRange)
                {
                    command.AbilityDown = true;
                    command.AbilityHeld = true;
                }
            }
            else if (snapshot.SecondsWithoutProgress >= StuckSeconds)
            {
                command.JumpDown = true;
                command.DashDown = snapshot.DashReady;
            }

            return true;
        }

        private static bool TryDescend(BotSnapshot snapshot, ref CharacterCommand command)
        {
            if (!TryEnemyBelow(snapshot, out var dx))
            {
                return false;
            }

            command.MoveX = DescendDirection(snapshot, dx);
            return true;
        }

        private static float DescendDirection(BotSnapshot snapshot, float enemyOffsetX)
        {
            var east = snapshot.DropEast;
            var west = snapshot.DropWest;
            if (enemyOffsetX > 1f && east >= 0f)
            {
                return 1f;
            }

            if (enemyOffsetX < -1f && west >= 0f)
            {
                return -1f;
            }

            if (east < 0f)
            {
                return west < 0f ? 1f : -1f;
            }

            if (west < 0f || east <= west)
            {
                return 1f;
            }

            return -1f;
        }

        private static void Navigate(BotSnapshot snapshot, ref CharacterCommand command)
        {
            var deltaX = snapshot.HasEastTarget
                ? snapshot.EastTarget.x - snapshot.PlayerPosition.x
                : 1f;
            var doorAhead = DoorLeafAhead(snapshot);
            var waitingAtLockedDoor = snapshot.EastDoorLocked && Mathf.Abs(deltaX) <= DoorWaitDistance;
            if (doorAhead && snapshot.EastDoorX - snapshot.PlayerPosition.x < DoorBackoffDistance)
            {
                command.MoveX = -1f;
            }
            else if (doorAhead || waitingAtLockedDoor)
            {
                command.MoveX = 0f;
            }
            else
            {
                // The coupler sits in the doorway. Crossing it is the goal, so being on
                // the seam or just past it still means walk east, not stand there.
                command.MoveX = deltaX < 1.5f ? 1f : Mathf.Sign(deltaX);
            }

            var walkingOffLedge = (command.MoveX > 0f && snapshot.DropEast >= 0f && snapshot.DropEast <= 1.6f)
                || (command.MoveX < 0f && snapshot.DropWest >= 0f && snapshot.DropWest <= 1.6f);
            if (!walkingOffLedge
                && !snapshot.HeadroomBlocked
                && snapshot.Grounded
                && command.MoveX != 0f
                && (snapshot.StepAhead || snapshot.FloorAheadMissing))
            {
                command.JumpDown = true;
            }

            if (walkingOffLedge || doorAhead || snapshot.WallAhead || snapshot.HeadroomBlocked)
            {
                return;
            }

            if (!waitingAtLockedDoor
                && snapshot.SecondsWithoutProgress >= StuckSeconds
                && command.MoveX != 0f)
            {
                command.JumpDown = true;
                command.DashDown = snapshot.DashReady;
            }
        }

        private static bool DoorLeafAhead(BotSnapshot snapshot)
        {
            if (!snapshot.EastDoorClosed)
            {
                return false;
            }

            var ahead = snapshot.EastDoorX - snapshot.PlayerPosition.x;
            return ahead <= DoorHoldDistance && ahead > -0.75f;
        }

        private static bool TryNearestEnemy(
            BotSnapshot snapshot,
            out Vector3 enemy,
            out float distance,
            out float moveX)
        {
            enemy = default;
            distance = float.MaxValue;
            moveX = 1f;
            var found = false;
            for (var i = 0; i < snapshot.EnemyPositions.Count; i++)
            {
                var candidate = snapshot.EnemyPositions[i];
                if (Mathf.Abs(candidate.y - snapshot.PlayerPosition.y) > ReachableHeight)
                {
                    continue;
                }

                var offset = candidate - snapshot.PlayerPosition;
                offset.z = 0f;
                var candidateDistance = offset.magnitude;
                if (candidateDistance >= distance)
                {
                    continue;
                }

                found = true;
                distance = candidateDistance;
                enemy = candidate;
                moveX = Mathf.Abs(offset.x) < 0.05f ? Mathf.Sign(snapshot.FacingSign) : Mathf.Sign(offset.x);
                if (moveX == 0f)
                {
                    moveX = 1f;
                }
            }

            return found;
        }

        private static bool TryEnemyBelow(BotSnapshot snapshot, out float enemyOffsetX)
        {
            enemyOffsetX = 0f;
            var best = float.MaxValue;
            var found = false;
            for (var i = 0; i < snapshot.EnemyPositions.Count; i++)
            {
                var candidate = snapshot.EnemyPositions[i];
                var dy = candidate.y - snapshot.PlayerPosition.y;
                if (dy >= -ReachableHeight)
                {
                    continue;
                }

                var dx = candidate.x - snapshot.PlayerPosition.x;
                var horizontal = Mathf.Abs(dx);
                if (horizontal >= best)
                {
                    continue;
                }

                best = horizontal;
                enemyOffsetX = dx;
                found = true;
            }

            return found;
        }

        private static bool Overlaps(Vector3 bodyCenter, Vector3 bodyHalf, Vector3 hazardCenter, Vector3 hazardSize)
        {
            var hazardHalf = hazardSize * 0.5f;
            return Mathf.Abs(bodyCenter.x - hazardCenter.x) <= bodyHalf.x + hazardHalf.x
                && Mathf.Abs(bodyCenter.y - hazardCenter.y) <= bodyHalf.y + hazardHalf.y
                && Mathf.Abs(bodyCenter.z - hazardCenter.z) <= bodyHalf.z + hazardHalf.z;
        }

        private static CharacterCommand Finish(CharacterCommand command, BotSnapshot snapshot)
        {
            command.JumpHeld = command.JumpDown || !snapshot.Grounded;
            return command;
        }
    }
}
