using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Solid collider AABB of one <see cref="LevelModule"/>. Triggers are skipped.
    /// When the module has no solid colliders, enabled renderers are the fallback.
    /// </summary>
    public static class LevelModuleSolidBounds
    {
        /// <summary>Branch candidates are parked far below the play plane.</summary>
        public const float ParkedModuleCutoffY = -40f;

        public static bool IsParked(LevelModule module)
        {
            return module == null || module.transform.position.y < ParkedModuleCutoffY;
        }

        public static bool TryGet(LevelModule module, out Bounds bounds)
        {
            bounds = default;
            if (module == null)
            {
                return false;
            }

            var found = false;
            var colliders = module.GetComponentsInChildren<Collider>();
            for (var i = 0; i < colliders.Length; i++)
            {
                var collider = colliders[i];
                if (collider == null || !collider.enabled || collider.isTrigger)
                {
                    continue;
                }

                if (!found)
                {
                    bounds = collider.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(collider.bounds);
                }
            }

            if (found)
            {
                return true;
            }

            var renderers = module.GetComponentsInChildren<Renderer>();
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                {
                    continue;
                }

                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return found;
        }
    }
}
