using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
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
            moduleTransform.position += delta;
            Physics.SyncTransforms();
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
            if (previous == null)
            {
                moving.transform.position = worldPoint;
                Physics.SyncTransforms();
                return;
            }

            var delta = worldPoint - previous.Position;
            moving.transform.position += delta;
            Physics.SyncTransforms();
        }

        // Back-compat names used by Run loader.
        public static void AlignPreviousToNext(LevelModule moving, LevelModule anchor) =>
            SnapPreviousOntoNext(moving, anchor);

        public static void AlignPreviousToWorldPoint(LevelModule moving, Vector3 worldPoint) =>
            SnapPreviousOntoWorldPoint(moving, worldPoint);
    }
}
