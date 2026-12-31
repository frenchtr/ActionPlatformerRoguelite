using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    /// <summary>
    /// Places level modules by stacking couplers:
    /// moving module's <c>previous</c> coupler sits on the anchor module's <c>next</c> coupler.
    /// Snap helpers that also link set explicit <see cref="LevelModule"/> adjacency.
    /// </summary>
    public static class LevelModuleAlign
    {
        /// <summary>
        /// Moves <paramref name="moving"/> so its previous coupler coincides with
        /// <paramref name="anchor"/>'s next coupler.
        /// </summary>
        public static void SnapPreviousOntoNext(LevelModule moving, LevelModule anchor)
        {
            if (moving == null || anchor == null)
            {
                return;
            }

            SnapCouplerOnto(moving.PreviousCoupler, anchor.NextCoupler);
        }

        /// <summary>
        /// Moves <paramref name="moving"/> so its next coupler coincides with
        /// <paramref name="anchor"/>'s previous coupler (west / behind the anchor).
        /// </summary>
        public static void SnapNextOntoPrevious(LevelModule moving, LevelModule anchor)
        {
            if (moving == null || anchor == null)
            {
                return;
            }

            SnapCouplerOnto(moving.NextCoupler, anchor.PreviousCoupler);
        }

        /// <summary>
        /// Snaps <paramref name="moving"/> east of <paramref name="anchor"/> and sets explicit links.
        /// </summary>
        public static void SnapAndLinkPreviousOntoNext(LevelModule moving, LevelModule anchor)
        {
            SnapPreviousOntoNext(moving, anchor);
            LevelModule.LinkAdjacent(anchor, moving);
        }

        /// <summary>
        /// Snaps <paramref name="moving"/> west of <paramref name="anchor"/> and sets explicit links.
        /// </summary>
        public static void SnapAndLinkNextOntoPrevious(LevelModule moving, LevelModule anchor)
        {
            SnapNextOntoPrevious(moving, anchor);
            LevelModule.LinkAdjacent(moving, anchor);
        }

        /// <summary>
        /// Moves the module that owns <paramref name="movingCoupler"/> so that coupler
        /// lands on <paramref name="targetCoupler"/>'s world position.
        /// </summary>
        public static void SnapCouplerOnto(Coupler movingCoupler, Coupler targetCoupler)
        {
            if (movingCoupler == null || targetCoupler == null)
            {
                return;
            }

            var moduleTransform = movingCoupler.Module != null
                ? movingCoupler.Module.transform
                : movingCoupler.transform.root;

            var delta = targetCoupler.Position - movingCoupler.Position;
            TranslateModule(moduleTransform, delta, resetMotorVelocity: true);
        }

        /// <summary>
        /// Places a module so its previous coupler sits on an arbitrary world point
        /// (e.g. hub exit anchor when no coupler exists yet).
        /// </summary>
        public static void SnapPreviousOntoWorldPoint(LevelModule moving, Vector3 worldPoint)
        {
            if (moving == null)
            {
                return;
            }

            var previous = moving.PreviousCoupler;
            var delta = previous == null
                ? worldPoint - moving.transform.position
                : worldPoint - previous.Position;
            TranslateModule(moving.transform, delta, resetMotorVelocity: true);
        }

        /// <summary>
        /// Shifts a level module root by <paramref name="delta"/> and synchronizes physics
        /// transforms, any child <see cref="KinematicCharacterMotor"/> simulation states
        /// (which otherwise snap back to their pre-shift transient positions on the next KCC
        /// tick), and any child <see cref="ArenaBoundsSensor"/> wall probes.
        /// </summary>
        public static void TranslateModule(Transform moduleTransform, Vector3 delta, bool resetMotorVelocity = false)
        {
            if (moduleTransform == null)
            {
                return;
            }

            if (delta.sqrMagnitude < 1e-10f)
            {
                Physics.SyncTransforms();
                return;
            }

            moduleTransform.position += delta;
            Physics.SyncTransforms();

            var motors = moduleTransform.GetComponentsInChildren<KinematicCharacterMotor>(true);
            for (var i = 0; i < motors.Length; i++)
            {
                var motor = motors[i];
                if (motor == null || motor.Transform == null)
                {
                    continue;
                }

                var syncedPosition = resetMotorVelocity
                    ? motor.transform.position
                    : motor.TransientPosition + delta;
                motor.SetPosition(syncedPosition, bypassInterpolation: true);
                if (resetMotorVelocity)
                {
                    motor.BaseVelocity = Vector3.zero;
                }
            }

            var arenaSensors = moduleTransform.GetComponentsInChildren<ArenaBoundsSensor>(true);
            for (var i = 0; i < arenaSensors.Length; i++)
            {
                var sensor = arenaSensors[i];
                if (sensor != null)
                {
                    sensor.RefreshArena();
                }
            }
        }

        // Back-compat names used by Run loader.
        public static void AlignPreviousToNext(LevelModule moving, LevelModule anchor) =>
            SnapPreviousOntoNext(moving, anchor);

        public static void AlignPreviousToWorldPoint(LevelModule moving, Vector3 worldPoint) =>
            SnapPreviousOntoWorldPoint(moving, worldPoint);
    }
}
