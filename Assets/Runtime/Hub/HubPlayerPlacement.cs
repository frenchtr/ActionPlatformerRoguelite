using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using Unity.Cinemachine;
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
        /// Moves the player to <paramref name="spawn"/> via KCC when present; clears base velocity
        /// and snaps Cinemachine so damping does not lerp across the void.
        /// </summary>
        public static void PlacePlayer(Transform playerRoot, Transform spawn)
        {
            if (playerRoot == null || spawn == null)
            {
                return;
            }

            var before = playerRoot.position;
            var motor = playerRoot.GetComponent<KinematicCharacterMotor>()
                        ?? playerRoot.GetComponentInChildren<KinematicCharacterMotor>(true);
            if (motor != null)
            {
                motor.SetPosition(spawn.position);
                motor.SetRotation(spawn.rotation);
                motor.BaseVelocity = Vector3.zero;
            }
            else
            {
                playerRoot.SetPositionAndRotation(spawn.position, spawn.rotation);
            }

            var delta = playerRoot.position - before;
            if (delta.sqrMagnitude > 1e-8f)
            {
                // Warp every tracked transform under the player (root + children like look targets).
                CinemachineCore.OnTargetObjectWarped(playerRoot, delta);
                var children = playerRoot.GetComponentsInChildren<Transform>(true);
                for (var i = 0; i < children.Length; i++)
                {
                    if (children[i] != null && children[i] != playerRoot)
                    {
                        CinemachineCore.OnTargetObjectWarped(children[i], delta);
                    }
                }
            }

            // Hard-reset damping / brain blend so the next frame is already framed on Hub.
            CinemachineCore.ResetCameraState();

            // Overlap checks (room enter, gate throat) read physics poses. Without this,
            // the capsule is still inside the room we just left when the next chain snaps in.
            Physics.SyncTransforms();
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
