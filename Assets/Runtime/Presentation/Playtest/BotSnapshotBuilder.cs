using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Domain.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shop;
using UnityEngine;
using PlayerRoot = TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.PlayerCharacter;
using RoomShell = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest
{
    /// <summary>
    /// Fills a <see cref="BotSnapshot"/> from the live scene. The policy does not search the scene itself.
    /// </summary>
    public sealed class BotSnapshotBuilder
    {
        private const float RoomMargin = 2f;
        private const float LooseEnemyRange = 16f;
        private const float ProbeAhead = 1.15f;
        private const float ProbeHeight = 1.2f;
        private const float ProbeDown = 3f;
        private const float DoorLookAhead = 8f;

        public void Build(
            PlayerRoot player,
            CharacterMovementController movement,
            float secondsWithoutProgress,
            BotSnapshot snapshot)
        {
            snapshot.ClearFrame();
            if (player == null)
            {
                return;
            }

            var position = player.transform.position;
            snapshot.PlayerPosition = position;
            snapshot.SecondsWithoutProgress = secondsWithoutProgress;
            snapshot.FacingSign = movement != null ? movement.FacingSign : 1;
            if (movement != null)
            {
                var motor = movement.CaptureMotorSnapshot();
                snapshot.Grounded = motor.IsStableOnGround;
                if (movement.Motor != null)
                {
                    snapshot.PlayerVelocity = movement.Motor.BaseVelocity;
                }
            }

            var dash = player.GetComponent<DashModule>();
            snapshot.DashReady = dash == null || dash.IsReady;
            var caster = player.GetComponent<AbilityCasterModule>();
            var cooldown = caster != null ? caster.AbilityCooldown : null;
            snapshot.AbilityReady = cooldown != null && cooldown.IsReady;

            var room = FindCurrentRoom(position, out var minX, out var maxX);
            if (room != null)
            {
                snapshot.HasRoom = true;
                snapshot.RoomType = room.RoomType;
                var module = room.LevelModule;
                var next = module != null ? module.NextCoupler : null;
                if (next != null)
                {
                    snapshot.HasEastTarget = true;
                    snapshot.EastTarget = new Vector3(next.Position.x, position.y, position.z);
                }

                var exit = room.GetEastGate()?.WestLockable;
                snapshot.EastDoorLocked = exit != null && exit.IsLocked;
            }

            NoteDoorAhead(position, snapshot);
            CollectEnemies(position, snapshot.HasRoom, minX, maxX, snapshot);
            CollectHazards(snapshot);
            snapshot.ShopInRange = AnyShopInRange();
            snapshot.RestInRange = AnyRestReady();
            snapshot.FloorAheadMissing = ProbeFloorMissing(position, snapshot);
            snapshot.WallAhead = ProbeWallAhead(position);
            snapshot.HeadroomBlocked = ProbeHeadroomBlocked(position);
            snapshot.StepAhead = ProbeStepAhead(position);
            snapshot.DropEast = ProbeDropDistance(position, 1f);
            snapshot.DropWest = ProbeDropDistance(position, -1f);
            snapshot.LandingEast = ProbeLandingDistance(position, 1f);
            snapshot.LandingWest = ProbeLandingDistance(position, -1f);
        }

        private static RoomShell FindCurrentRoom(Vector3 position, out float minX, out float maxX)
        {
            minX = 0f;
            maxX = 0f;
            RoomShell best = null;
            var bestDistance = float.MaxValue;
            var rooms = RoomShell.ActiveRooms;
            for (var i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                if (!TryGetSpan(room, out var spanMin, out var spanMax))
                {
                    continue;
                }

                if (position.x < spanMin - 0.5f || position.x > spanMax + 0.5f)
                {
                    continue;
                }

                var mid = (spanMin + spanMax) * 0.5f;
                var distance = Mathf.Abs(position.x - mid);
                if (distance >= bestDistance)
                {
                    continue;
                }

                bestDistance = distance;
                best = room;
                minX = spanMin;
                maxX = spanMax;
            }

            return best;
        }

        private static bool TryGetSpan(RoomShell room, out float minX, out float maxX)
        {
            minX = 0f;
            maxX = 0f;
            var module = room != null ? room.LevelModule : null;
            if (module == null)
            {
                return false;
            }

            var previous = module.PreviousCoupler;
            var next = module.NextCoupler;
            if (previous == null && next == null)
            {
                return false;
            }

            minX = previous != null ? previous.Position.x : next.Position.x - 8f;
            maxX = next != null ? next.Position.x : previous.Position.x + 8f;
            if (maxX < minX)
            {
                (minX, maxX) = (maxX, minX);
            }

            return maxX > minX;
        }

        private static void NoteDoorAhead(Vector3 position, BotSnapshot snapshot)
        {
            var doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var bestAhead = float.MaxValue;
            var doorX = 0f;
            for (var i = 0; i < doors.Length; i++)
            {
                var door = doors[i];
                if (door == null || door.IsOpen)
                {
                    continue;
                }

                var ahead = door.transform.position.x - position.x;
                if (ahead < -0.5f || ahead > DoorLookAhead || ahead >= bestAhead)
                {
                    continue;
                }

                bestAhead = ahead;
                doorX = door.transform.position.x;
            }

            if (bestAhead < float.MaxValue)
            {
                snapshot.EastDoorClosed = true;
                snapshot.EastDoorX = doorX;
            }
        }

        private static void CollectEnemies(
            Vector3 position,
            bool hasRoom,
            float minX,
            float maxX,
            BotSnapshot snapshot)
        {
            var healths = Object.FindObjectsByType<HealthBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < healths.Length; i++)
            {
                var healthBehaviour = healths[i];
                if (healthBehaviour == null || healthBehaviour.Health == null || healthBehaviour.Health.IsDead)
                {
                    continue;
                }

                if (healthBehaviour.Health.Current.Value <= 0f)
                {
                    continue;
                }

                if (healthBehaviour.GetComponentInParent<PlayerRoot>() != null)
                {
                    continue;
                }

                var enemyPosition = healthBehaviour.transform.position;
                var insideRoom = hasRoom
                    && enemyPosition.x >= minX - RoomMargin
                    && enemyPosition.x <= maxX + RoomMargin;
                var nearby = Mathf.Abs(enemyPosition.x - position.x) <= LooseEnemyRange;
                if (hasRoom ? insideRoom : nearby)
                {
                    snapshot.EnemyPositions.Add(enemyPosition);
                }
            }
        }

        private static void CollectHazards(BotSnapshot snapshot)
        {
            var attacks = Object.FindObjectsByType<AICombatBehaviourBase>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (var i = 0; i < attacks.Length; i++)
            {
                var attack = attacks[i];
                if (attack == null)
                {
                    continue;
                }

                var zones = attack.ActiveDamageZoneCount;
                for (var zone = 0; zone < zones; zone++)
                {
                    if (!attack.TryCopyActiveDamageZone(zone, out var center, out var size))
                    {
                        continue;
                    }

                    snapshot.Hazards.Add(new BotHazard
                    {
                        Center = center,
                        Size = size,
                        ParryWindowOpen = attack.IsParryWindowOpen,
                    });
                }
            }
        }

        private static bool AnyShopInRange()
        {
            var shops = Object.FindObjectsByType<ShopCounterInteractable>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (var i = 0; i < shops.Length; i++)
            {
                if (shops[i] != null && shops[i].PlayerInRange)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool AnyRestReady()
        {
            var rests = Object.FindObjectsByType<RestHealInteractable>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (var i = 0; i < rests.Length; i++)
            {
                if (rests[i] != null && rests[i].CanAcceptInteract)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ProbeFloorMissing(Vector3 position, BotSnapshot snapshot)
        {
            var direction = 1f;
            if (snapshot.HasEastTarget && snapshot.EastTarget.x < position.x)
            {
                direction = -1f;
            }
            else if (!snapshot.HasEastTarget && snapshot.FacingSign < 0)
            {
                direction = -1f;
            }

            var origin = position + (Vector3.up * ProbeHeight) + (Vector3.right * direction * ProbeAhead);
            return !Physics.Raycast(origin, Vector3.down, ProbeDown, ~0, QueryTriggerInteraction.Ignore);
        }

        private static bool ProbeWallAhead(Vector3 position)
        {
            var origin = position + (Vector3.up * 1f);
            return Physics.Raycast(origin, Vector3.right, 0.8f, ~0, QueryTriggerInteraction.Ignore);
        }

        private static bool ProbeHeadroomBlocked(Vector3 position)
        {
            var origin = position + (Vector3.up * 1.85f);
            return Physics.Raycast(origin, Vector3.up, 1.3f, ~0, QueryTriggerInteraction.Ignore);
        }

        private static bool ProbeStepAhead(Vector3 position)
        {
            var origin = position + new Vector3(0.85f, 3.2f, 0f);
            if (!Physics.Raycast(origin, Vector3.down, out var hit, 3.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            var rise = hit.point.y - position.y;
            return rise >= 0.45f && rise <= 2.25f;
        }

        private static readonly RaycastHit[] floorHits = new RaycastHit[8];

        private static float ProbeDropDistance(Vector3 position, float direction)
        {
            const float step = 0.5f;
            const int samples = 12;
            for (var i = 1; i <= samples; i++)
            {
                var ahead = step * i;
                var origin = position + new Vector3(direction * ahead, 0.35f, 0f);
                if (!TryFloorTop(origin, 8f, out var surfaceY) || position.y - surfaceY >= 0.7f)
                {
                    return ahead;
                }
            }

            return -1f;
        }

        /// <summary>
        /// A block across the gap, close enough to jump to, and not the pit floor.
        /// </summary>
        private static float ProbeLandingDistance(Vector3 position, float direction)
        {
            var drop = ProbeDropDistance(position, direction);
            if (drop < 0f)
            {
                return -1f;
            }

            const float step = 0.5f;
            const float reach = 5.5f;
            for (var ahead = drop + 0.75f; ahead <= reach; ahead += step)
            {
                var origin = position + new Vector3(direction * ahead, 0.55f, 0f);
                if (!TryFloorTop(origin, 1.7f, out var surfaceY))
                {
                    continue;
                }

                if (surfaceY <= position.y + 0.45f && surfaceY >= position.y - 1.15f)
                {
                    return ahead;
                }
            }

            return -1f;
        }

        private static bool TryFloorTop(Vector3 origin, float distance, out float surfaceY)
        {
            surfaceY = 0f;
            var count = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                floorHits,
                distance,
                ~0,
                QueryTriggerInteraction.Ignore);
            var best = float.PositiveInfinity;
            var found = false;
            for (var i = 0; i < count; i++)
            {
                var hit = floorHits[i];
                if (hit.collider == null
                    || hit.distance >= best
                    || hit.collider.GetComponentInParent<KinematicCharacterMotor>() != null)
                {
                    continue;
                }

                best = hit.distance;
                surfaceY = hit.point.y;
                found = true;
            }

            return found;
        }
    }
}
