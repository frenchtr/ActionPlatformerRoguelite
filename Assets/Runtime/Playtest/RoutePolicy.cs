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

        /// <summary>
        /// A full jump peaks about 2.4 above the floor. Same-floor enemies stay
        /// fight targets through that hop; a taller gap is a different floor.
        /// </summary>
        public const float AirborneReachableHeight = 3.75f;

        /// <summary>
        /// Jump once the edge is this close, so a running hop can still reach the next lip.
        /// </summary>
        public const float GapJumpApproach = 2.2f;

        private static readonly Vector3 BodyHalfExtents = new(0.4f, 0.9f, 0.7f);
        private const float BodyCenterHeight = 0.9f;

        public static BotDecision Decide(BotSnapshot snapshot)
        {
            var command = new CharacterCommand();
            if (snapshot == null)
            {
                return new BotDecision(BotDecisionKind.None, "no snapshot", command);
            }

            if (TryDodge(snapshot, ref command, out var reason))
            {
                return Finish(BotDecisionKind.Dodge, reason, command, snapshot);
            }

            if (TryFight(snapshot, ref command, out reason))
            {
                return Finish(BotDecisionKind.Fight, reason, command, snapshot);
            }

            if (TryDescend(snapshot, ref command, out reason))
            {
                return Finish(BotDecisionKind.Descend, reason, command, snapshot);
            }

            if (snapshot.ShopInRange || snapshot.RestInRange)
            {
                command.InteractDown = true;
                reason = snapshot.ShopInRange ? "shop counter in range" : "rest site in range";
                return Finish(BotDecisionKind.Interact, reason, command, snapshot);
            }

            reason = Navigate(snapshot, ref command);
            return Finish(BotDecisionKind.Navigate, reason, command, snapshot);
        }

        private static bool TryDodge(BotSnapshot snapshot, ref CharacterCommand command, out string reason)
        {
            reason = string.Empty;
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

            command.AdvanceDown = true;
            if (snapshot.Grounded)
            {
                command.JumpDown = true;
            }

            if (parry)
            {
                command.BlockDown = true;
                command.BlockHeld = true;
            }

            reason = DodgeReason(command, parry);
            return true;
        }

        private static string DodgeReason(CharacterCommand command, bool parry)
        {
            var step = command.MoveX < 0f ? "step west" : "step east";
            var buttons = command.JumpDown ? "dash and jump" : "dash";
            if (parry)
            {
                return "overlapping telegraph, parry open, " + step + ", " + buttons;
            }

            return "overlapping telegraph, " + step + ", " + buttons;
        }

        private static bool TryFight(BotSnapshot snapshot, ref CharacterCommand command, out string reason)
        {
            reason = string.Empty;
            if (!TryNearestEnemy(snapshot, out _, out var distance, out var moveX))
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
                command.AdvanceDown = snapshot.DashReady;
            }

            reason = FightReason(snapshot, distance, command);
            return true;
        }

        private static string FightReason(BotSnapshot snapshot, float distance, CharacterCommand command)
        {
            if (distance <= AttackRange)
            {
                var gap = command.JumpDown ? ", jump the gap" : string.Empty;
                if (command.AbilityDown)
                {
                    return "enemy in attack range and ability ready" + gap;
                }

                return "enemy in attack range" + gap;
            }

            if (snapshot.SecondsWithoutProgress >= StuckSeconds)
            {
                return command.AdvanceDown ? "no progress so jump and dash" : "no progress so jump";
            }

            if (command.JumpDown)
            {
                return "closing on an enemy, jump the gap";
            }

            return "closing on an enemy";
        }

        private static bool TryDescend(BotSnapshot snapshot, ref CharacterCommand command, out string reason)
        {
            reason = string.Empty;
            // A jump lifts same-floor enemies past ReachableHeight. That is not a ledge.
            if (!snapshot.Grounded || !TryEnemyBelow(snapshot, out var dx))
            {
                return false;
            }

            var direction = DescendDirection(snapshot, dx);
            // The next block is across that gap. Stepping off puts the body back in the pit.
            if (KeepsTheHighRoad(snapshot, direction))
            {
                return false;
            }

            command.MoveX = direction;
            reason = command.MoveX < 0f
                ? "enemy below, drop west off the near ledge"
                : "enemy below, drop east off the near ledge";
            return true;
        }

        private static bool KeepsTheHighRoad(BotSnapshot snapshot, float descendDirection)
        {
            var exit = ExitSign(snapshot);
            var exitLanding = exit > 0f ? snapshot.LandingEast : snapshot.LandingWest;
            if (exitLanding >= 0f)
            {
                return true;
            }

            if (descendDirection == 0f || Mathf.Sign(descendDirection) == exit)
            {
                return false;
            }

            var ahead = exit > 0f ? snapshot.DropEast : snapshot.DropWest;
            return ahead < 0f;
        }

        private static float ExitSign(BotSnapshot snapshot)
        {
            if (snapshot.HasEastTarget && snapshot.EastTarget.x < snapshot.PlayerPosition.x - 0.5f)
            {
                return -1f;
            }

            return 1f;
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

        private static string Navigate(BotSnapshot snapshot, ref CharacterCommand command)
        {
            var deltaX = snapshot.HasEastTarget
                ? snapshot.EastTarget.x - snapshot.PlayerPosition.x
                : 1f;
            var doorAhead = DoorLeafAhead(snapshot);
            var waitingAtLockedDoor = snapshot.EastDoorLocked && Mathf.Abs(deltaX) <= DoorWaitDistance;
            string reason;
            if (doorAhead && snapshot.EastDoorX - snapshot.PlayerPosition.x < DoorBackoffDistance)
            {
                command.MoveX = -1f;
                reason = "too close to a closed door, back off";
            }
            else if (doorAhead)
            {
                command.MoveX = 0f;
                reason = "closed door leaf ahead, hold";
            }
            else if (waitingAtLockedDoor)
            {
                command.MoveX = 0f;
                reason = "locked door in range, wait";
            }
            else
            {
                // The coupler sits in the doorway. Crossing it is the goal, so being on
                // the seam or just past it still means walk east, not stand there.
                command.MoveX = deltaX < 1.5f ? 1f : Mathf.Sign(deltaX);
                reason = command.MoveX < 0f
                    ? "walk west toward the exit"
                    : "walk east toward the exit";
            }

            if (ShouldJumpToLanding(snapshot, command.MoveX))
            {
                command.JumpDown = true;
                return command.MoveX < 0f
                    ? "jump west across to the next lip"
                    : "jump east across to the next lip";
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
                reason += snapshot.StepAhead ? ", jump the step" : ", jump the gap";
            }

            if (walkingOffLedge || doorAhead || snapshot.WallAhead || snapshot.HeadroomBlocked)
            {
                if (walkingOffLedge && !doorAhead)
                {
                    return command.MoveX < 0f
                        ? "walk west off a short ledge"
                        : "walk east off a short ledge";
                }

                return reason;
            }

            if (!waitingAtLockedDoor
                && snapshot.SecondsWithoutProgress >= StuckSeconds
                && command.MoveX != 0f)
            {
                command.JumpDown = true;
                command.AdvanceDown = snapshot.DashReady;
                return command.AdvanceDown ? "no progress so jump and dash" : "no progress so jump";
            }

            return reason;
        }

        private static bool ShouldJumpToLanding(BotSnapshot snapshot, float moveX)
        {
            if (!snapshot.Grounded || Mathf.Abs(moveX) < 0.01f || snapshot.HeadroomBlocked)
            {
                return false;
            }

            var drop = moveX > 0f ? snapshot.DropEast : snapshot.DropWest;
            var landing = moveX > 0f ? snapshot.LandingEast : snapshot.LandingWest;
            return landing >= 0f && drop >= 0f && drop <= GapJumpApproach;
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
                var heightLimit = snapshot.Grounded ? ReachableHeight : AirborneReachableHeight;
                if (Mathf.Abs(candidate.y - snapshot.PlayerPosition.y) > heightLimit)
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

        private static BotDecision Finish(
            BotDecisionKind kind,
            string reason,
            CharacterCommand command,
            BotSnapshot snapshot)
        {
            command.JumpHeld = command.JumpDown || !snapshot.Grounded;
            return new BotDecision(kind, reason, command);
        }
    }
}
