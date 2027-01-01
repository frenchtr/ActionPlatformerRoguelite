using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using KinematicCharacterController;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.OverheadHealthBar
{
    /// <summary>
    /// Eligibility and world/screen placement for overhead Health bars.
    /// </summary>
    public static class OverheadHealthBarRules
    {
        public const float DefaultHeadHeight = 2f;

        public static bool ShouldShow(HealthBehaviour health, Transform playerRoot)
        {
            if (health == null || health.Health == null || health.Health.IsDead)
            {
                return false;
            }

            if (IsPlayer(health, playerRoot) || IsBoss(health))
            {
                return false;
            }

            return true;
        }

        public static Vector3 HeadWorldPosition(Transform root)
        {
            if (root == null)
            {
                return Vector3.zero;
            }

            var motor = root.GetComponent<KinematicCharacterMotor>();
            if (motor != null && motor.Capsule != null)
            {
                return HeadFromCapsule(root, motor.Capsule);
            }

            var capsule = root.GetComponent<CapsuleCollider>();
            if (capsule != null)
            {
                return HeadFromCapsule(root, capsule);
            }

            var renderer = root.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                var bounds = renderer.bounds;
                return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            }

            return root.position + (Vector3.up * DefaultHeadHeight);
        }

        public static bool TryScreenPoint(Camera camera, Vector3 world, out Vector3 screen)
        {
            screen = default;
            if (camera == null)
            {
                return false;
            }

            screen = camera.WorldToScreenPoint(world);
            return screen.z > 0f;
        }

        public static bool IsOnScreen(Vector3 screen, float width, float height)
        {
            return screen.x >= 0f
                && screen.x <= width
                && screen.y >= 0f
                && screen.y <= height;
        }

        private static Vector3 HeadFromCapsule(Transform root, CapsuleCollider capsule)
        {
            var localHead = capsule.center + (Vector3.up * (capsule.height * 0.5f));
            return root.TransformPoint(localHead);
        }

        private static bool IsPlayer(HealthBehaviour health, Transform playerRoot)
        {
            if (health.GetComponent<PlayerCharacter>() != null
                || health.GetComponentInParent<PlayerCharacter>() != null)
            {
                return true;
            }

            if (playerRoot == null)
            {
                return false;
            }

            return health.transform == playerRoot || health.transform.IsChildOf(playerRoot);
        }

        private static bool IsBoss(HealthBehaviour health)
        {
            return health.GetComponent<BossEncounterActivator>() != null
                || health.GetComponentInParent<BossEncounterActivator>() != null;
        }
    }
}
