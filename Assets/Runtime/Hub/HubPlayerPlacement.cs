using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub
{
    /// <summary>
    /// Places the persistent Gameplay player onto the Hub <c>PlayerSpawn</c> marker
    /// after death recovery (Gameplay stays loaded; Hub reloads at origin).
    /// </summary>
    public static class HubPlayerPlacement
    {
        public const string SpawnTransformName = "PlayerSpawn";

        public static bool TryFindSpawn(LevelModule hub, out Transform spawn)
        {
            spawn = null;
            if (hub == null)
            {
                return false;
            }

            spawn = hub.transform.Find(SpawnTransformName);
            if (spawn != null)
            {
                return true;
            }

            var transforms = hub.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] != null && transforms[i].name == SpawnTransformName)
                {
                    spawn = transforms[i];
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Moves the player to <paramref name="spawn"/> via KCC when present; clears base velocity.
        /// </summary>
        public static void PlacePlayer(Transform playerRoot, Transform spawn)
        {
            if (playerRoot == null || spawn == null)
            {
                return;
            }

            var motor = playerRoot.GetComponent<KinematicCharacterMotor>()
                        ?? playerRoot.GetComponentInChildren<KinematicCharacterMotor>(true);
            if (motor != null)
            {
                motor.SetPosition(spawn.position);
                motor.SetRotation(spawn.rotation);
                motor.BaseVelocity = Vector3.zero;
                return;
            }

            playerRoot.SetPositionAndRotation(spawn.position, spawn.rotation);
        }

        public static bool TryPlacePlayerAtHub(LevelModule hub, Transform playerRoot)
        {
            if (!TryFindSpawn(hub, out var spawn))
            {
                Debug.LogError(
                    "[HubPlayerPlacement] Hub missing PlayerSpawn — cannot place player after death recovery.");
                return false;
            }

            PlacePlayer(playerRoot, spawn);
            Debug.Log($"[HubPlayerPlacement] Placed player at Hub PlayerSpawn {spawn.position}.");
            return true;
        }
    }
}
